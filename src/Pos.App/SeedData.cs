using System.Linq;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.App
{
    /// <summary>First-run seed: a small demo catalog so a fresh install is immediately usable.</summary>
    public static class SeedData
    {
        public static void EnsureSeed()
        {
            ISettingsStore settings = ServiceLocator.Get<ISettingsStore>();
            if (!string.IsNullOrEmpty(settings.GetString("StoreName", null)))
                return; // already seeded (or the store renamed itself)

            settings.Set("StoreName", "متجر أرونيوم");
            settings.Set("BusinessDayStartHour", "0");
            settings.Set("ShowPrintReceiptDialog", "1");
            settings.Set("DefaultQuantity", "1");

            IProductService products = ServiceLocator.Get<IProductService>();
            if (products.GetProducts(true).Count > 0)
                return;

            var drinks = products.SaveCategory(new Category { Name = "مشروبات" });
            var food = products.SaveCategory(new Category { Name = "مواد غذائية" });
            var other = products.SaveCategory(new Category { Name = "أخرى" });

            var seed = new[]
            {
                new Product { Name = "مياه معدنية 600 مل", Price = 5m,  Cost = 3m,  TaxPercent = 14m, CategoryId = drinks.Id, Unit = "زجاجة" },
                new Product { Name = "مشروب غازي 330 مل",  Price = 10m, Cost = 7m,  TaxPercent = 14m, CategoryId = drinks.Id, Unit = "علبة" },
                new Product { Name = "عصير برتقال 1 لتر",  Price = 22m, Cost = 15m, TaxPercent = 14m, CategoryId = drinks.Id, Unit = "عبوة" },
                new Product { Name = "شيبسي كبير",         Price = 15m, Cost = 11m, TaxPercent = 14m, CategoryId = food.Id,   Unit = "كيس" },
                new Product { Name = "بسكويت شوكولاتة",    Price = 12m, Cost = 8m,  TaxPercent = 14m, CategoryId = food.Id,   Unit = "عبوة" },
                new Product { Name = "خبز فينو",           Price = 5m,  Cost = 4m,  TaxPercent = 0m,  CategoryId = food.Id,   Unit = "رغيف" },
                new Product { Name = "علبة حلويات",        Price = 35m, Cost = 24m, TaxPercent = 14m, CategoryId = other.Id,  Unit = "علبة" },
                new Product { Name = "كيس تسوق",           Price = 2m,  Cost = 1m,  TaxPercent = 0m,  CategoryId = other.Id,  Unit = "كيس" }
            };
            foreach (Product product in seed)
            {
                product.Barcode = "6200000000" + (100 + seed.ToList().IndexOf(product)).ToString();
                products.SaveProduct(product);
                ServiceLocator.Get<IStockService>().RecordMovement(MovementType.Purchase, product.Id, 50, "رصيد افتتاحي");
            }
            Log.Info("seeded demo catalog: " + seed.Length + " products");
        }
    }
}
