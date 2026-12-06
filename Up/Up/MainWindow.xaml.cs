using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace Up
{
    public partial class MainWindow : Window
    {
        private bool ready;
        public MainWindow()
        {
            InitializeComponent();
            CompanyTitle.Text = "ВелосипедДрайв";
            string logo = Path.Combine(Core.ImagesFolder, "icon.png");
            if (File.Exists(logo)) LoginLogo.Source = HeaderLogo.Source = new BitmapImage(new Uri(logo));
            FilterInput.DisplayMemberPath = "";
            FilterInput.SelectedValuePath = "";
            FilterInput.ItemsSource = new[] { "Все диапазоны", "0–11,99 %", "12–18,99 %", "19 % и более" };
            LoginInput.Focus();
        }

        private void LoginClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Core.CurrentUser = null;
                string login = LoginInput.Text.Trim();
                if (login.Length == 0 || PasswordInput.Password.Length == 0)
                { LoginError.Text = "Введите логин и пароль."; return; }
                var user = Core.DB.Users.AsNoTracking().FirstOrDefault(u => u.Login == login);
                if (user == null || !Core.VerifyPassword(user, PasswordInput.Password))
                { LoginError.Text = "Неверный логин или пароль."; PasswordInput.Clear(); return; }
                Core.CurrentUser = user;
                OpenCatalog();
            }
            catch (Exception ex) { Core.ShowError(this, ex); }
        }
        private void GuestClick(object sender, RoutedEventArgs e)
        {
            Core.CurrentUser = null;
            try { OpenCatalog(); } catch (Exception ex) { Core.ShowError(this, ex); }
        }
        private void OpenCatalog()
        {
            ready = false;
            UserName.Text = Core.CurrentUser == null ? "Гость" : Core.CurrentUser.FullName;
            UserRole.Text = Core.IsAdmin ? "Администратор" : Core.CanSearch ? "Менеджер" : Core.CurrentUser == null ? "Просмотр каталога" : "Клиент";
            SearchPanel.Visibility = Core.CanSearch ? Visibility.Visible : Visibility.Collapsed;
            AdminButtons.Visibility = Core.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = Core.CanSearch ? Visibility.Visible : Visibility.Collapsed;
            SearchInput.Clear(); FilterInput.SelectedIndex = 0; SortInput.SelectedIndex = 0;
            ready = true;
            RefreshProducts();
            LoginPanel.Visibility = Visibility.Collapsed; CatalogPanel.Visibility = Visibility.Visible;
            Title = "ВелосипедДрайв — товары"; PasswordInput.Clear(); LoginError.Text = "";
        }
        private void LogoutClick(object sender, RoutedEventArgs e)
        {
            ready = false; Core.CurrentUser = null; Core.ResetDB();
            ProductList.ItemsSource = null; CatalogPanel.Visibility = Visibility.Collapsed; LoginPanel.Visibility = Visibility.Visible;
            PasswordInput.Clear(); LoginError.Text = ""; Title = "ВелосипедДрайв — вход"; LoginInput.Focus();
        }
        private void RefreshProducts()
        {
            if (!ready) return;
            try
            {
                IEnumerable<Products> products = Core.DB.Products.AsNoTracking().Include(p => p.Categories)
                    .Include(p => p.Manufacturers).Include(p => p.Suppliers).Include(p => p.Units).OrderBy(p => p.Id).ToList();
                if (Core.CanSearch)
                {
                    string[] words = SearchInput.Text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    products = products.Where(p => words.All(word => string.Join(" ", p.Article, p.Name, p.Description, p.Categories.Name,
                        p.Manufacturers.Name, p.Suppliers.Name, p.Units.Name, p.ImagePath).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0));
                    if (FilterInput.SelectedIndex == 1) products = products.Where(p => p.Discount < 12);
                    if (FilterInput.SelectedIndex == 2) products = products.Where(p => p.Discount >= 12 && p.Discount < 19);
                    if (FilterInput.SelectedIndex == 3) products = products.Where(p => p.Discount >= 19);
                    switch (SortInput.SelectedIndex)
                    {
                        case 1: products = products.OrderBy(p => p.Quantity); break;
                        case 2: products = products.OrderByDescending(p => p.Quantity); break;
                        case 3: products = products.OrderBy(p => p.Price); break;
                        case 4: products = products.OrderByDescending(p => p.Price); break;
                        case 5: products = products.OrderBy(p => p.Discount); break;
                        case 6: products = products.OrderByDescending(p => p.Discount); break;
                    }
                }
                var result = products.ToList(); ProductList.ItemsSource = result;
                CountLabel.Text = "Товаров: " + result.Count;
                EmptyLabel.Visibility = result.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
                StatusLabel.Text = Core.IsAdmin ? "Выберите товар для изменения. Двойной щелчок открывает карточку." : "Актуальные цены и остатки товаров";
            }
            catch (Exception ex) { Core.ShowError(this, ex); }
        }
        private void SearchChanged(object sender, TextChangedEventArgs e) { RefreshProducts(); }
        private void FilterChanged(object sender, SelectionChangedEventArgs e) { RefreshProducts(); }
        private void AddProductClick(object sender, RoutedEventArgs e) { EditProduct(null); }
        private void EditProductClick(object sender, RoutedEventArgs e)
        {
            var product = ProductList.SelectedItem as Products;
            if (product == null) { MessageBox.Show(this, "Выберите товар.", "Информация"); return; }
            EditProduct(product.Id);
        }
        private void ProductDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var product = ProductList.SelectedItem as Products;
            if (Core.IsAdmin && product != null) EditProduct(product.Id);
        }
        private void EditProduct(int? id)
        {
            if (!Core.IsAdmin) return;
            try { new ProductWindow(id) { Owner = this }.ShowDialog(); RefreshProducts(); }
            catch (Exception ex) { Core.ShowError(this, ex); }
        }
        private void DeleteProductClick(object sender, RoutedEventArgs e)
        {
            if (!Core.IsAdmin) return;
            var selected = ProductList.SelectedItem as Products;
            if (selected == null) { MessageBox.Show(this, "Выберите товар.", "Информация"); return; }
            if (MessageBox.Show(this, "Удалить товар «" + selected.Name + "»?", "Удаление товара", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                if (Core.DB.OrderItems.Any(i => i.ProductId == selected.Id))
                    throw new InvalidOperationException("Товар входит в заказ. Удалить его нельзя.");
                var product = Core.DB.Products.Find(selected.Id);
                if (product == null) throw new InvalidOperationException("Товар уже удален. Обновите список.");
                Core.DB.Products.Remove(product); Core.DB.SaveChanges();
                ProductWindow.RemoveUnusedImage(selected.ImagePath); RefreshProducts();
            }
            catch (Exception ex) { Core.ResetDB(); Core.ShowError(this, ex); }
        }
        private void OrdersClick(object sender, RoutedEventArgs e)
        {
            if (!Core.CanSearch) return;
            try { new OrdersWindow() { Owner = this }.ShowDialog(); }
            catch (Exception ex) { Core.ShowError(this, ex); }
        }
    }
}
