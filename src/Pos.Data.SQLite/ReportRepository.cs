using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Data.SQLite
{
    /// <summary>
    /// Sales reports. Every aggregation filters on the BusinessDate column — never on raw
    /// timestamps — so a receipt paid at 01:30 always lands in its own business day.
    /// </summary>
    public class ReportRepository : IReportService
    {
        public IList<DaySales> GetDailySales(DateTime fromBusinessDay, DateTime toBusinessDay)
        {
            var rows = Db.Query<DaySales>(
                "SELECT BusinessDate, COUNT(*) AS Orders, COALESCE(SUM(Total), 0) AS Total FROM SalesOrder " +
                "WHERE Status = @done AND BusinessDate BETWEEN @from AND @to GROUP BY BusinessDate ORDER BY BusinessDate",
                r => new DaySales
                {
                    BusinessDate = Db.ToBDate(r["BusinessDate"]),
                    OrderCount = Convert.ToInt32(r["Orders"]),
                    Total = Db.ToDecimal(r["Total"])
                },
                Db.P("@done", (int)OrderStatus.Completed),
                Db.P("@from", Db.BDate(fromBusinessDay)), Db.P("@to", Db.BDate(toBusinessDay)));

            // fill missing days so charts and tables show the whole range
            var map = new Dictionary<string, DaySales>();
            foreach (DaySales row in rows)
                map[Db.BDate(row.BusinessDate)] = row;

            var result = new List<DaySales>();
            for (DateTime day = fromBusinessDay.Date; day <= toBusinessDay.Date; day = day.AddDays(1))
            {
                DaySales existing;
                if (!map.TryGetValue(Db.BDate(day), out existing))
                    existing = new DaySales { BusinessDate = day, OrderCount = 0, Total = 0m };
                result.Add(existing);
            }
            return result;
        }

        public IList<ProductSales> GetProductSales(DateTime fromBusinessDay, DateTime toBusinessDay, int take)
        {
            return Db.Query<ProductSales>(
                "SELECT i.ProductName, SUM(i.Qty) AS Qty, SUM(i.LineTotal) AS Total " +
                "FROM OrderItem i JOIN SalesOrder o ON o.Id = i.OrderId " +
                "WHERE o.Status = @done AND o.BusinessDate BETWEEN @from AND @to " +
                "GROUP BY i.ProductName ORDER BY Total DESC LIMIT @take",
                r => new ProductSales
                {
                    ProductName = Convert.ToString(r["ProductName"]),
                    Qty = Db.ToDouble(r["Qty"]),
                    Total = Db.ToDecimal(r["Total"])
                },
                Db.P("@done", (int)OrderStatus.Completed),
                Db.P("@from", Db.BDate(fromBusinessDay)), Db.P("@to", Db.BDate(toBusinessDay)),
                Db.P("@take", take));
        }

        public DayReport GetDayReport(DateTime businessDay)
        {
            var report = new DayReport { BusinessDate = businessDay };

            Db.Query<object[]>(
                "SELECT COUNT(*), COALESCE(SUM(SubTotal), 0), COALESCE(SUM(Discount), 0), " +
                "COALESCE(SUM(TaxTotal), 0), COALESCE(SUM(Total), 0) FROM SalesOrder " +
                "WHERE Status = @done AND BusinessDate = @day",
                r =>
                {
                    report.OrderCount = Convert.ToInt32(r[0]);
                    report.Gross = Db.ToDecimal(r[1]);
                    report.Discounts = Db.ToDecimal(r[2]);
                    report.Tax = Db.ToDecimal(r[3]);
                    report.Net = Db.ToDecimal(r[4]);
                    return new object[0];
                },
                Db.P("@done", (int)OrderStatus.Completed),
                Db.P("@day", Db.BDate(businessDay)));

            foreach (var payment in Db.Query<Payment>(
                "SELECT Method, COALESCE(SUM(Amount), 0) AS Total FROM Payment WHERE BusinessDate = @day GROUP BY Method",
                r => new Payment
                {
                    Method = (PaymentMethod)Convert.ToInt32(r["Method"]),
                    Amount = Db.ToDecimal(r["Total"])
                }, Db.P("@day", Db.BDate(businessDay))))
            {
                if (payment.Method == PaymentMethod.Cash) report.Cash = payment.Amount;
                else report.Card = payment.Amount;
            }
            return report;
        }
    }
}
