using System;
using System.Globalization;
using System.Windows;

namespace Pos.Modules.Stock
{
    public partial class QtyDialog : Window
    {
        public QtyDialog(string title, string product, string hint)
        {
            InitializeComponent();
            Title = title;
            TitleText.Text = title;
            ProductText.Text = product;
            HintText.Text = hint;
            ValueBox.Focus();
        }

        public double Value { get; private set; }
        public string Note { get { return NoteBox.Text; } }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            double value;
            if (!double.TryParse(ValueBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out value))
            {
                MessageBox.Show("أدخل كمية صحيحة.", Title, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            Value = value;
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
