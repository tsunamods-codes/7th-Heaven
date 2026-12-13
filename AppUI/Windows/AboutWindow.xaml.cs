using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;
using AppCore;
using AppUI;
using AppUI.Classes;
using AppUI.ViewModels;

namespace AppUI.Windows
{
    /// <summary>
    /// Interaction logic for InputTextWindow.xaml
    /// </summary>
    public partial class AboutWindow : Window
    {
        public AboutWindow()
        {
            InitializeComponent();

            this.Title = string.Format(
                ResourceHelper.Get(StringKey.AboutWindowTitle),
                App.GetAppName(),
                App.GetAppVersion()
            );
            btnClose.Focus();
        }

        private void btnClose_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = true;
            this.Close();
        }

        private void Hyperlink_RequestNavigate(object sender, RequestNavigateEventArgs e)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo(e.Uri.AbsoluteUri)
            {
                UseShellExecute = true,
            };
            Process.Start(startInfo);
            e.Handled = true;
        }
    }
}
