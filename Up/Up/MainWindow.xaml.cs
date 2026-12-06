using System.Windows;
using System.Windows.Controls;
using System.Windows.Navigation;

namespace Up
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            MainFrame.Navigate(new LoginPage());
        }

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            MainFrame.RemoveBackEntry();
            Title = "ВелосипедДрайв — " + ((Page)e.Content).Title;
        }
    }
}
