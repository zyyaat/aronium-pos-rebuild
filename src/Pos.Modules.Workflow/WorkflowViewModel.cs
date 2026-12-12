using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using Pos.Core;
using Pos.Core.Mvvm;

namespace Pos.Modules.Workflow
{
    public class WorkflowViewModel : ObservableObject
    {
        private readonly ISettingsStore _settings;
        private int _selectedHour;
        private string _businessDayText;
        private string _startHourText;
        private string _lastClosedText;
        private string _exampleText;

        public WorkflowViewModel()
        {
            _settings = ServiceLocator.Get<ISettingsStore>();
            Hours = new List<int>(Enumerable.Range(0, 24));
            SelectedHour = (int)Math.Min(23, Math.Max(0, BusinessClock.StartHour));
            SaveCommand = new RelayCommand(Save, () => SelectedHour != (int)BusinessClock.StartHour);
            Refresh();
            Session.BusinessDayChanged += (s, e) => Refresh();
        }

        public List<int> Hours { get; }
        public RelayCommand SaveCommand { get; }

        public int SelectedHour
        {
            get { return _selectedHour; }
            set { SetProperty(ref _selectedHour, value); RelayCommand.Refresh(); }
        }

        public string BusinessDayText { get { return _businessDayText; } private set { SetProperty(ref _businessDayText, value); } }
        public string StartHourText { get { return _startHourText; } private set { SetProperty(ref _startHourText, value); } }
        public string LastClosedText { get { return _lastClosedText; } private set { SetProperty(ref _lastClosedText, value); } }
        public string ExampleText { get { return _exampleText; } private set { SetProperty(ref _exampleText, value); } }

        private void Refresh()
        {
            BusinessDayText = Session.BusinessDay.ToString("yyyy-MM-dd");
            double hour = BusinessClock.StartHour;
            StartHourText = hour == 0 ? "00:00 (تطابق اليوم الميلادي)" : string.Format("{0:00}:00", hour);
            string lastClosed = _settings.GetString("LastClosedBusinessDay", null);
            LastClosedText = string.IsNullOrEmpty(lastClosed) ? "— لم يُغلق يوم بعد —" : lastClosed;
            UpdateExample();
        }

        private void UpdateExample()
        {
            DateTime now = DateTime.Now;
            DateTime business = BusinessClock.GetBusinessDate(now);
            if (business == now.Date)
                ExampleText = string.Format("مثال الآن: العملية الحالية ({0:HH:mm}) تُحسب على يوم العمل {1:yyyy-MM-dd} (نفس اليوم).",
                    now, business);
            else
                ExampleText = string.Format(
                    "مثال الآن: العملية الحالية ({0:yyyy-MM-dd HH:mm}) تُحسب على يوم العمل {1:yyyy-MM-dd} (يوم الأم، لأن الساعة قبل بداية اليوم).",
                    now, business);
        }

        private void Save()
        {
            string message = SelectedHour == 0
                ? "سيصبح يوم العمل مطابقاً لليوم الميلادي (بداية منتصف الليل).\nهل تريد الحفظ؟"
                : string.Format("سيبدأ يوم العمل الجديد كل يوم عند الساعة {0:00}:00.\nكل عملية قبل هذه الساعة تُحسب على يوم عمل الأمس.\nهل تريد الحفظ؟", SelectedHour);

            if (MessageBox.Show(message, "بداية يوم العمل", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;

            _settings.Set(BusinessClock.StartHourKey, SelectedHour.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Log.Info("business day start hour changed to " + SelectedHour);
            BusinessClock.RaiseDayChanged();
            Refresh();
            MessageBox.Show("تم الحفظ وتطبيق الإعداد على كل الشاشات فوراً.", "بداية يوم العمل",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
