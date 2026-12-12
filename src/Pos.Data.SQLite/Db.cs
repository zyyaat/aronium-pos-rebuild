using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.IO;
using Pos.Core;

namespace Pos.Data.SQLite
{
    /// <summary>
    /// SQLite access layer: connection factory, schema creation and small ADO.NET helpers.
    /// Dates are stored as text: DateCreated "yyyy-MM-dd HH:mm:ss.fff" (real time) and
    /// BusinessDate "yyyy-MM-dd" (business day), so queries are plain BETWEEN comparisons.
    /// </summary>
    public static class Db
    {
        private static string _connectionString;

        public const string DateCreatedFormat = "yyyy-MM-dd HH:mm:ss.fff";
        public const string BusinessDateFormat = "yyyy-MM-dd";

        public static void Initialize(string databasePath)
        {
            string dir = Path.GetDirectoryName(Path.GetFullPath(databasePath));
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            var builder = new SQLiteConnectionStringBuilder
            {
                DataSource = Path.GetFullPath(databasePath),
                DateTimeKind = DateTimeKind.Local,
                ForeignKeys = true,
                JournalMode = SQLiteJournalModeEnum.Wal
            };
            _connectionString = builder.ConnectionString;

            Execute(SchemaSql);
            Log.Info("database ready: " + databasePath);
        }

        public static SQLiteConnection Open()
        {
            if (_connectionString == null)
                throw new InvalidOperationException("Db.Initialize must run first");
            var connection = new SQLiteConnection(_connectionString);
            connection.Open();
            return connection;
        }

        public static int Execute(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection connection = Open())
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteNonQuery();
            }
        }

        public static object Scalar(string sql, params SQLiteParameter[] parameters)
        {
            using (SQLiteConnection connection = Open())
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                return command.ExecuteScalar();
            }
        }

        public static List<T> Query<T>(string sql, Func<SQLiteDataReader, T> map, params SQLiteParameter[] parameters)
        {
            var results = new List<T>();
            using (SQLiteConnection connection = Open())
            using (var command = new SQLiteCommand(sql, connection))
            {
                command.Parameters.AddRange(parameters);
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                        results.Add(map(reader));
                }
            }
            return results;
        }

        /// <summary>Runs the action inside one transaction; rolls back on any exception.</summary>
        public static void InTransaction(Action<SQLiteConnection> action)
        {
            using (SQLiteConnection connection = Open())
            {
                using (SQLiteTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        action(connection);
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        // ---- parameter helpers -------------------------------------------------

        public static SQLiteParameter P(string name, object value) => new SQLiteParameter(name, value ?? DBNull.Value);

        public static string SDate(DateTime value) => value.ToString(DateCreatedFormat);
        public static string BDate(DateTime value) => value.ToString(BusinessDateFormat);
        public static DateTime ToSDate(object value) => DateTime.ParseExact(Convert.ToString(value), DateCreatedFormat, null);
        public static DateTime ToBDate(object value) => DateTime.ParseExact(Convert.ToString(value), BusinessDateFormat, null);
        public static decimal ToDecimal(object value) => value == null || value is DBNull ? 0m : Convert.ToDecimal(value);
        public static double ToDouble(object value) => value == null || value is DBNull ? 0d : Convert.ToDouble(value);

        // ---- schema -------------------------------------------------------------

        private const string SchemaSql = @"
CREATE TABLE IF NOT EXISTS Settings (
    Key   TEXT PRIMARY KEY,
    Value TEXT
);

CREATE TABLE IF NOT EXISTS Category (
    Id        INTEGER PRIMARY KEY AUTOINCREMENT,
    Name      TEXT NOT NULL,
    SortOrder INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS Product (
    Id         INTEGER PRIMARY KEY AUTOINCREMENT,
    Name       TEXT NOT NULL,
    Barcode    TEXT,
    Price      REAL NOT NULL DEFAULT 0,
    Cost       REAL NOT NULL DEFAULT 0,
    TaxPercent REAL NOT NULL DEFAULT 0,
    CategoryId INTEGER,
    Unit       TEXT,
    IsActive   INTEGER NOT NULL DEFAULT 1,
    CreatedAt  TEXT
);

CREATE TABLE IF NOT EXISTS SalesOrder (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    Number       TEXT,
    DateCreated  TEXT NOT NULL,
    BusinessDate TEXT NOT NULL,
    Status       INTEGER NOT NULL DEFAULT 0,
    CustomerName TEXT,
    SubTotal     REAL NOT NULL DEFAULT 0,
    Discount     REAL NOT NULL DEFAULT 0,
    TaxTotal     REAL NOT NULL DEFAULT 0,
    Total        REAL NOT NULL DEFAULT 0,
    Note         TEXT
);

CREATE INDEX IF NOT EXISTS IX_SalesOrder_BusinessDate ON SalesOrder(BusinessDate, Status);

CREATE TABLE IF NOT EXISTS OrderItem (
    Id              INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId         INTEGER NOT NULL REFERENCES SalesOrder(Id),
    ProductId       INTEGER,
    ProductName     TEXT NOT NULL,
    Unit            TEXT,
    Qty             REAL NOT NULL DEFAULT 1,
    UnitPrice       REAL NOT NULL DEFAULT 0,
    DiscountPercent REAL NOT NULL DEFAULT 0,
    TaxPercent      REAL NOT NULL DEFAULT 0,
    LineTotal       REAL NOT NULL DEFAULT 0,
    TaxAmount       REAL NOT NULL DEFAULT 0
);

CREATE INDEX IF NOT EXISTS IX_OrderItem_Order ON OrderItem(OrderId);

CREATE TABLE IF NOT EXISTS Payment (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    OrderId      INTEGER NOT NULL REFERENCES SalesOrder(Id),
    Method       INTEGER NOT NULL,
    Amount       REAL NOT NULL DEFAULT 0,
    Given        REAL NOT NULL DEFAULT 0,
    Change       REAL NOT NULL DEFAULT 0,
    DateCreated  TEXT NOT NULL,
    BusinessDate TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS IX_Payment_BusinessDate ON Payment(BusinessDate);

CREATE TABLE IF NOT EXISTS StockMovement (
    Id           INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId    INTEGER NOT NULL REFERENCES Product(Id),
    Qty          REAL NOT NULL DEFAULT 0,
    Type         INTEGER NOT NULL,
    DateCreated  TEXT NOT NULL,
    BusinessDate TEXT NOT NULL,
    OrderId      INTEGER,
    Note         TEXT
);

CREATE INDEX IF NOT EXISTS IX_StockMovement_Product ON StockMovement(ProductId, BusinessDate);
";
    }
}
