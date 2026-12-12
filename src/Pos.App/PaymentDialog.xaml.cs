using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Pos.Core.Models;

namespace Pos.App
{
    /// <summary>Payment dialog: method selection, quick-cash buttons, change calculation.</summary>
    public partial class PaymentDialog : Window
    {
        private readonly decimal _total;
        private PaymentMethod _method = PaymentMethod.Cash;

        public PaymentDialog(decimal total)
        {
            InitializeComponent();
            _total = total;
            TotalText.Text = total.ToString("N2") + " ج.م";
            GivenBox.Text = total.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public PaymentMethod Method { get { return _method; } }
        public decimal Given { get; private set; }
        public decimal Change { get; private set; }

        private void OnMethodChanged(object sender, RoutedEventArgs e)
        {
            _method = CashRadio != null && CashRadio.IsChecked == true ? PaymentMethod.Cash : PaymentMethod.Card;
            if (CardRadio != null && CardRadio.IsChecked == true)
                GivenBox.Text = _total.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void OnGivenChanged(object sender, TextChangedEventArgs e)
        {
            UpdateChange();
        }

        private void OnExact(object sender, RoutedEventArgs e)
        {
            GivenBox.Text = _total.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private void OnQuick50(object sender, RoutedEventArgs e) { GivenBox.Text = "50"; }
        private void OnQuick100(object sender, RoutedEventArgs e) { GivenBox.Text = "100"; }
        private void OnQuick200(object sender, RoutedEventArgs e) { GivenBox.Text = "200"; }
        private void OnQuick500(object sender, RoutedEventArgs e) { GivenBox.Text = "500"; }

        private void UpdateChange()
        {
            decimal given;
            bool parsed = decimal.TryParse(GivenBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out given);
            if (!parsed) given = 0m;
            Given = given;
            Change = GivenBox.IsLoaded && given > _total ? given - _total : 0m;
            if (_method == PaymentMethod.Card)
                Change = 0m;
            ChangeText.Text = Change.ToString("N2") + " ج.م";
        }

        private void OnConfirm(object sender, RoutedEventArgs e)
        {
            UpdateChange();
            if (_method == PaymentMethod.Cash && Given < _total)
            {
                MessageBox.Show("المبلغ النقدي أقل من إجمالي الفاتورة.", "أرونيوم",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
