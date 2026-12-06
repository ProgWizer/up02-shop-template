using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace Up
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
            CompanyTitle.Text = "СтройМатериалы";
            string logo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "icon.png");
            if (File.Exists(logo))
            {
                LoginLogo.Source = new BitmapImage(new Uri(logo));
            }
        }

        private void LoginClick(object sender, RoutedEventArgs e)
        {
            string login = LoginInput.Text.Trim();
            string password = PasswordInput.Password;
            if (login == "" || password == "")
            {
                LoginError.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                var user = Core.DB.Users.AsNoTracking().FirstOrDefault(u => u.Login == login);
                if (user == null || user.Password != password)
                {
                    LoginError.Text = "Неверный логин или пароль.";
                    PasswordInput.Clear();
                    return;
                }

                Core.CurrentUser = user;
                PasswordInput.Clear();
                NavigationService.Navigate(new ProductsPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GuestClick(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
