using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pos.Core;

namespace Pos.Tests
{
    /// <summary>
    /// The heart of the customization: the business day must honor the configured start hour
    /// everywhere, including the transition at midnight.
    /// </summary>
    [TestClass]
    public class BusinessClockTests
    {
        [TestCleanup]
        public void Cleanup()
        {
            BusinessClock.SetStartHourProvider(null);
            BusinessClock.SetNowProvider(null);
        }

        private static void Setup(double startHour, int year, int month, int day, int hour, int minute)
        {
            BusinessClock.SetStartHourProvider(() => startHour);
            BusinessClock.SetNowProvider(() => new DateTime(year, month, day, hour, minute, 0));
        }

        [TestMethod]
        public void StartHourZero_MatchesCalendarDay()
        {
            Setup(0d, 2026, 12, 12, 2, 30);
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.Today);
        }

        [TestMethod]
        public void BeforeStartHour_BelongsToYesterday()
        {
            // workday starts at 07:00; 06:59 on the 12th is still business day 11
            Setup(7d, 2026, 12, 12, 6, 59);
            Assert.AreEqual(new DateTime(2026, 12, 11), BusinessClock.Today);
        }

        [TestMethod]
        public void AtStartHour_BelongsToToday()
        {
            Setup(7d, 2026, 12, 12, 7, 0);
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.Today);
        }

        [TestMethod]
        public void LateEvening_BelongsToToday()
        {
            Setup(7d, 2026, 12, 12, 23, 59);
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.Today);
        }

        [TestMethod]
        public void StartHour23_NightShiftCrossesMidnight()
        {
            // 22:59 (before the 23:00 start) → previous day; 23:00 → today; 00:30 next day → same business day
            Setup(23d, 2026, 12, 12, 22, 59);
            Assert.AreEqual(new DateTime(2026, 12, 11), BusinessClock.Today);

            Setup(23d, 2026, 12, 12, 23, 0);
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.Today);

            Setup(23d, 2026, 12, 13, 0, 30);
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.Today);
        }

        [TestMethod]
        public void GetBusinessDate_ClassifiesRealTimestamps()
        {
            Setup(7d, 2026, 12, 12, 0, 0); // now value irrelevant for GetBusinessDate except StartHour
            Assert.AreEqual(new DateTime(2026, 12, 11), BusinessClock.GetBusinessDate(new DateTime(2026, 12, 12, 6, 59, 0)));
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.GetBusinessDate(new DateTime(2026, 12, 12, 7, 0, 0)));
            Assert.AreEqual(new DateTime(2026, 12, 12), BusinessClock.GetBusinessDate(new DateTime(2026, 12, 13, 2, 0, 0)));
        }

        [TestMethod]
        public void RealWindow_CoversFullBusinessDay()
        {
            Setup(7d, 2026, 12, 12, 10, 0);
            DateTime businessDay = new DateTime(2026, 12, 12);
            Assert.AreEqual(new DateTime(2026, 12, 12, 7, 0, 0), BusinessClock.ToReal(businessDay));
            Assert.AreEqual(new DateTime(2026, 12, 13, 7, 0, 0), BusinessClock.ToRealEnd(businessDay));
            Assert.IsTrue(BusinessClock.BelongsTo(new DateTime(2026, 12, 13, 6, 59, 0), businessDay));
            Assert.IsFalse(BusinessClock.BelongsTo(new DateTime(2026, 12, 13, 7, 0, 0), businessDay));
            Assert.IsFalse(BusinessClock.BelongsTo(new DateTime(2026, 12, 12, 6, 59, 0), businessDay));
        }

        [TestMethod]
        public void Session_BusinessDay_TracksClock()
        {
            Setup(7d, 2026, 12, 12, 6, 59);
            Assert.AreEqual(new DateTime(2026, 12, 11), Session.BusinessDay);
            Setup(7d, 2026, 12, 12, 8, 0);
            Assert.AreEqual(new DateTime(2026, 12, 12), Session.BusinessDay);
        }
    }
}
