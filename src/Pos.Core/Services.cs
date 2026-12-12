using System;
using System.Collections.Generic;
using Pos.Core.Models;

namespace Pos.Core
{
    /// <summary>Key/value application settings, persisted by the storage layer.</summary>
    public interface ISettingsStore
    {
        string GetString(string key, string fallback);
        double GetDouble(string key, double fallback);
        int GetInt(string key, int fallback);
        bool GetBool(string key, bool fallback);
        void Set(string key, string value);
        IDictionary<string, string> GetAll();
    }

    public interface IProductService
    {
        IList<Category> GetCategories();
        Category SaveCategory(Category category);
        void DeleteCategory(int categoryId);
        IList<Product> GetProducts(bool includeInactive);
        Product SaveProduct(Product product);
        void DeleteProduct(int productId);
        Product FindByBarcode(string barcode);
    }

    public interface IOrderService
    {
        /// <summary>Next receipt number for the business day: {yyyyMMdd}-{seq}. Sequence resets daily.</summary>
        string NextNumber(DateTime businessDay);
        /// <summary>Persists the completed order (items, payment, stock movements) atomically.</summary>
        void Complete(Order order);
        /// <summary>Marks an existing order void; stock movements are reversed.</summary>
        void VoidOrder(int orderId);
        Order GetByNumber(string number);
        IList<Order> GetOrders(DateTime fromBusinessDay, DateTime toBusinessDay, OrderStatus? status);
        IList<Payment> GetPayments(DateTime fromBusinessDay, DateTime toBusinessDay);
    }

    public interface IStockService
    {
        double GetStock(int productId);
        IList<StockLevel> GetLevels(string filter);
        IList<StockMovement> GetHistory(int productId, DateTime fromBusinessDay, DateTime toBusinessDay);
        IList<StockMovement> GetRecentMovements(int take);
        /// <summary>Records a purchase/adjustment/return movement.</summary>
        void RecordMovement(MovementType type, int productId, double qty, string note);
        /// <summary>Inventory count: records one movement of (counted - current).</summary>
        void InventorySet(int productId, double countedQty, string note);
    }

    public interface IReportService
    {
        IList<DaySales> GetDailySales(DateTime fromBusinessDay, DateTime toBusinessDay);
        IList<ProductSales> GetProductSales(DateTime fromBusinessDay, DateTime toBusinessDay, int take);
        DayReport GetDayReport(DateTime businessDay);
    }

    /// <summary>Tiny service container; the composition root (Pos.App) registers implementations.</summary>
    public static class ServiceLocator
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<T>(T implementation) where T : class
        {
            lock (Services)
            {
                Services[typeof(T)] = implementation;
            }
        }

        public static T Get<T>() where T : class
        {
            lock (Services)
            {
                object value;
                Services.TryGetValue(typeof(T), out value);
                return (T)value;
            }
        }

        public static void Clear()
        {
            lock (Services)
            {
                Services.Clear();
            }
        }
    }
}
