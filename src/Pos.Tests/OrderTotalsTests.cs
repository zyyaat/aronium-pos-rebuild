using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Tests
{
    [TestClass]
    public class OrderTotalsTests
    {
        [TestMethod]
        public void TaxIsExtractedFromInclusivePrice()
        {
            var order = new Order { BusinessDate = new DateTime(2026, 12, 12) };
            order.AddItem(new Product { Id = 1, Name = "A", Price = 100m, TaxPercent = 14m }, 1);
            Assert.AreEqual(100m, order.SubTotal);
            // 100 / 1.14 = 87.719 → VAT = 12.281 → 12.28
            Assert.AreEqual(12.28m, order.TaxTotal);
            Assert.AreEqual(100m, order.Total);
        }

        [TestMethod]
        public void ZeroTaxProduct_HasNoExtractedVat()
        {
            var order = new Order();
            order.AddItem(new Product { Id = 1, Name = "A", Price = 5m, TaxPercent = 0m }, 2);
            Assert.AreEqual(10m, order.SubTotal);
            Assert.AreEqual(0m, order.TaxTotal);
            Assert.AreEqual(10m, order.Total);
        }

        [TestMethod]
        public void LineDiscount_ReducesTotalAndTax()
        {
            var order = new Order();
            order.AddItem(new Product { Id = 1, Name = "A", Price = 100m, TaxPercent = 14m }, 1);
            order.Items[0].DiscountPercent = 50m;
            order.Recalculate();
            Assert.AreEqual(50m, order.SubTotal);
            Assert.AreEqual(6.14m, order.TaxTotal); // 50 - 50/1.14 = 6.14
        }

        [TestMethod]
        public void ReceiptDiscount_ReducesTotalNotTax()
        {
            var order = new Order();
            order.AddItem(new Product { Id = 1, Name = "A", Price = 100m, TaxPercent = 14m }, 1);
            order.Discount = 20m;
            Assert.AreEqual(100m, order.SubTotal);
            Assert.AreEqual(80m, order.Total);
            Assert.AreEqual(12.28m, order.TaxTotal);
        }

        [TestMethod]
        public void SameProductAddedTwice_MergesQuantities()
        {
            var order = new Order();
            order.AddItem(new Product { Id = 7, Name = "A", Price = 10m }, 1);
            order.AddItem(new Product { Id = 7, Name = "A", Price = 10m }, 2);
            Assert.AreEqual(1, order.Items.Count);
            Assert.AreEqual(3d, order.Items[0].Qty);
            Assert.AreEqual(30m, order.Total);
        }

        [TestMethod]
        public void ReceiptNeverGoesNegative()
        {
            var order = new Order();
            order.AddItem(new Product { Id = 1, Name = "A", Price = 10m }, 1);
            order.Discount = 999m;
            Assert.AreEqual(0m, order.Total);
        }

        [TestMethod]
        public void DocumentNumbers_SequencePerBusinessDay()
        {
            var store = new FakeSettings();
            ServiceLocator.Register<ISettingsStore>(store);
            try
            {
                var repository = new Pos.Data.SQLite.OrderRepository();
                var day = new DateTime(2026, 12, 12);
                Assert.AreEqual("20261212-001", repository.NextNumber(day));
                Assert.AreEqual("20261212-002", repository.NextNumber(day));
                Assert.AreEqual("20261212-003", repository.NextNumber(day));
                Assert.AreEqual("20261213-001", repository.NextNumber(day.AddDays(1)));
            }
            finally
            {
                ServiceLocator.Clear();
            }
        }

        private sealed class FakeSettings : ISettingsStore
        {
            private readonly System.Collections.Generic.Dictionary<string, string> _map =
                new System.Collections.Generic.Dictionary<string, string>();

            public string GetString(string key, string fallback)
            {
                string value;
                return _map.TryGetValue(key, out value) ? value : fallback;
            }

            public double GetDouble(string key, double fallback)
            {
                double parsed;
                string text = GetString(key, null);
                return text != null && double.TryParse(text, out parsed) ? parsed : fallback;
            }

            public int GetInt(string key, int fallback)
            {
                int parsed;
                string text = GetString(key, null);
                return text != null && int.TryParse(text, out parsed) ? parsed : fallback;
            }

            public bool GetBool(string key, bool fallback)
            {
                string text = GetString(key, null);
                return text == null ? fallback : text == "1";
            }

            public void Set(string key, string value)
            {
                _map[key] = value;
            }

            public System.Collections.Generic.IDictionary<string, string> GetAll()
            {
                return _map;
            }
        }
    }
}
