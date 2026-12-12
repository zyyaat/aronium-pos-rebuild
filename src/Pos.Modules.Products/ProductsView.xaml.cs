using System.Windows.Controls;
using System.Windows.Input;
using Pos.Core.Models;

namespace Pos.Modules.Products
{
    public partial class ProductsView : UserControl
    {
        public ProductsView()
        {
            InitializeComponent();
            DataContext = new ProductsViewModel();
        }

        private void OnRowDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var viewModel = (ProductsViewModel)DataContext;
            viewModel.EditCommand.Execute(viewModel.Selected);
        }
    }
}
