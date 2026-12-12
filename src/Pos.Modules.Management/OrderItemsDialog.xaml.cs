using System.Windows;
using Pos.Core.Models;

namespace Pos.Modules.Management
{
    public partial class OrderItemsDialog : Window
    {
        public OrderItemsDialog(Order order)
        {
            InitializeComponent();
            HeaderText.Text = "فاتورة " + order.Number;
            MetaText.Text = string.Format("يوم العمل: {0:yyyy-MM-dd}   |   الحالة: {1}   |   الإجمالي: {2:N2} ج.م   |   الخصم: {3:N2}",
                order.BusinessDate, order.StatusName, order.Total, order.Discount);
            Grid.ItemsSource = order.Items;
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }
    }
}
