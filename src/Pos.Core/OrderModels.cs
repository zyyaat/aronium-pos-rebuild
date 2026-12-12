using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Pos.Core.Mvvm;

namespace Pos.Core.Models
{
    public enum OrderStatus : int
    {
        Draft = 0,
        Completed = 1,
        Void = 2
    }

    public enum PaymentMethod : int
    {
        Cash = 0,
        Card = 1
    }

    /// <summary>
    /// A sales document (receipt/fatora). Totals follow the original app's tax-inclusive model:
    /// lines carry the gross price, VAT is extracted, Total = SubTotal - Discount.
    /// All date properties are business dates, never raw calendar dates.
    /// </summary>
    public class Order : ObservableObject
    {
        private int _id;
        private string _number;
        private string _customerName;
        private decimal _discount;
        private string _note;
        private OrderStatus _status = OrderStatus.Draft;
        private DateTime _dateCreated;
        private DateTime _businessDate;
        private readonly ObservableCollection<OrderItem> _items = new ObservableCollection<OrderItem>();

        public int Id { get { return _id; } set { SetProperty(ref _id, value); } }
        public string Number { get { return _number; } set { SetProperty(ref _number, value); } }
        public string CustomerName { get { return _customerName; } set { SetProperty(ref _customerName, value); } }
        /// <summary>Arabic status name for grids and dialogs.</summary>
        public string StatusName
        {
            get
            {
                switch (Status)
                {
                    case OrderStatus.Completed: return "مكتملة";
                    case OrderStatus.Void: return "ملغاة";
                    default: return "مسودة";
                }
            }
        }
        /// <summary>Whole-receipt discount amount.</summary>
        public decimal Discount { get { return _discount; } set { SetProperty(ref _discount, value); Recalculate(); } }
        public string Note { get { return _note; } set { SetProperty(ref _note, value); } }
        public OrderStatus Status { get { return _status; } set { SetProperty(ref _status, value); } }
        /// <summary>Real wall-clock creation time.</summary>
        public DateTime DateCreated { get { return _dateCreated; } set { SetProperty(ref _dateCreated, value); } }
        /// <summary>Business day this receipt belongs to (honors the configured start hour).</summary>
        public DateTime BusinessDate { get { return _businessDate; } set { SetProperty(ref _businessDate, value); } }

        public ObservableCollection<OrderItem> Items { get { return _items; } }

        /// <summary>Set by the payment flow and restored by the persistence layer.</summary>
        public Payment Payment { get; set; }

        /// <summary>Sum of line totals; set by Recalculate() and by the persistence layer on load.</summary>
        public decimal SubTotal { get; set; }
        public decimal TaxTotal { get; set; }
        public decimal Total { get; set; }
        public int ItemCount { get { return Items.Sum(i => (int)i.Qty); } }

        public void AddItem(Product product, double qty)
        {
            var existing = Items.FirstOrDefault(i => i.ProductId == product.Id && product.Id != 0);
            if (existing != null)
                existing.Qty += qty;
            else
                Items.Add(new OrderItem(product, qty));
            Recalculate();
        }

        public void RemoveItem(OrderItem item)
        {
            Items.Remove(item);
            Recalculate();
        }

        public void Recalculate()
        {
            decimal sub = 0m, tax = 0m;
            foreach (OrderItem i in Items)
            {
                i.Recalculate();
                sub += i.LineTotal;
                tax += i.TaxAmount;
            }
            SubTotal = decimal.Round(sub, 2);
            TaxTotal = decimal.Round(tax, 2);
            decimal total = SubTotal - Discount;
            if (total < 0m) total = 0m;
            Total = decimal.Round(total, 2);
            RaisePropertyChanged(nameof(SubTotal));
            RaisePropertyChanged(nameof(TaxTotal));
            RaisePropertyChanged(nameof(Total));
            RaisePropertyChanged(nameof(ItemCount));
        }

