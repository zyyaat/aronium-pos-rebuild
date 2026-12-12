using System.Collections.Generic;
using System.Windows;
using Pos.Core.Modules;

namespace Pos.App
{
    public partial class MainWindow : Window
    {
        public MainWindow(List<IModule> modules)
        {
            InitializeComponent();
            DataContext = new MainViewModel(modules);
        }
    }
}
