using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Up
{
    public partial class ProductsPage : Page
    {
        private bool ready;
        public ProductsPage()
        {
            InitializeComponent();
            string logo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "icon.png");
            if (File.Exists(logo))
            {
                HeaderLogo.Source = new BitmapImage(new Uri(logo));
            }

            if (Core.CurrentUser == null)
            {
                UserName.Text = "Гость";
                UserRole.Text = "Просмотр каталога";
            }
            else
            {
                UserName.Text = Core.CurrentUser.FullName;
                if (Core.CurrentUser.RoleId == 3)
                {
                    UserRole.Text = "Администратор";
                }

                if (Core.CurrentUser.RoleId == 2)
                {
                    UserRole.Text = "Менеджер";
                }

                if (Core.CurrentUser.RoleId == 1)
                {
                    UserRole.Text = "Клиент";
                }
            }

            if (Core.CurrentUser == null || Core.CurrentUser.RoleId == 1)
            {
                SearchPanel.Visibility = Visibility.Collapsed;
                OrdersButton.Visibility = Visibility.Collapsed;
            }

            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                AdminButtons.Visibility = Visibility.Collapsed;
            }

            FilterInput.ItemsSource = new[]
            {
                "Все диапазоны",
                "0–11,99 %",
                "12–18,99 %",
                "19 % и более"
            };
            FilterInput.SelectedIndex = 0;
            SortInput.SelectedIndex = 0;
            ready = true;
            RefreshProducts();
        }

        private void RefreshProducts()
        {
            if (!ready)
            {
                return;
            }

            try
            {
                var products = Core.DB.Products.AsNoTracking().Include(p => p.Categories).Include(p => p.Manufacturers).Include(p => p.Suppliers).Include(p => p.Units).OrderBy(p => p.Id).ToList();
                if (Core.CurrentUser != null && (Core.CurrentUser.RoleId == 2 || Core.CurrentUser.RoleId == 3))
                {
                    string[] words = SearchInput.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (string word in words)
                    {
                        products = products.Where(p => string.Join(" ", p.Article, p.Name, p.Description, p.Categories.Name, p.Manufacturers.Name, p.Suppliers.Name, p.Units.Name, p.ImagePath).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                    }

                    if (FilterInput.SelectedIndex == 1)
                    {
                        products = products.Where(p => p.Discount < 12).ToList();
                    }

                    if (FilterInput.SelectedIndex == 2)
                    {
                        products = products.Where(p => p.Discount >= 12 && p.Discount < 19).ToList();
                    }

                    if (FilterInput.SelectedIndex == 3)
                    {
                        products = products.Where(p => p.Discount >= 19).ToList();
                    }

                    switch (SortInput.SelectedIndex)
                    {
                        case 1:
                            products = products.OrderBy(p => p.Quantity).ToList();
                            break;
                        case 2:
                            products = products.OrderByDescending(p => p.Quantity).ToList();
                            break;
                        case 3:
                            products = products.OrderBy(p => p.Price).ToList();
                            break;
                        case 4:
                            products = products.OrderByDescending(p => p.Price).ToList();
                            break;
                        case 5:
                            products = products.OrderBy(p => p.Discount).ToList();
                            break;
                        case 6:
                            products = products.OrderByDescending(p => p.Discount).ToList();
                            break;
                    }
                }

                ProductList.ItemsSource = products;
                CountLabel.Text = "Товаров: " + products.Count;
                if (products.Count == 0)
                {
                    EmptyLabel.Visibility = Visibility.Visible;
                }
                else
                {
                    EmptyLabel.Visibility = Visibility.Collapsed;
                }

                StatusLabel.Text = "Выберите товар из списка";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SearchChanged(object sender, TextChangedEventArgs e)
        {
            RefreshProducts();
        }

        private void FilterChanged(object sender, SelectionChangedEventArgs e)
        {
            RefreshProducts();
        }

        private void LogoutClick(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            NavigationService.Navigate(new LoginPage());
        }

        private void AddProductClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            NavigationService.Navigate(new ProductEditPage(null));
        }

        private void EditProductClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            var product = ProductList.SelectedItem as Products;
            if (product == null)
            {
                MessageBox.Show("Выберите товар.", "Информация");
                return;
            }

            NavigationService.Navigate(new ProductEditPage(product.Id));
        }

        private void ProductDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            var product = ProductList.SelectedItem as Products;
            if (product != null)
            {
                NavigationService.Navigate(new ProductEditPage(product.Id));
            }
        }

        private void DeleteProductClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            var selected = ProductList.SelectedItem as Products;
            if (selected == null)
            {
                MessageBox.Show("Выберите товар.", "Информация");
                return;
            }

            if (Core.DB.OrderItems.Any(i => i.ProductId == selected.Id))
            {
                MessageBox.Show("Товар входит в заказ. Удалить его нельзя.", "Информация");
                return;
            }

            if (MessageBox.Show("Удалить товар «" + selected.Name + "»?", "Удаление товара", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }

            Products product = null;
            try
            {
                product = Core.DB.Products.Find(selected.Id);
                Core.DB.Products.Remove(product);
                Core.DB.SaveChanges();
                ProductEditPage.RemoveUnusedImage(selected.ImagePath);
                RefreshProducts();
            }
            catch (Exception ex)
            {
                if (product != null)
                {
                    Core.DB.Entry(product).State = EntityState.Detached;
                }

                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OrdersClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId == 1)
            {
                return;
            }

            NavigationService.Navigate(new OrdersPage());
        }
    }
}