        public void SetPayment(PaymentMethod method, decimal amount, decimal change)
        {
            Payment = new Payment
            {
                OrderId = Id,
                Method = method,
                Amount = Total,
                Given = amount,
                Change = change,
                DateCreated = DateTime.Now,
                BusinessDate = BusinessDate
            };
        }
    }

    public class OrderItem : ObservableObject
    {
        private string _productName;
        private int _productId;
        private string _unit;
        private double _qty;
        private decimal _unitPrice;
        private decimal _taxPercent;
        private decimal _discountPercent;
        private decimal _lineTotal;
        private decimal _taxAmount;

        public OrderItem()
        {
        }

        public OrderItem(Product product, double qty)
        {
            ProductId = product.Id;
            ProductName = product.Name;
            Unit = product.Unit;
            Qty = qty;
            UnitPrice = product.Price;
            TaxPercent = product.TaxPercent;
            Recalculate();
        }

        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get { return _productId; } set { SetProperty(ref _productId, value); } }
        public string ProductName { get { return _productName; } set { SetProperty(ref _productName, value); } }
        public string Unit { get { return _unit; } set { SetProperty(ref _unit, value); } }
        public double Qty { get { return _qty; } set { SetProperty(ref _qty, value); RaisePropertyChanged(nameof(QtyDisplay)); Recalculate(); } }
        /// <summary>Quantity as typed, without trailing zeros, for editing cells.</summary>
        public string QtyDisplay { get { return Qty.ToString("0.###"); } set { double d; if (double.TryParse(value, out d)) Qty = d; } }
        public decimal UnitPrice { get { return _unitPrice; } set { SetProperty(ref _unitPrice, value); Recalculate(); } }
        public decimal TaxPercent { get { return _taxPercent; } set { SetProperty(ref _taxPercent, value); Recalculate(); } }
        public decimal DiscountPercent { get { return _discountPercent; } set { SetProperty(ref _discountPercent, value); Recalculate(); } }
        public decimal LineTotal { get { return _lineTotal; } set { SetProperty(ref _lineTotal, value); } }
        /// <summary>VAT contained in the line (tax-inclusive price).</summary>
        public decimal TaxAmount { get { return _taxAmount; } set { SetProperty(ref _taxAmount, value); } }

        public void Recalculate()
        {
            decimal gross = (decimal)((decimal)UnitPrice * (decimal)Qty);
            decimal afterDiscount = gross * (1m - DiscountPercent / 100m);
            if (afterDiscount < 0m) afterDiscount = 0m;
            LineTotal = decimal.Round(afterDiscount, 2);
            TaxAmount = decimal.Round(afterDiscount - afterDiscount / (1m + TaxPercent / 100m), 2);
        }
    }

    public class Payment : ObservableObject
    {
        private int _id;
        private int _orderId;
        private PaymentMethod _method;
        private decimal _amount;
        private decimal _given;
        private decimal _change;
        private DateTime _dateCreated;
        private DateTime _businessDate;

        public int Id { get { return _id; } set { SetProperty(ref _id, value); } }
        public int OrderId { get { return _orderId; } set { SetProperty(ref _orderId, value); } }
        public PaymentMethod Method { get { return _method; } set { SetProperty(ref _method, value); } }
        public decimal Amount { get { return _amount; } set { SetProperty(ref _amount, value); } }
        /// <summary>Cash handed by the customer; 0 for card payments.</summary>
        public decimal Given { get { return _given; } set { SetProperty(ref _given, value); } }
        public decimal Change { get { return _change; } set { SetProperty(ref _change, value); } }
        public DateTime DateCreated { get { return _dateCreated; } set { SetProperty(ref _dateCreated, value); } }
        public DateTime BusinessDate { get { return _businessDate; } set { SetProperty(ref _businessDate, value); } }

        public string MethodName { get { return Method == PaymentMethod.Cash ? "نقدي" : "بطاقة"; } }
    }
}
