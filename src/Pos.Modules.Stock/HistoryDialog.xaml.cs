using System;
using System.Windows;
using Pos.Core;
using Pos.Core.Models;

namespace Pos.Modules.Stock
{
    public partial class HistoryDialog : Window
    {
        public HistoryDialog(int productId, string productName)
        {
            InitializeComponent();
            HeaderText.Text = "حركات الصنف: " + productName;
            DateTime from = Session.BusinessDay.AddDays(-90);
            DateTime to = Session.BusinessDay;
            Grid.ItemsSource = ServiceLocator.Get<IStockService>().GetHistory(productId, from, to);
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
