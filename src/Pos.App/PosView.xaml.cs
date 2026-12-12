using System.Windows.Controls;

namespace Pos.App
{
    public partial class PosView : UserControl
    {
        public PosView()
        {
            InitializeComponent();
            DataContext = new PosViewModel();
        }
    }
}
