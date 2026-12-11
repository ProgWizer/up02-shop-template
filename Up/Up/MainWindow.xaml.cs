using System.Windows;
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
            // Убираем предыдущую страницу из истории после каждого перехода.
            // После выхода нельзя вернуться назад на страницы прежнего пользователя.
            MainFrame.RemoveBackEntry();
        }
    }
}
