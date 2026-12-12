using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using Pos.Core;
using Pos.Core.Models;
using Pos.Core.Mvvm;
using Pos.Toolkit;

namespace Pos.App
{
    /// <summary>The receipt screen: catalog, search/barcode, items, totals, payment.</summary>
    public class PosViewModel : ObservableObject
    {
        private readonly IProductService _products;
        private readonly IOrderService _orders;
        private readonly IStockService _stock;
        private readonly ISettingsStore _settings;
        private readonly Dictionary<int, double> _stockMap = new Dictionary<int, double>();

        private ObservableCollection<Product> _allProducts;
        private ICollectionView _productsView;
        private ObservableCollection<CategoryFilter> _categories;
        private CategoryFilter _selectedCategory;
        private string _searchText = "";
        private string _barcode = "";
        private Order _order;
        private bool _printAfterPay;

        public class CategoryFilter
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public override string ToString() => Name;
        }

        public PosViewModel()
        {
            _products = ServiceLocator.Get<IProductService>();
            _orders = ServiceLocator.Get<IOrderService>();
            _stock = ServiceLocator.Get<IStockService>();
            _settings = ServiceLocator.Get<ISettingsStore>();
            _printAfterPay = _settings.GetBool("ShowPrintReceiptDialog", true);

            AddProductCommand = new RelayCommand<Product>(AddProduct);
            RemoveItemCommand = new RelayCommand<OrderItem>(RemoveItem);
            ClearOrderCommand = new RelayCommand(ClearOrder);
            PayCommand = new RelayCommand(Pay, () => _order != null && _order.Items.Count > 0);
            AddBarcodeCommand = new RelayCommand(AddBarcode, () => !string.IsNullOrWhiteSpace(_barcode));
            SelectCategoryCommand = new RelayCommand<CategoryFilter>(c => { _selectedCategory = c; _productsView.Refresh(); });

            LoadCatalog();
            NewOrder();

            Session.BusinessDayChanged += OnBusinessDayChanged;
        }

        // ---- commands ------------------------------------------------------------

        public RelayCommand<Product> AddProductCommand { get; }
        public RelayCommand<OrderItem> RemoveItemCommand { get; }
        public RelayCommand ClearOrderCommand { get; }
        public RelayCommand PayCommand { get; }
        public RelayCommand AddBarcodeCommand { get; }
        public RelayCommand<CategoryFilter> SelectCategoryCommand { get; }

        // ---- data ----------------------------------------------------------------

        public ICollectionView ProductsView { get { return _productsView; } }
        public ObservableCollection<CategoryFilter> Categories { get { return _categories; } }
        public CategoryFilter SelectedCategory { get { return _selectedCategory; } }

        public Order Order
        {
            get { return _order; }
            private set { SetProperty(ref _order, value); }
        }

        public string SearchText
        {
            get { return _searchText; }
            set { if (SetProperty(ref _searchText, value)) _productsView.Refresh(); }
        }

        public string Barcode
        {
            get { return _barcode; }
            set { SetProperty(ref _barcode, value); }
        }

        public bool PrintAfterPay
        {
            get { return _printAfterPay; }
            set { SetProperty(ref _printAfterPay, value); }
        }

        public string OrderHeaderText
        {
            get
            {
                return Order == null ? "" : string.Format("فاتورة جديدة — يوم العمل {0:yyyy-MM-dd}", Order.BusinessDate);
            }
        }

        private void LoadCatalog()
        {
            _allProducts = new ObservableCollection<Product>(_products.GetProducts(false));
            _stockMap.Clear();
            foreach (StockLevel level in _stock.GetLevels(null))
                _stockMap[level.ProductId] = level.Qty;

            _categories = new ObservableCollection<CategoryFilter>
            {
                new CategoryFilter { Id = 0, Name = "الكل" }
            };
            foreach (Category category in _products.GetCategories())
                _categories.Add(new CategoryFilter { Id = category.Id, Name = category.Name });
            _selectedCategory = _categories[0];

            _productsView = CollectionViewSource.GetDefaultView(_allProducts);
            _productsView.Filter = FilterProduct;
            RaisePropertyChanged(nameof(ProductsView));
            RaisePropertyChanged(nameof(Categories));
        }

        private bool FilterProduct(object item)
        {
            var product = (Product)item;
            if (_selectedCategory != null && _selectedCategory.Id > 0 && product.CategoryId != _selectedCategory.Id)
                return false;
            if (!string.IsNullOrWhiteSpace(_searchText))
            {
                string text = _searchText.Trim();
                bool inName = product.Name != null && product.Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0;
                bool inBarcode = product.Barcode != null && product.Barcode.IndexOf(text, StringComparison.Ordinal) >= 0;
                if (!inName && !inBarcode)
                    return false;
            }
            return true;
        }

        public string StockOf(Product product)
        {
            double qty;
            return _stockMap.TryGetValue(product.Id, out qty) ? qty.ToString("0.###") : "0";
        }

        // ---- actions -------------------------------------------------------------

        private void AddProduct(Product product)
        {
            if (product == null)
                return;
            double qty = _settings.GetDouble("DefaultQuantity", 1d);
            if (qty <= 0) qty = 1;
            Order.AddItem(product, qty);
            RelayCommand.Refresh();
        }

        private void AddBarcode()
        {
            Product product = _products.FindByBarcode(_barcode);
            if (product == null)
            {
                MessageBox.Show("لا يوجد صنف بهذا الباركود: " + _barcode, "أرونيوم",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            AddProduct(product);
            Barcode = "";
        }

        private void RemoveItem(OrderItem item)
        {
            if (item == null) return;
            Order.RemoveItem(item);
            RelayCommand.Refresh();
        }

        private void ClearOrder()
        {
            if (Order == null || Order.Items.Count == 0)
                return;
            if (MessageBox.Show("إلغاء الفاتورة الحالية؟", "أرونيوم",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            NewOrder();
            RelayCommand.Refresh();
        }

        private void Pay()
        {
            if (Order == null || Order.Items.Count == 0)
                return;

            var dialog = new PaymentDialog(Order.Total) { Owner = Application.Current.MainWindow };
            bool? accepted = dialog.ShowDialog();
            if (accepted != true)
                return;

            Order.SetPayment(dialog.Method, dialog.Given, dialog.Change);
            _orders.Complete(Order);

            if (PrintAfterPay)
                ReceiptPrinter.Print(Order);

            MessageBox.Show(string.Format("تم تحصيل الفاتورة {0} بإجمالي {1:N2} ج.م.", Order.Number, Order.Total),
                "تم البيع", MessageBoxButton.OK, MessageBoxImage.Information);

            NewOrder();
            RelayCommand.Refresh();
        }

        private void NewOrder()
        {
            Order = new Order
            {
                DateCreated = DateTime.Now,
                BusinessDate = Session.BusinessDay
            };
            Order.Recalculate();
            RaisePropertyChanged(nameof(OrderHeaderText));
        }

        private void OnBusinessDayChanged(object sender, EventArgs e)
        {
            if (Order != null && Order.Items.Count == 0)
            {
                Order.BusinessDate = Session.BusinessDay;
                RaisePropertyChanged(nameof(OrderHeaderText));
            }
            // refresh stock levels shown on tiles
            _stockMap.Clear();
            foreach (StockLevel level in _stock.GetLevels(null))
                _stockMap[level.ProductId] = level.Qty;
            _productsView.Refresh();
        }
    }
}
