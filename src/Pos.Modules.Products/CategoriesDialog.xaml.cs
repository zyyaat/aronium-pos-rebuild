using System.Linq;
using System.Windows;
using Pos.Core;
using Pos.Core.Models;
using Pos.Toolkit;

namespace Pos.Modules.Products
{
    public partial class CategoriesDialog : Window
    {
        private readonly IProductService _products;

        public CategoriesDialog()
        {
            InitializeComponent();
            _products = ServiceLocator.Get<IProductService>();
            Reload();
        }

        private void Reload()
        {
            List.ItemsSource = _products.GetCategories();
        }

        private Category Selected
        {
            get { return List.SelectedItem as Category; }
        }

        private void OnAdd(object sender, RoutedEventArgs e)
        {
            string name = Prompt("اسم التصنيف الجديد:");
            if (string.IsNullOrWhiteSpace(name))
                return;
            _products.SaveCategory(new Category { Name = name.Trim() });
            Reload();
        }

        private void OnRename(object sender, RoutedEventArgs e)
        {
            Category category = Selected;
            if (category == null)
                return;
            string name = Prompt("الاسم الجديد للتصنيف:", category.Name);
            if (string.IsNullOrWhiteSpace(name))
                return;
            category.Name = name.Trim();
            _products.SaveCategory(category);
            Reload();
        }

        private void OnDelete(object sender, RoutedEventArgs e)
        {
            Category category = Selected;
            if (category == null)
                return;
            if (MessageBox.Show("حذف التصنيف \"" + category.Name + "\"؟ المنتجات ستبقى بدون تصنيف.",
                    "التصنيفات", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            _products.DeleteCategory(category.Id);
            Reload();
        }

        private void OnClose(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private static string Prompt(string title, string initial = "")
        {
            var window = new PromptDialog(title, initial) { Owner = Application.Current.MainWindow };
            return window.ShowDialog() == true ? window.Value : null;
        }
    }
}
