using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using log4net.Config;
using Pos.Core;
using Pos.Data.SQLite;
using Pos.Toolkit;

namespace Pos.App
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Arabic UI with Latin digits (readable on receipts and reports)
            CultureInfo culture = new CultureInfo("ar-EG");
            culture.NumberFormat.DigitSubstitution = DigitShapes.None;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;

            DispatcherUnhandledException += OnDispatcherException;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            XmlConfigurator.Configure(new FileInfo(Path.Combine(baseDir, "log4net.config")));

            Db.Initialize(Path.Combine(baseDir, "Data", "pos.db"));

            var settings = new SettingsRepository();
            ServiceLocator.Register<ISettingsStore>(settings);
            ServiceLocator.Register<IProductService>(new ProductRepository());
            ServiceLocator.Register<IOrderService>(new OrderRepository());
            ServiceLocator.Register<IStockService>(new StockRepository());
            ServiceLocator.Register<IReportService>(new ReportRepository());

            // the business-day clock reads its start hour from settings — the heart of the fix
            BusinessClock.SetStartHourProvider(() => settings.GetDouble(BusinessClock.StartHourKey, 0d));

            SeedData.EnsureSeed();
            Log.Info("application started, business day " + Session.BusinessDay.ToString("yyyy-MM-dd"));

            var loader = new ModuleLoader(Path.Combine(baseDir, "Modules"));
            loader.Load();

            var window = new MainWindow(loader.Modules);
            MainWindow = window;
            window.Show();
        }

        private void OnDispatcherException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            Log.Error("unhandled UI exception", e.Exception);
            MessageBox.Show("حدث خطأ غير متوقع:\n" + e.Exception.Message, "أرونيوم",
                MessageBoxButton.OK, MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
