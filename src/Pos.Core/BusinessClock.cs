using System;

namespace Pos.Core
{
    /// <summary>
    /// The business-day clock — the native solution to the "workday start hour" problem.
    ///
    /// A sale made at 01:30 belongs to the business day that started yesterday at the configured
    /// hour, not to the calendar date. Every document, stock movement, payment and report in the
    /// application goes through this class, so the whole system stays consistent by construction:
    /// BusinessDate is stored on each record and report windows are built from ToReal()/ToRealEnd(),
    /// meaning no raw DateTime.Today or SQL date functions exist in query paths.
    /// </summary>
    public static class BusinessClock
    {
        /// <summary>Settings key holding the hour the workday starts (0-23). 0 = calendar day.</summary>
        public const string StartHourKey = "BusinessDayStartHour";

        private static Func<double> _startHourProvider;
        private static Func<DateTime> _nowProvider;

        /// <summary>
        /// Overrides where the start hour comes from; used by unit tests and by the shell to
        /// inject the settings store. When unset, the registered ISettingsStore is used.
        /// </summary>
        public static void SetStartHourProvider(Func<double> provider)
        {
            _startHourProvider = provider;
        }

        /// <summary>Overrides the wall clock; used by unit tests only.</summary>
        public static void SetNowProvider(Func<DateTime> provider)
        {
            _nowProvider = provider;
        }

        private static DateTime Now
        {
            get
            {
                Func<DateTime> provider = _nowProvider;
                return provider != null ? provider() : DateTime.Now;
            }
        }

        /// <summary>The hour (0-23, fractional allowed) at which a new business day begins.</summary>
        public static double StartHour
        {
            get
            {
                Func<double> provider = _startHourProvider;
                if (provider != null)
                    return provider();
                ISettingsStore store = ServiceLocator.Get<ISettingsStore>();
                return store != null ? store.GetDouble(StartHourKey, 0d) : 0d;
            }
        }

        /// <summary>
        /// The current business date — replaces DateTime.Today everywhere in the app.
        /// Example with a 7:00 start: 2026-12-12 06:59 → 2026-12-11, 07:00 → 2026-12-12.
        /// </summary>
        public static DateTime Today
        {
            get
            {
                DateTime now = Now;
                DateTime start = now.Date.AddHours(StartHour);
                return now >= start ? now.Date : now.Date.AddDays(-1);
            }
        }

        /// <summary>
        /// Real timestamp where the given business day starts — the inclusive lower bound for
        /// "everything that belongs to this business day" queries (Z-report window, etc.).
        /// </summary>
        public static DateTime ToReal(DateTime businessDay)
        {
            return businessDay.Date.AddHours(StartHour);
        }

        /// <summary>
        /// Real timestamp where the given business day ends — exclusive upper bound. With a 7:00
        /// start, the business day of 2026-12-12 spans [12-12 07:00, 12-13 07:00).
        /// </summary>
        public static DateTime ToRealEnd(DateTime businessDay)
        {
            return businessDay.Date.AddDays(1).AddHours(StartHour);
        }

        /// <summary>
        /// Classifies a real timestamp into its business day — the inverse of the window above.
        /// Used when importing/normalizing external records.
        /// </summary>
        public static DateTime GetBusinessDate(DateTime real)
        {
            double hour = StartHour;
            return real.TimeOfDay >= TimeSpan.FromHours(hour) ? real.Date : real.Date.AddDays(-1);
        }

        /// <summary>
        /// True when the real timestamp falls inside the business day's real window.
        /// </summary>
        public static bool BelongsTo(DateTime real, DateTime businessDay)
        {
            return real >= ToReal(businessDay) && real < ToRealEnd(businessDay);
        }

        /// <summary>Raised when the start hour changes or the business day is closed.</summary>
        public static event EventHandler DayChanged;

        public static void RaiseDayChanged()
        {
            EventHandler handler = DayChanged;
            if (handler != null)
                handler(null, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Application session: the single source of the active business day, refreshed whenever the
    /// clock changes (start hour edited or day closed from the Workflow module).
    /// </summary>
    public static class Session
    {
        static Session()
        {
            BusinessClock.DayChanged += (s, e) =>
            {
                _businessDay = BusinessClock.Today;
                EventHandler handler = BusinessDayChanged;
                if (handler != null)
                    handler(null, EventArgs.Empty);
            };
        }

        private static DateTime _businessDay = BusinessClock.Today;

        /// <summary>The business day the user is currently working in.</summary>
        public static DateTime BusinessDay
        {
            get
            {
                // Cheap self-heal: if the process ran across the start hour without a close event
                // (e.g. machine slept), re-evaluate instead of showing a stale day.
                DateTime current = BusinessClock.Today;
                if (current != _businessDay)
                    _businessDay = current;
                return _businessDay;
            }
        }

        /// <summary>Raised after a business-day change (new day, hour edit, day close).</summary>
        public static event EventHandler BusinessDayChanged;
    }
}
