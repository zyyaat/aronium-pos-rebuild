using System;
using Pos.Core.Mvvm;

namespace Pos.Core.Models
{
    public class Category : ObservableObject
    {
        private int _id;
        private string _name;
        private int _sortOrder;

        public int Id { get { return _id; } set { SetProperty(ref _id, value); } }
        public string Name { get { return _name; } set { SetProperty(ref _name, value); } }
        public int SortOrder { get { return _sortOrder; } set { SetProperty(ref _sortOrder, value); } }

        public override string ToString() => Name;
    }

    /// <summary>Catalog product; the receipt stores a snapshot of name/price at sale time.</summary>
    public class Product : ObservableObject
    {
        private int _id;
        private string _name;
        private string _barcode;
        private decimal _price;
        private decimal _cost;
        private decimal _taxPercent;
        private int? _categoryId;
        private string _categoryName;
        private string _unit = "قطعة";
        private bool _isActive = true;

        public int Id { get { return _id; } set { SetProperty(ref _id, value); } }
        public string Name { get { return _name; } set { SetProperty(ref _name, value); } }
        public string Barcode { get { return _barcode; } set { SetProperty(ref _barcode, value); } }
        /// <summary>Selling price, tax inclusive (UseTaxInclusiveSalesPrice semantics of the original app).</summary>
        public decimal Price { get { return _price; } set { SetProperty(ref _price, value); } }
        public decimal Cost { get { return _cost; } set { SetProperty(ref _cost, value); } }
        /// <summary>VAT percentage contained in the selling price (e.g. 14 for 14%).</summary>
        public decimal TaxPercent { get { return _taxPercent; } set { SetProperty(ref _taxPercent, value); } }
        public int? CategoryId { get { return _categoryId; } set { SetProperty(ref _categoryId, value); } }
        /// <summary>Display-only category name resolved by the repository.</summary>
        public string CategoryName { get { return _categoryName; } set { SetProperty(ref _categoryName, value); } }
        public string Unit { get { return _unit; } set { SetProperty(ref _unit, value); } }
        public bool IsActive { get { return _isActive; } set { SetProperty(ref _isActive, value); } }

        public override string ToString() => Name;
    }
}
