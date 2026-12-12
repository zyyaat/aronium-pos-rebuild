using System.Windows;

namespace Pos.Toolkit
{
    /// <summary>Small single-value input dialog shared across modules.</summary>
    public partial class PromptDialog : Window
    {
        public PromptDialog(string title, string initial = "")
        {
            InitializeComponent();
            TitleText.Text = title;
            Title = title;
            ValueBox.Text = initial;
            ValueBox.SelectAll();
        }

        public string Value { get { return ValueBox.Text; } }

        private void OnOk(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
        }

        private void OnCancel(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
