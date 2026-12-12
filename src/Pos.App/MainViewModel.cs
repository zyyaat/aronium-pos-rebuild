using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using Pos.Core;
using Pos.Core.Models;
using Pos.Core.Modules;
using Pos.Core.Mvvm;
using Pos.Toolkit;

namespace Pos.App
{
    public class NavItem
    {
        public string Title { get; set; }
        public string IconKey { get; set; }
        public Func<object> Factory { get; set; }
        public bool IsSelected { get; set; }
    }

    /// <summary>Shell view model: navigation, header clock, business-day chip, day close.</summary>
    public class MainViewModel : ObservableObject
    {
        private readonly DispatcherTimer _clockTimer;
        private object _currentView;
        private string _clock = DateTime.Now.ToString("HH:mm:ss");
        private NavItem _selected;

        public MainViewModel(IEnumerable<IModule> modules)
        {
            Navigation = new ObservableCollection<NavItem>();
            Navigation.Add(new NavItem
            {
                Title = "نقطة البيع",
                IconKey = "IconPos",
                Factory = () => new PosView(),
                IsSelected = true
            });
            foreach (IModule module in modules)
            {
                var captured = module;
                Navigation.Add(new NavItem
                {
                    Title = captured.Title,
                    IconKey = captured.IconKey,
                    Factory = captured.CreateView
                });
            }

            SelectCommand = new RelayCommand<NavItem>(Select);
            CloseDayCommand = new RelayCommand(CloseBusinessDay);
            RefreshBusinessDayText();

            _selected = Navigation[0];
            CurrentView = _selected.Factory();

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (s, e) => Clock = DateTime.Now.ToString("HH:mm:ss");
            _clockTimer.Start();
        }

        public ObservableCollection<NavItem> Navigation { get; }

        public RelayCommand<NavItem> SelectCommand { get; }
        public RelayCommand CloseDayCommand { get; }

        public object CurrentView
        {
            get { return _currentView; }
            set { SetProperty(ref _currentView, value); }
        }

        public string Clock
        {
            get { return _clock; }
            set { SetProperty(ref _clock, value); }
        }

        public string BusinessDayText { get; private set; }
        public string StartHourText { get; private set; }

        private void Select(NavItem item)
        {
            if (item == null)
                return;
            foreach (NavItem nav in Navigation)
                nav.IsSelected = ReferenceEquals(nav, item);
            _selected = item;
            CurrentView = item.Factory();
            RelayCommand.Refresh();
        }

        private void RefreshBusinessDayText()
        {
            double hour = BusinessClock.StartHour;
            BusinessDayText = "يوم العمل الحالي: " + Session.BusinessDay.ToString("yyyy-MM-dd");
            StartHourText = hour == 0 ? "بداية اليوم: 00:00 (اليوم الميلادي)" :
                string.Format("بداية اليوم: {0:00}:00", (int)hour);
            RaisePropertyChanged(nameof(BusinessDayText));
            RaisePropertyChanged(nameof(StartHourText));
        }

        private void CloseBusinessDay()
        {
            if (MessageBox.Show(
                    "سيتم إغلاق يوم العمل الحالي وطباعة تقرير Z وبدء يوم عمل جديد.\nهل تريد المتابعة؟",
                    "إغلاق يوم العمل", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            DayReport report = ServiceLocator.Get<IReportService>().GetDayReport(Session.BusinessDay);
            ReceiptPrinter.PrintDayReport(report, "تقرير Z — إغلاق يوم العمل");

            var settings = ServiceLocator.Get<ISettingsStore>();
            settings.Set("LastClosedBusinessDay", Session.BusinessDay.ToString("yyyy-MM-dd"));
            BusinessClock.RaiseDayChanged();
            RefreshBusinessDayText();
            MessageBox.Show(string.Format("تم إغلاق يوم {0:yyyy-MM-dd}.\n{1} فاتورة بإجمالي {2:N2} ج.م.",
                report.BusinessDate, report.OrderCount, report.Net),
                "إغلاق يوم العمل", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
