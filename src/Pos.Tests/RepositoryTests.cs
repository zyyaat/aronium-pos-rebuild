using System;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pos.Core;
using Pos.Core.Models;
using Pos.Data.SQLite;

#if NETFRAMEWORK

namespace Pos.Tests
{
    /// <summary>
    /// End-to-end storage tests on a temporary SQLite file. These are the regression tests for
    /// the original problem: a receipt created after midnight must be grouped under its business
    /// day, not its calendar date, in every report.
    /// </summary>
    [TestClass]
    public class RepositoryTests
    {
        private string _dbPath;

        [TestInitialize]
        public void Setup()
        {
            _dbPath = Path.Combine(Path.GetTempPath(), "postest_" + Guid.NewGuid().ToString("N") + ".db");
            Db.Initialize(_dbPath);
            var settings = new SettingsRepository();
            ServiceLocator.Register<ISettingsStore>(settings);
            BusinessClock.SetStartHourProvider(() => settings.GetDouble(BusinessClock.StartHourKey, 0d));
        }

        [TestCleanup]
        public void Cleanup()
        {
            ServiceLocator.Clear();
            BusinessClock.SetStartHourProvider(null);
            if (File.Exists(_dbPath))
                File.Delete(_dbPath);
        }

        [TestMethod]
        public void CompleteOrder_PersistsItemsPaymentAndStock()
        {
            var products = new ProductRepository();
            var orders = new OrderRepository();
            var stock = new StockRepository();

            products.SaveCategory(new Category { Name = "عام" });
            var product = products.SaveProduct(new Product { Name = "صنف تجريبي", Price = 100m, TaxPercent = 14m, Unit = "قطعة" });

            stock.RecordMovement(MovementType.Purchase, product.Id, 10, "توريد");
            Assert.AreEqual(10d, stock.GetStock(product.Id));

            var order = new Order { BusinessDate = Session.BusinessDay, DateCreated = DateTime.Now };
            order.AddItem(product, 3);
            order.SetPayment(PaymentMethod.Cash, order.Total, 0m);
            orders.Complete(order);

            Assert.AreEqual(1, orders.GetOrders(Session.BusinessDay, Session.BusinessDay, OrderStatus.Completed).Count);
            Assert.AreEqual(7d, stock.GetStock(product.Id)); // 10 - 3

            DayReport report = new ReportRepository().GetDayReport(Session.BusinessDay);
            Assert.AreEqual(1, report.OrderCount);
            Assert.AreEqual(300m, report.Net);
            Assert.AreEqual(300m, report.Cash);

            var loaded = orders.GetByNumber(order.Number);
            Assert.IsNotNull(loaded);
            Assert.AreEqual(1, loaded.Items.Count);
            Assert.IsNotNull(loaded.Payment);
            Assert.AreEqual(order.Total, loaded.Total);
        }

        [TestMethod]
        public void ReportsGroupByBusinessDate_NotByRealTime()
        {
            var products = new ProductRepository();
            var orders = new OrderRepository();
            var product = products.SaveProduct(new Product { Name = "X", Price = 50m });

            // simulate: a receipt created at 01:30 (real time) belongs to YESTERDAY's business day
            DateTime today = Session.BusinessDay;
            var lateNightOrder = new Order
            {
                BusinessDate = today.AddDays(-1),     // business classification
                DateCreated = DateTime.Now.Date.AddHours(1).AddMinutes(30)
            };
            lateNightOrder.AddItem(product, 2);
            lateNightOrder.SetPayment(PaymentMethod.Cash, lateNightOrder.Total, 0m);
            orders.Complete(lateNightOrder);

            DayReport yesterday = new ReportRepository().GetDayReport(today.AddDays(-1));
            DayReport todayReport = new ReportRepository().GetDayReport(today);
            Assert.AreEqual(100m, yesterday.Net, "the after-midnight receipt must be in yesterday's business day");
            Assert.AreEqual(0, todayReport.OrderCount);

            var daily = new ReportRepository().GetDailySales(today.AddDays(-6), today);
            Assert.AreEqual(100m, daily.Single(d => d.BusinessDate == today.AddDays(-1)).Total);
            Assert.AreEqual(0m, daily.Single(d => d.BusinessDate == today).Total);
        }

        [TestMethod]
        public void VoidOrder_ReversesStockAndClearsPayments()
        {
            var products = new ProductRepository();
            var orders = new OrderRepository();
            var stock = new StockRepository();
            var product = products.SaveProduct(new Product { Name = "V", Price = 20m });

            var order = new Order { BusinessDate = Session.BusinessDay, DateCreated = DateTime.Now };
            order.AddItem(product, 2);
            order.SetPayment(PaymentMethod.Cash, order.Total, 0m);
            orders.Complete(order);
            Assert.AreEqual(-2d, stock.GetStock(product.Id));

            int orderId = orders.GetOrders(Session.BusinessDay, Session.BusinessDay, OrderStatus.Completed).First().Id;
            orders.VoidOrder(orderId);

            Assert.AreEqual(0d, stock.GetStock(product.Id));
            DayReport report = new ReportRepository().GetDayReport(Session.BusinessDay);
            Assert.AreEqual(0, report.OrderCount);
        }

        [TestMethod]
        public void StartHourApplied_QueriesUseBusinessWindows()
        {
            var settings = ServiceLocator.Get<ISettingsStore>();
            settings.Set(BusinessClock.StartHourKey, "7");
            try
            {
                Assert.AreEqual(7d, BusinessClock.StartHour);
                var products = new ProductRepository();
                var product = products.SaveProduct(new Product { Name = "Y", Price = 30m });

                var orders = new OrderRepository();
                DateTime now = DateTime.Now;
                DateTime businessDay = BusinessClock.GetBusinessDate(now);

                var order = new Order { BusinessDate = businessDay, DateCreated = now };
                order.AddItem(product, 1);
                order.SetPayment(PaymentMethod.Card, order.Total, 0m);
                orders.Complete(order);

                DayReport report = new ReportRepository().GetDayReport(businessDay);
                Assert.AreEqual(30m, report.Net);
                Assert.AreEqual(30m, report.Card);
            }
            finally
            {
                settings.Set(BusinessClock.StartHourKey, "0");
            }
        }
    }
}

#endif
