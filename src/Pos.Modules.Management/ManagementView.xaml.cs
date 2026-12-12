using System.Windows.Controls;

namespace Pos.Modules.Management
{
    public partial class ManagementView : UserControl
    {
        public ManagementView()
        {
            InitializeComponent();
            DataContext = new ManagementViewModel();
        }
    }
}
