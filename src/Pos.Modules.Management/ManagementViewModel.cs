using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using Pos.Core;
using Pos.Core.Models;
using Pos.Core.Mvvm;
using Pos.Toolkit;

namespace Pos.Modules.Management
{
    public class ManagementViewModel : ObservableObject
    {
        private readonly IOrderService _orders;
        private readonly IReportService _reports;

        private ObservableCollection<BarItem> _last7Bars;
        private ObservableCollection<ProductSales> _topProducts;
        private DayReport _today;
        private ObservableCollection<Order> _documents;
        private Order _selectedOrder;
        private DateTime _fromDate = Session.BusinessDay;
        private DateTime _toDate = Session.BusinessDay;
        private int _statusIndex; // 0=الكل, 1=مكتملة, 2=ملغاة

        public ManagementViewModel()
        {
            _orders = ServiceLocator.Get<IOrderService>();
            _reports = ServiceLocator.Get<IReportService>();
            LoadOrdersCommand = new RelayCommand(LoadOrders);
            ShowItemsCommand = new RelayCommand<Order>(ShowItems, o => o != null);
            VoidCommand = new RelayCommand<Order>(VoidOrder, o => o != null && o.Status == OrderStatus.Completed);
            PrintCommand = new RelayCommand<Order>(PrintOrder, o => o != null && o.Status == OrderStatus.Completed);
            RefreshDashboardCommand = new RelayCommand(RefreshDashboard);
            RefreshDashboard();
            LoadOrders();
            Session.BusinessDayChanged += (s, e) => { RefreshDashboard(); LoadOrders(); };
        }

        public class BarItem
        {
            public string Label { get; set; }
            public string TotalText { get; set; }
            public double BarHeight { get; set; }
        }

        public RelayCommand LoadOrdersCommand { get; }
        public RelayCommand<Order> ShowItemsCommand { get; }
        public RelayCommand<Order> VoidCommand { get; }
        public RelayCommand<Order> PrintCommand { get; }
        public RelayCommand RefreshDashboardCommand { get; }

        public DayReport Today { get { return _today; } private set { SetProperty(ref _today, value); } }
        public ObservableCollection<BarItem> Last7Bars { get { return _last7Bars; } private set { SetProperty(ref _last7Bars, value); } }
        public ObservableCollection<ProductSales> TopProducts { get { return _topProducts; } private set { SetProperty(ref _topProducts, value); } }

        public ObservableCollection<Order> Documents { get { return _documents; } private set { SetProperty(ref _documents, value); } }
        public Order SelectedOrder { get { return _selectedOrder; } set { SetProperty(ref _selectedOrder, value); } }

        public DateTime FromDate { get { return _fromDate; } set { SetProperty(ref _fromDate, value); } }
        public DateTime ToDate { get { return _toDate; } set { SetProperty(ref _toDate, value); } }
        public int StatusIndex { get { return _statusIndex; } set { SetProperty(ref _statusIndex, value); } }

        public string TodayHeaderText
        {
            get { return "أرقام يوم العمل " + Session.BusinessDay.ToString("yyyy-MM-dd"); }
        }

        private static readonly OrderStatus?[] StatusMap = { null, OrderStatus.Completed, OrderStatus.Void };

        public void RefreshDashboard()
        {
            Today = _reports.GetDayReport(Session.BusinessDay);
            RaisePropertyChanged(nameof(TodayHeaderText));

            System.Collections.Generic.IList<DaySales> days = _reports.GetDailySales(Session.BusinessDay.AddDays(-6), Session.BusinessDay);
            decimal max = Math.Max(days.Count == 0 ? 0m : days.Max(d => d.Total), 1m);
            var bars = new ObservableCollection<BarItem>();
            foreach (DaySales day in days)
            {
                bars.Add(new BarItem
                {
                    Label = day.BusinessDate.ToString("MM/dd"),
                    TotalText = day.Total.ToString("N0"),
                    BarHeight = Math.Max(2d, (double)(day.Total / max * 120m))
                });
            }
            Last7Bars = bars;

            TopProducts = new ObservableCollection<ProductSales>(
                _reports.GetProductSales(Session.BusinessDay.AddDays(-29), Session.BusinessDay, 8));
        }

        private void LoadOrders()
        {
            OrderStatus? status = StatusMap[Math.Min(_statusIndex, 2)];
            Documents = new ObservableCollection<Order>(_orders.GetOrders(_fromDate, _toDate, status));
        }

        private void ShowItems(Order order)
        {
            new OrderItemsDialog(order) { Owner = Application.Current.MainWindow }.ShowDialog();
        }

        private void VoidOrder(Order order)
        {
            if (MessageBox.Show("إلغاء الفاتورة " + order.Number + "؟ سيتم إرجاع الكميات للمخزون.",
                    "الفواتير", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            _orders.VoidOrder(order.Id);
            LoadOrders();
            RefreshDashboard();
        }

        private void PrintOrder(Order order)
        {
            ReceiptPrinter.Print(order);
        }
    }
}
