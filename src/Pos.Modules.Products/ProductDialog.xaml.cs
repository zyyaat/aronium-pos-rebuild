using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using Pos.Core.Models;

namespace Pos.Modules.Products
{
    public partial class ProductDialog : Window
    {
        public ProductDialog(Product product, IList<Category> categories)
        {
            InitializeComponent();
            CategoryBox.ItemsSource = categories;
            if (product != null)
            {
                NameBox.Text = product.Name;
                BarcodeBox.Text = product.Barcode;
                PriceBox.Text = product.Price.ToString("0.##", CultureInfo.InvariantCulture);
                CostBox.Text = product.Cost.ToString("0.##", CultureInfo.InvariantCulture);
                TaxBox.Text = product.TaxPercent.ToString("0.##", CultureInfo.InvariantCulture);
                UnitBox.Text = product.Unit;
                ActiveBox.IsChecked = product.IsActive;
                if (product.CategoryId.HasValue)
                    CategoryBox.SelectedItem = categories.FirstOrDefault(c => c.Id == product.CategoryId.Value);
            }
            Result = product ?? new Product();
        }

        public Product Result { get; private set; }

        private void OnSave(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(NameBox.Text))
            {
                MessageBox.Show("اسم الصنف مطلوب.", "صنف", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            decimal price;
            if (!decimal.TryParse(PriceBox.Text, NumberStyles.Any, CultureInfo.InvariantCulture, out price) || price < 0)
            {
                MessageBox.Show("سعر البيع غير صحيح.", "صنف", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            decimal cost = Parse(CostBox.Text);
            decimal tax = Parse(TaxBox.Text);

            Result.Name = NameBox.Text.Trim();
            Result.Barcode = string.IsNullOrWhiteSpace(BarcodeBox.Text) ? null : BarcodeBox.Text.Trim();
            Result.Price = price;
            Result.Cost = cost;
            Result.TaxPercent = tax;
            Result.Unit = string.IsNullOrWhiteSpace(UnitBox.Text) ? "قطعة" : UnitBox.Text.Trim();
            Result.IsActive = ActiveBox.IsChecked == true;
            var category = CategoryBox.SelectedItem as Category;
            Result.CategoryId = category == null ? (int?)null : category.Id;
            DialogResult = true;
        }

        private static decimal Parse(string text)
        {
            decimal value;
            return decimal.TryParse(text, NumberStyles.Any, CultureInfo.InvariantCulture, out value) ? value : 0m;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
