using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using Microsoft.Win32;
using Pos.Core;
using Pos.Core.Models;
using Pos.Core.Mvvm;
using Pos.Toolkit;

namespace Pos.Modules.Reports
{
    public class ReportsViewModel : ObservableObject
    {
        private readonly IReportService _reports;
        private DayReport _currentDay;
        private ObservableCollection<DaySales> _dailySales;
        private ObservableCollection<ProductSales> _productSales;
        private DateTime _fromDate = Session.BusinessDay.AddDays(-29);
        private DateTime _toDate = Session.BusinessDay;

        public ReportsViewModel()
        {
            _reports = ServiceLocator.Get<IReportService>();
            PrintXCommand = new RelayCommand(() => PrintDay("تقرير X — مبيعات جارية"));
            PrintZCommand = new RelayCommand(() => PrintDay("تقرير Z — إغلاق يوم العمل"));
            RefreshCommand = new RelayCommand(RefreshAll);
            ExportDailyCommand = new RelayCommand(ExportDaily);
            ExportProductsCommand = new RelayCommand(ExportProducts);
            RefreshAll();
            Session.BusinessDayChanged += (s, e) => RefreshAll();
        }

        public RelayCommand PrintXCommand { get; }
        public RelayCommand PrintZCommand { get; }
        public RelayCommand RefreshCommand { get; }
        public RelayCommand ExportDailyCommand { get; }
        public RelayCommand ExportProductsCommand { get; }

        public DayReport CurrentDay { get { return _currentDay; } private set { SetProperty(ref _currentDay, value); } }
        public ObservableCollection<DaySales> DailySales { get { return _dailySales; } private set { SetProperty(ref _dailySales, value); } }
        public ObservableCollection<ProductSales> ProductSales { get { return _productSales; } private set { SetProperty(ref _productSales, value); } }
        public DateTime FromDate { get { return _fromDate; } set { SetProperty(ref _fromDate, value); } }
        public DateTime ToDate { get { return _toDate; } set { SetProperty(ref _toDate, value); } }

        public string DayHeaderText
        {
            get { return "حركة يوم العمل " + Session.BusinessDay.ToString("yyyy-MM-dd"); }
        }

        public void RefreshAll()
        {
            CurrentDay = _reports.GetDayReport(Session.BusinessDay);
            DailySales = new ObservableCollection<DaySales>(_reports.GetDailySales(_fromDate, _toDate));
            ProductSales = new ObservableCollection<ProductSales>(_reports.GetProductSales(_fromDate, _toDate, 20));
            RaisePropertyChanged(nameof(DayHeaderText));
        }

        private void PrintDay(string title)
        {
            DayReport snapshot = _reports.GetDayReport(Session.BusinessDay);
            ReceiptPrinter.PrintDayReport(snapshot, title);
        }

        private void ExportDaily()
        {
            var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "DailySales_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv" };
            if (dialog.ShowDialog() != true)
                return;
            string[][] rows = _dailySales.Select(d => new[]
            {
                d.BusinessDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                d.OrderCount.ToString(CultureInfo.InvariantCulture),
                d.Total.ToString("N2", CultureInfo.InvariantCulture)
            }).ToArray();
            Csv.WriteFile(dialog.FileName, "يوم العمل,عدد الفواتير,الإجمالي", rows);
            MessageBox.Show("تم التصدير.", "التقارير", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void ExportProducts()
        {
            var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "ProductSales_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv" };
            if (dialog.ShowDialog() != true)
                return;
            string[][] rows = _productSales.Select(p => new[]
            {
                p.ProductName,
                p.Qty.ToString("0.###", CultureInfo.InvariantCulture),
                p.Total.ToString("N2", CultureInfo.InvariantCulture)
            }).ToArray();
            Csv.WriteFile(dialog.FileName, "الصنف,الكمية,المبيعات", rows);
            MessageBox.Show("تم التصدير.", "التقارير", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
