using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using Microsoft.Win32;
using Pos.Core;
using Pos.Core.Models;
using Pos.Core.Mvvm;

namespace Pos.Modules.Products
{
    public class ProductsViewModel : ObservableObject
    {
        private readonly IProductService _products;
        private ObservableCollection<Product> _items;
        private ICollectionView _itemsView;
        private string _searchText = "";
        private Product _selected;

        public ProductsViewModel()
        {
            _products = ServiceLocator.Get<IProductService>();
            AddCommand = new RelayCommand(() => Edit(null));
            EditCommand = new RelayCommand<Product>(Edit);
            DeleteCommand = new RelayCommand<Product>(Delete);
            CategoriesCommand = new RelayCommand(ManageCategories);
            ExportCommand = new RelayCommand(ExportCsv);
            Reload();
        }

        public RelayCommand AddCommand { get; }
        public RelayCommand<Product> EditCommand { get; }
        public RelayCommand<Product> DeleteCommand { get; }
        public RelayCommand CategoriesCommand { get; }
        public RelayCommand ExportCommand { get; }

        public ICollectionView ItemsView { get { return _itemsView; } }
        public Product Selected { get { return _selected; } set { SetProperty(ref _selected, value); } }

        public string SearchText
        {
            get { return _searchText; }
            set { if (SetProperty(ref _searchText, value)) _itemsView.Refresh(); }
        }

        public int TotalCount { get { return _items == null ? 0 : _items.Count; } }

        private bool Filter(object item)
        {
            if (string.IsNullOrWhiteSpace(_searchText))
                return true;
            string text = _searchText.Trim();
            var product = (Product)item;
            return (product.Name != null && product.Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase) >= 0)
                || (product.Barcode != null && product.Barcode.IndexOf(text, StringComparison.Ordinal) >= 0);
        }

        private void Reload()
        {
            _items = new ObservableCollection<Product>(_products.GetProducts(true));
            _itemsView = CollectionViewSource.GetDefaultView(_items);
            _itemsView.Filter = Filter;
            RaisePropertyChanged(nameof(ItemsView));
            RaisePropertyChanged(nameof(TotalCount));
        }

        private void Edit(Product product)
        {
            bool isNew = product == null;
            var target = isNew ? new Product() : Clone(product);
            var dialog = new ProductDialog(target, _products.GetCategories())
            {
                Owner = Application.Current.MainWindow
            };
            if (dialog.ShowDialog() != true)
                return;
            _products.SaveProduct(dialog.Result);
            Log.Info("product saved: " + dialog.Result.Name);
            Reload();
            RelayCommand.Refresh();
        }

        private void Delete(Product product)
        {
            if (product == null)
                return;
            if (MessageBox.Show("تعطيل الصنف \"" + product.Name + "\"؟", "المنتجات",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                return;
            _products.DeleteProduct(product.Id);
            Reload();
            RelayCommand.Refresh();
        }

        private void ManageCategories()
        {
            new CategoriesDialog { Owner = Application.Current.MainWindow }.ShowDialog();
            Reload();
        }

        private void ExportCsv()
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV|*.csv",
                FileName = "Products_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv"
            };
            if (dialog.ShowDialog() != true)
                return;
            string[][] rows = _items.Select(p => new[]
            {
                p.Id.ToString(), p.Name, p.Barcode, p.CategoryName, p.Price.ToString("N2"),
                p.Cost.ToString("N2"), p.TaxPercent.ToString("N2"), p.Unit, p.IsActive ? "نشط" : "معطل"
            }).ToArray();
            Csv.WriteFile(dialog.FileName,
                "الرقم,الصنف,الباركود,التصنيف,سعر البيع,التكلفة,ض.ق.م %,الوحدة,الحالة", rows);
            MessageBox.Show("تم تصدير " + rows.Length + " صنف.", "المنتجات",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private static Product Clone(Product source)
        {
            return new Product
            {
                Id = source.Id,
                Name = source.Name,
                Barcode = source.Barcode,
                Price = source.Price,
                Cost = source.Cost,
                TaxPercent = source.TaxPercent,
                CategoryId = source.CategoryId,
                CategoryName = source.CategoryName,
                Unit = source.Unit,
                IsActive = source.IsActive
            };
        }
    }
}
