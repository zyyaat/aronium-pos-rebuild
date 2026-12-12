using System.Windows.Controls;

namespace Pos.Modules.Stock
{
    public partial class StockView : UserControl
    {
        public StockView()
        {
            InitializeComponent();
            DataContext = new StockViewModel();
        }
    }
}
