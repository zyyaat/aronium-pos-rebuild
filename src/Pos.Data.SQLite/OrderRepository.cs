using System;
using System.Collections.Generic;
using System.Data.SQLite;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Data.SQLite
{
    /// <summary>
    /// Orders and payments. Complete() persists order + items + payment + sale stock movements in
    /// one transaction; receipt numbering is a per-business-day sequence stored in Settings.
    /// </summary>
    public class OrderRepository : IOrderService
    {
        public string NextNumber(DateTime businessDay)
        {
            string key = "DocSeq:" + Db.BDate(businessDay);
            ISettingsStore settings = ServiceLocator.Get<ISettingsStore>();
            int seq = settings.GetInt(key, 0) + 1;
            settings.Set(key, seq.ToString(System.Globalization.CultureInfo.InvariantCulture));
            return businessDay.ToString("yyyyMMdd") + "-" + seq.ToString("000");
        }

        public void Complete(Order order)
        {
            if (order.Status != OrderStatus.Completed)
                order.Status = OrderStatus.Completed;
            order.Recalculate();
            if (string.IsNullOrEmpty(order.Number))
                order.Number = NextNumber(order.BusinessDate);
            if (order.DateCreated == default(DateTime))
                order.DateCreated = DateTime.Now;

            Db.InTransaction(connection =>
            {
                order.Id = Convert.ToInt32(Exec(connection,
                    "INSERT INTO SalesOrder(Number, DateCreated, BusinessDate, Status, CustomerName, SubTotal, Discount, TaxTotal, Total, Note) " +
                    "VALUES(@num, @created, @bday, @status, @cust, @sub, @disc, @tax, @total, @note); SELECT last_insert_rowid();",
                    Db.P("@num", order.Number), Db.P("@created", Db.SDate(order.DateCreated)),
                    Db.P("@bday", Db.BDate(order.BusinessDate)), Db.P("@status", (int)order.Status),
                    Db.P("@cust", order.CustomerName), Db.P("@sub", (double)order.SubTotal),
                    Db.P("@disc", (double)order.Discount), Db.P("@tax", (double)order.TaxTotal),
                    Db.P("@total", (double)order.Total), Db.P("@note", order.Note)));

                foreach (OrderItem item in order.Items)
                {
                    item.OrderId = order.Id;
                    item.Id = Convert.ToInt32(Exec(connection,
                        "INSERT INTO OrderItem(OrderId, ProductId, ProductName, Unit, Qty, UnitPrice, DiscountPercent, TaxPercent, LineTotal, TaxAmount) " +
                        "VALUES(@oid, @pid, @pname, @unit, @qty, @price, @disc, @tax, @line, @taxamt); SELECT last_insert_rowid();",
                        Db.P("@oid", item.OrderId), Db.P("@pid", item.ProductId), Db.P("@pname", item.ProductName),
                        Db.P("@unit", item.Unit), Db.P("@qty", item.Qty), Db.P("@price", (double)item.UnitPrice),
                        Db.P("@disc", (double)item.DiscountPercent), Db.P("@tax", (double)item.TaxPercent),
                        Db.P("@line", (double)item.LineTotal), Db.P("@taxamt", (double)item.TaxAmount)));

                    if (item.ProductId > 0)
                        InsertMovement(connection, item.ProductId, -item.Qty, MovementType.Sale,
                            order.DateCreated, order.BusinessDate, order.Id, "فاتورة " + order.Number);
                }

                if (order.Payment != null)
                {
                    Exec(connection,
                        "INSERT INTO Payment(OrderId, Method, Amount, Given, Change, DateCreated, BusinessDate) " +
                        "VALUES(@oid, @method, @amount, @given, @change, @created, @bday)",
                        Db.P("@oid", order.Id), Db.P("@method", (int)order.Payment.Method),
                        Db.P("@amount", (double)order.Payment.Amount), Db.P("@given", (double)order.Payment.Given),
                        Db.P("@change", (double)order.Payment.Change),
                        Db.P("@created", Db.SDate(order.Payment.DateCreated)),
                        Db.P("@bday", Db.BDate(order.Payment.BusinessDate)));
                }
            });

            Log.Info(string.Format("order {0} completed: total={1} items={2} businessDay={3:yyyy-MM-dd}",
                order.Number, order.Total, order.Items.Count, order.BusinessDate));
        }

        public void VoidOrder(int orderId)
        {
            Order order = GetById(orderId);
            if (order == null || order.Status != OrderStatus.Completed)
                return;

            Db.InTransaction(connection =>
            {
                Exec(connection, "UPDATE SalesOrder SET Status = @status WHERE Id = @id",
                    Db.P("@status", (int)OrderStatus.Void), Db.P("@id", orderId));

                DateTime now = DateTime.Now;
                foreach (OrderItem item in order.Items)
                {
                    if (item.ProductId > 0)
                        InsertMovement(connection, item.ProductId, item.Qty, MovementType.Return,
                            now, Session.BusinessDay, orderId, "إلغاء فاتورة " + order.Number);
                }
                Exec(connection, "DELETE FROM Payment WHERE OrderId = @id", Db.P("@id", orderId));
            });
            Log.Warn("order " + order.Number + " voided");
        }

        public Order GetByNumber(string number)
        {
            var ids = Db.Query<int>("SELECT Id FROM SalesOrder WHERE Number = @num",
                r => Convert.ToInt32(r["Id"]), Db.P("@num", number));
            return ids.Count > 0 ? LoadOrder(ids[0]) : null;
        }

        public IList<Order> GetOrders(DateTime fromBusinessDay, DateTime toBusinessDay, OrderStatus? status)
        {
            return Db.Query<Order>(
                "SELECT Id FROM SalesOrder WHERE BusinessDate BETWEEN @from AND @to " +
                (status.HasValue ? "AND Status = @status " : "") + "ORDER BY Id DESC",
                r => LoadOrder(Convert.ToInt32(r["Id"])),
                Db.P("@from", Db.BDate(fromBusinessDay)), Db.P("@to", Db.BDate(toBusinessDay)),
                Db.P("@status", status.HasValue ? (object)(int)status.Value : DBNull.Value));
        }

        public IList<Payment> GetPayments(DateTime fromBusinessDay, DateTime toBusinessDay)
        {
            return Db.Query<Payment>(
                "SELECT Id, OrderId, Method, Amount, Given, Change, DateCreated, BusinessDate FROM Payment " +
                "WHERE BusinessDate BETWEEN @from AND @to ORDER BY Id DESC",
                r => new Payment
                {
                    Id = Convert.ToInt32(r["Id"]),
                    OrderId = Convert.ToInt32(r["OrderId"]),
                    Method = (PaymentMethod)Convert.ToInt32(r["Method"]),
                    Amount = Db.ToDecimal(r["Amount"]),
                    Given = Db.ToDecimal(r["Given"]),
                    Change = Db.ToDecimal(r["Change"]),
                    DateCreated = Db.ToSDate(r["DateCreated"]),
                    BusinessDate = Db.ToBDate(r["BusinessDate"])
                },
                Db.P("@from", Db.BDate(fromBusinessDay)), Db.P("@to", Db.BDate(toBusinessDay)));
        }

        // ---- helpers ------------------------------------------------------------

        private static int Exec(SQLiteConnection connection, string sql, params SQLiteParameter[] parameters)
        {
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return Convert.ToInt32(command.ExecuteScalar());
            }
        }

        private static void InsertMovement(SQLiteConnection connection, int productId, double qty,
            MovementType type, DateTime created, DateTime businessDay, int? orderId, string note)
        {
            Exec(connection,
                "INSERT INTO StockMovement(ProductId, Qty, Type, DateCreated, BusinessDate, OrderId, Note) " +
                "VALUES(@pid, @qty, @type, @created, @bday, @oid, @note)",
                Db.P("@pid", productId), Db.P("@qty", qty), Db.P("@type", (int)type),
                Db.P("@created", Db.SDate(created)), Db.P("@bday", Db.BDate(businessDay)),
                Db.P("@oid", orderId), Db.P("@note", note));
        }

        private Order LoadOrder(int id)
        {
            var orders = Db.Query<Order>(
                "SELECT Id, Number, DateCreated, BusinessDate, Status, CustomerName, SubTotal, Discount, TaxTotal, Total, Note " +
                "FROM SalesOrder WHERE Id = @id",
                r => new Order
                {
                    Id = Convert.ToInt32(r["Id"]),
                    Number = Convert.ToString(r["Number"]),
                    DateCreated = Db.ToSDate(r["DateCreated"]),
                    BusinessDate = Db.ToBDate(r["BusinessDate"]),
                    Status = (OrderStatus)Convert.ToInt32(r["Status"]),
                    CustomerName = Convert.ToString(r["CustomerName"]),
                    SubTotal = Db.ToDecimal(r["SubTotal"]),
                    Discount = Db.ToDecimal(r["Discount"]),
                    TaxTotal = Db.ToDecimal(r["TaxTotal"]),
                    Total = Db.ToDecimal(r["Total"]),
                    Note = Convert.ToString(r["Note"])
                }, Db.P("@id", id));
            if (orders.Count == 0)
                return null;

            Order order = orders[0];
            Db.Query<int>(
                "SELECT Id, ProductId, ProductName, Unit, Qty, UnitPrice, DiscountPercent, TaxPercent, LineTotal, TaxAmount FROM OrderItem WHERE OrderId = @id",
                r => { LoadItem(order, r); return 0; }, Db.P("@id", id));

            var payments = Db.Query<Payment>(
                "SELECT Id, OrderId, Method, Amount, Given, Change, DateCreated, BusinessDate FROM Payment WHERE OrderId = @id",
                r => new Payment
                {
                    Id = Convert.ToInt32(r["Id"]),
                    OrderId = id,
                    Method = (PaymentMethod)Convert.ToInt32(r["Method"]),
                    Amount = Db.ToDecimal(r["Amount"]),
                    Given = Db.ToDecimal(r["Given"]),
                    Change = Db.ToDecimal(r["Change"]),
                    DateCreated = Db.ToSDate(r["DateCreated"]),
                    BusinessDate = Db.ToBDate(r["BusinessDate"])
                }, Db.P("@id", id));
            if (payments.Count > 0)
                order.Payment = payments[0];
            return order;
        }

        private static void LoadItem(Order order, SQLiteDataReader r)
        {
            order.Items.Add(new OrderItem
            {
                Id = Convert.ToInt32(r["Id"]),
                OrderId = order.Id,
                ProductId = Convert.ToInt32(r["ProductId"]),
                ProductName = Convert.ToString(r["ProductName"]),
                Unit = Convert.ToString(r["Unit"]),
                Qty = Db.ToDouble(r["Qty"]),
                UnitPrice = Db.ToDecimal(r["UnitPrice"]),
                DiscountPercent = Db.ToDecimal(r["DiscountPercent"]),
                TaxPercent = Db.ToDecimal(r["TaxPercent"]),
                LineTotal = Db.ToDecimal(r["LineTotal"]),
                TaxAmount = Db.ToDecimal(r["TaxAmount"])
            });
        }

        private Order GetById(int id)
        {
            return LoadOrder(id);
        }
    }
}
