using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Up
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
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
                // Только читаем пользователя. EF не будет сохранять изменения этого объекта.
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
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void GuestClick(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
