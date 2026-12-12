using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Data.SQLite
{
    /// <summary>Stock levels and movements; everything is business-day stamped.</summary>
    public class StockRepository : IStockService
    {
        public double GetStock(int productId)
        {
            object value = Db.Scalar("SELECT COALESCE(SUM(Qty), 0) FROM StockMovement WHERE ProductId = @id",
                Db.P("@id", productId));
            return Db.ToDouble(value);
        }

        public IList<StockLevel> GetLevels(string filter)
        {
            string where = string.IsNullOrWhiteSpace(filter)
                ? "WHERE p.IsActive = 1"
                : "WHERE p.IsActive = 1 AND (p.Name LIKE @f OR p.Barcode LIKE @f)";
            return Db.Query<StockLevel>(
                "SELECT p.Id, p.Name, p.Cost, COALESCE((SELECT SUM(m.Qty) FROM StockMovement m WHERE m.ProductId = p.Id), 0) AS Qty " +
                "FROM Product p " + where + " ORDER BY p.Name COLLATE NOCASE",
                r => new StockLevel
                {
                    ProductId = Convert.ToInt32(r["Id"]),
                    ProductName = Convert.ToString(r["Name"]),
                    Cost = Db.ToDecimal(r["Cost"]),
                    Qty = Db.ToDouble(r["Qty"])
                },
                Db.P("@f", "%" + (filter ?? "").Trim() + "%"));
        }

        public IList<StockMovement> GetHistory(int productId, DateTime fromBusinessDay, DateTime toBusinessDay)
        {
            return Db.Query<StockMovement>(
                "SELECT m.Id, m.ProductId, p.Name, m.Qty, m.Type, m.DateCreated, m.BusinessDate, m.OrderId, m.Note " +
                "FROM StockMovement m JOIN Product p ON p.Id = m.ProductId " +
                "WHERE m.ProductId = @id AND m.BusinessDate BETWEEN @from AND @to ORDER BY m.Id DESC",
                MapMovement,
                Db.P("@id", productId), Db.P("@from", Db.BDate(fromBusinessDay)), Db.P("@to", Db.BDate(toBusinessDay)));
        }

        public IList<StockMovement> GetRecentMovements(int take)
        {
            return Db.Query<StockMovement>(
                "SELECT m.Id, m.ProductId, p.Name, m.Qty, m.Type, m.DateCreated, m.BusinessDate, m.OrderId, m.Note " +
                "FROM StockMovement m JOIN Product p ON p.Id = m.ProductId " +
                "ORDER BY m.Id DESC LIMIT @take",
                MapMovement, Db.P("@take", take));
        }

        public void RecordMovement(MovementType type, int productId, double qty, string note)
        {
            DateTime now = DateTime.Now;
            Db.Execute(
                "INSERT INTO StockMovement(ProductId, Qty, Type, DateCreated, BusinessDate, OrderId, Note) " +
                "VALUES(@pid, @qty, @type, @created, @bday, @oid, @note)",
                Db.P("@pid", productId), Db.P("@qty", qty), Db.P("@type", (int)type),
                Db.P("@created", Db.SDate(now)), Db.P("@bday", Db.BDate(Session.BusinessDay)),
                Db.P("@oid", DBNull.Value), Db.P("@note", note));
            Log.Info(string.Format("stock {0}: product={1} qty={2} businessDay={3:yyyy-MM-dd}",
                type, productId, qty, Session.BusinessDay));
        }

        public void InventorySet(int productId, double countedQty, string note)
        {
            double current = GetStock(productId);
            double diff = countedQty - current;
            if (Math.Abs(diff) < 0.000001)
                return;
            RecordMovement(MovementType.Inventory, productId, diff,
                string.IsNullOrEmpty(note) ? "جرد: محسوب " + countedQty.ToString("0.###") : note);
        }

        private static StockMovement MapMovement(SQLiteDataReader r)
        {
            return new StockMovement
            {
                Id = Convert.ToInt32(r["Id"]),
                ProductId = Convert.ToInt32(r["ProductId"]),
                ProductName = Convert.ToString(r["Name"]),
                Qty = Db.ToDouble(r["Qty"]),
                Type = (MovementType)Convert.ToInt32(r["Type"]),
                DateCreated = Db.ToSDate(r["DateCreated"]),
                BusinessDate = Db.ToBDate(r["BusinessDate"]),
                OrderId = r["OrderId"] is DBNull ? (int?)null : Convert.ToInt32(r["OrderId"]),
                Note = Convert.ToString(r["Note"])
            };
        }
    }
}
