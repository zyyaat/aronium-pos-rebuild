using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using Microsoft.Win32;
using Pos.Core;
using Pos.Core.Models;
using Pos.Core.Mvvm;
using Pos.Toolkit;

namespace Pos.Modules.Stock
{
    public class StockViewModel : ObservableObject
    {
        private readonly IStockService _stock;
        private ObservableCollection<StockLevel> _levels;
        private ICollectionView _levelsView;
        private string _filter = "";
        private StockLevel _selected;

        public StockViewModel()
        {
            _stock = ServiceLocator.Get<IStockService>();
            PurchaseCommand = new RelayCommand<StockLevel>(l => Move(l, MovementType.Purchase, "توريد كمية"));
            InventoryCommand = new RelayCommand<StockLevel>(l => Inventory(l));
            AdjustCommand = new RelayCommand<StockLevel>(l => Move(l, MovementType.Adjustment, "تسوية (الكمية بالسالب للنقص)"));
            HistoryCommand = new RelayCommand<StockLevel>(ShowHistory);
            ExportCommand = new RelayCommand(ExportCsv);
            Reload();
        }

        public RelayCommand<StockLevel> PurchaseCommand { get; }
        public RelayCommand<StockLevel> InventoryCommand { get; }
        public RelayCommand<StockLevel> AdjustCommand { get; }
        public RelayCommand<StockLevel> HistoryCommand { get; }
        public RelayCommand ExportCommand { get; }

        public ICollectionView LevelsView { get { return _levelsView; } }
        public StockLevel Selected { get { return _selected; } set { SetProperty(ref _selected, value); } }

        public string Filter
        {
            get { return _filter; }
            set { if (SetProperty(ref _filter, value)) _levelsView.Refresh(); }
        }

        public decimal TotalValue { get { return _levels.Sum(l => l.StockValue); } }

        private bool LevelFilter(object item)
        {
            if (string.IsNullOrWhiteSpace(_filter))
                return true;
            var level = (StockLevel)item;
            return level.ProductName != null &&
                   level.ProductName.IndexOf(_filter.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        private void Reload()
        {
            _levels = new ObservableCollection<StockLevel>(_stock.GetLevels(_filter));
            _levelsView = CollectionViewSource.GetDefaultView(_levels);
            _levelsView.Filter = LevelFilter;
            RaisePropertyChanged(nameof(LevelsView));
            RaisePropertyChanged(nameof(TotalValue));
        }

        private void Move(StockLevel level, MovementType type, string title)
        {
            if (level == null)
                return;
            var dialog = new QtyDialog(title, level.ProductName, type == MovementType.Purchase ? "أدخل الكمية الموردة" : "أدخل كمية التسوية (سالب للنقصان)")
            {
                Owner = Application.Current.MainWindow
            };
            if (dialog.ShowDialog() != true)
                return;
            _stock.RecordMovement(type, level.ProductId, dialog.Value, dialog.Note);
            MessageBox.Show(string.Format("تم تسجيل الحركة على يوم العمل {0:yyyy-MM-dd}.", Session.BusinessDay),
                "المخزون", MessageBoxButton.OK, MessageBoxImage.Information);
            Reload();
        }

        private void Inventory(StockLevel level)
        {
            if (level == null)
                return;
            var dialog = new QtyDialog("جرد فعلي", level.ProductName,
                string.Format("الكمية الحالية بالنظام: {0:0.###}\nأدخل الكمية الفعلية المحسوبة", level.Qty))
            {
                Owner = Application.Current.MainWindow
            };
            if (dialog.ShowDialog() != true)
                return;
            _stock.InventorySet(level.ProductId, dialog.Value, dialog.Note);
            MessageBox.Show(string.Format("تم تسجيل الجرد على يوم العمل {0:yyyy-MM-dd}.", Session.BusinessDay),
                "المخزون", MessageBoxButton.OK, MessageBoxImage.Information);
            Reload();
        }

        private void ShowHistory(StockLevel level)
        {
            if (level == null)
                return;
            new HistoryDialog(level.ProductId, level.ProductName)
            {
                Owner = Application.Current.MainWindow
            }.ShowDialog();
        }

        private void ExportCsv()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV|*.csv",
                FileName = "Stock_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dialog.ShowDialog() != true)
                return;
            string[][] rows = _levels.Select(l => new[]
            {
                l.ProductName, l.Qty.ToString("0.###", CultureInfo.InvariantCulture),
                l.Cost.ToString("N2"), l.StockValue.ToString("N2")
            }).ToArray();
            Csv.WriteFile(dialog.FileName, "الصنف,الكمية,التكلفة,قيمة المخزون", rows);
            MessageBox.Show("تم التصدير.", "المخزون", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
