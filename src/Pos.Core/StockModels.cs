using System;
using Pos.Core.Mvvm;

namespace Pos.Core.Models
{
    public enum MovementType : int
    {
        Purchase = 0,
        Sale = 1,
        Inventory = 2,
        Adjustment = 3,
        Return = 4
    }

    /// <summary>One stock movement; BusinessDate is what reports/history group by.</summary>
    public class StockMovement : ObservableObject
    {
        private int _id;
        private int _productId;
        private string _productName;
        private double _qty;
        private MovementType _type;
        private DateTime _dateCreated;
        private DateTime _businessDate;
        private int? _orderId;
        private string _note;

        public int Id { get { return _id; } set { SetProperty(ref _id, value); } }
        public int ProductId { get { return _productId; } set { SetProperty(ref _productId, value); } }
        public string ProductName { get { return _productName; } set { SetProperty(ref _productName, value); } }
        /// <summary>Signed quantity: purchases/returns positive, sales negative.</summary>
        public double Qty { get { return _qty; } set { SetProperty(ref _qty, value); } }
        public MovementType Type { get { return _type; } set { SetProperty(ref _type, value); } }
        public DateTime DateCreated { get { return _dateCreated; } set { SetProperty(ref _dateCreated, value); } }
        public DateTime BusinessDate { get { return _businessDate; } set { SetProperty(ref _businessDate, value); } }
        public int? OrderId { get { return _orderId; } set { SetProperty(ref _orderId, value); } }
        public string Note { get { return _note; } set { SetProperty(ref _note, value); } }

        public string TypeName
        {
            get
            {
                switch (Type)
                {
                    case MovementType.Purchase: return "توريد";
                    case MovementType.Sale: return "بيع";
                    case MovementType.Inventory: return "جرد";
                    case MovementType.Return: return "مرتجع";
                    default: return "تسوية";
                }
            }
        }
    }

    public class StockLevel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public double Qty { get; set; }
        public decimal Cost { get; set; }

        /// <summary>Qty * Cost, shown in the stock grid.</summary>
        public decimal StockValue
        {
            get { return decimal.Round((decimal)Qty * Cost, 2); }
        }
    }

    public class DaySales
    {
        public DateTime BusinessDate { get; set; }
        public int OrderCount { get; set; }
        public decimal Total { get; set; }
    }

    public class ProductSales
    {
        public string ProductName { get; set; }
        public double Qty { get; set; }
        public decimal Total { get; set; }
    }

    /// <summary>X (live) / Z (closed) report of one business day.</summary>
    public class DayReport
    {
        public DateTime BusinessDate { get; set; }
        public int OrderCount { get; set; }
        public decimal Gross { get; set; }
        public decimal Discounts { get; set; }
        public decimal Tax { get; set; }
        public decimal Net { get; set; }
        public decimal Cash { get; set; }
        public decimal Card { get; set; }
    }
}
