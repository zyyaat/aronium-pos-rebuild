using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Data.SQLite
{
    public class SettingsRepository : ISettingsStore
    {
        public string GetString(string key, string fallback)
        {
            object value = Db.Scalar("SELECT Value FROM Settings WHERE Key = @key", Db.P("@key", key));
            string text = value as string;
            return text ?? fallback;
        }

        public double GetDouble(string key, double fallback)
        {
            string text = GetString(key, null);
            double parsed;
            return text != null && double.TryParse(text, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
        }

        public int GetInt(string key, int fallback)
        {
            string text = GetString(key, null);
            int parsed;
            return text != null && int.TryParse(text, out parsed) ? parsed : fallback;
        }

        public bool GetBool(string key, bool fallback)
        {
            string text = GetString(key, null);
            return text == null ? fallback : text == "1" || text.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public void Set(string key, string value)
        {
            Db.Execute("INSERT INTO Settings(Key, Value) VALUES(@key, @value) " +
                       "ON CONFLICT(Key) DO UPDATE SET Value = @value",
                Db.P("@key", key), Db.P("@value", value));
        }

        public IDictionary<string, string> GetAll()
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            Db.Query<string>("SELECT Key, Value FROM Settings",
                r =>
                {
                    map.Add(r.GetString(0), r.IsDBNull(1) ? null : r.GetString(1));
                    return r.GetString(0);
                });
            return map;
        }
    }

    public class ProductRepository : IProductService
    {
        public IList<Category> GetCategories()
        {
            return Db.Query<Category>(
                "SELECT Id, Name, SortOrder FROM Category ORDER BY SortOrder, Name",
                r => new Category
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Name = Convert.ToString(r["Name"]),
                    SortOrder = Convert.ToInt32(r["SortOrder"])
                });
        }

        public Category SaveCategory(Category category)
        {
            if (category.Id == 0)
            {
                category.Id = Convert.ToInt32(Db.Scalar(
                    "INSERT INTO Category(Name, SortOrder) VALUES(@name, @sort); SELECT last_insert_rowid();",
                    Db.P("@name", category.Name), Db.P("@sort", category.SortOrder)));
            }
            else
            {
                Db.Execute("UPDATE Category SET Name = @name, SortOrder = @sort WHERE Id = @id",
                    Db.P("@name", category.Name), Db.P("@sort", category.SortOrder), Db.P("@id", category.Id));
            }
            return category;
        }

        public void DeleteCategory(int categoryId)
        {
            Db.Execute("UPDATE Product SET CategoryId = NULL WHERE CategoryId = @id", Db.P("@id", categoryId));
            Db.Execute("DELETE FROM Category WHERE Id = @id", Db.P("@id", categoryId));
        }

        public IList<Product> GetProducts(bool includeInactive)
        {
            string where = includeInactive ? "" : "WHERE p.IsActive = 1";
            return Db.Query<Product>(
                "SELECT p.Id, p.Name, p.Barcode, p.Price, p.Cost, p.TaxPercent, p.CategoryId, c.Name AS CategoryName, " +
                "p.Unit, p.IsActive FROM Product p LEFT JOIN Category c ON c.Id = p.CategoryId " + where +
                " ORDER BY p.Name COLLATE NOCASE",
                MapProduct);
        }

        public Product SaveProduct(Product product)
        {
            if (product.Id == 0)
            {
                product.Id = Convert.ToInt32(Db.Scalar(
                    "INSERT INTO Product(Name, Barcode, Price, Cost, TaxPercent, CategoryId, Unit, IsActive, CreatedAt) " +
                    "VALUES(@name, @barcode, @price, @cost, @tax, @cat, @unit, @active, @created); " +
                    "SELECT last_insert_rowid();",
                    Db.P("@name", product.Name), Db.P("@barcode", product.Barcode),
                    Db.P("@price", (double)product.Price), Db.P("@cost", (double)product.Cost),
                    Db.P("@tax", (double)product.TaxPercent), Db.P("@cat", product.CategoryId),
                    Db.P("@unit", product.Unit), Db.P("@active", product.IsActive ? 1 : 0),
                    Db.P("@created", Db.SDate(DateTime.Now))));
            }
            else
            {
                Db.Execute(
                    "UPDATE Product SET Name = @name, Barcode = @barcode, Price = @price, Cost = @cost, " +
                    "TaxPercent = @tax, CategoryId = @cat, Unit = @unit, IsActive = @active WHERE Id = @id",
                    Db.P("@name", product.Name), Db.P("@barcode", product.Barcode),
                    Db.P("@price", (double)product.Price), Db.P("@cost", (double)product.Cost),
                    Db.P("@tax", (double)product.TaxPercent), Db.P("@cat", product.CategoryId),
                    Db.P("@unit", product.Unit), Db.P("@active", product.IsActive ? 1 : 0),
                    Db.P("@id", product.Id));
            }
            return product;
        }

        public void DeleteProduct(int productId)
        {
            Db.Execute("UPDATE Product SET IsActive = 0 WHERE Id = @id", Db.P("@id", productId));
        }

        public Product FindByBarcode(string barcode)
        {
            if (string.IsNullOrWhiteSpace(barcode))
                return null;
            var found = Db.Query<Product>(
                "SELECT p.Id, p.Name, p.Barcode, p.Price, p.Cost, p.TaxPercent, p.CategoryId, c.Name AS CategoryName, " +
                "p.Unit, p.IsActive FROM Product p LEFT JOIN Category c ON c.Id = p.CategoryId " +
                "WHERE p.Barcode = @bc AND p.IsActive = 1",
                MapProduct, Db.P("@bc", barcode.Trim()));
            return found.Count > 0 ? found[0] : null;
        }

        private static Product MapProduct(SQLiteDataReader r)
        {
            return new Product
            {
                Id = Convert.ToInt32(r["Id"]),
                Name = Convert.ToString(r["Name"]),
                Barcode = Convert.ToString(r["Barcode"]),
                Price = Db.ToDecimal(r["Price"]),
                Cost = Db.ToDecimal(r["Cost"]),
                TaxPercent = Db.ToDecimal(r["TaxPercent"]),
                CategoryId = r["CategoryId"] is DBNull ? (int?)null : Convert.ToInt32(r["CategoryId"]),
                CategoryName = Convert.ToString(r["CategoryName"]),
                Unit = Convert.ToString(r["Unit"]),
                IsActive = Convert.ToInt32(r["IsActive"]) != 0
            };
        }
    }
}
