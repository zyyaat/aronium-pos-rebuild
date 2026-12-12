using System.Windows.Controls;

namespace Pos.Modules.Workflow
{
    public partial class WorkflowView : UserControl
    {
        public WorkflowView()
        {
            InitializeComponent();
            DataContext = new WorkflowViewModel();
        }
    }
}
