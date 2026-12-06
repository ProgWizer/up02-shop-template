using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
namespace Shop.App;
public partial class MainWindow : Window
{
    private readonly Database database;
    private bool ready;
    public MainWindow(Database database)
    {
        this.database=database;
        InitializeComponent();
        CompanyTitle.Text=database.Settings.CompanyName;
        Title=database.Settings.CompanyName+" — вход";
        string logo=Path.Combine(database.Settings.ImageDirectory,"icon.png");
        if(File.Exists(logo)) LoginLogo.Source=HeaderLogo.Source=Ui.Image(logo);
        string icon=Path.Combine(database.Settings.ImageDirectory,"icon.ico");
        if(File.Exists(icon)) Icon=BitmapFrame.Create(new Uri(icon));
        LoginInput.Focus();
    }
    private void LoginClick(object sender,RoutedEventArgs e)
    {
        try
        {
            if(string.IsNullOrWhiteSpace(LoginInput.Text) || PasswordInput.Password.Length==0)
            {LoginError.Text="Введите логин и пароль.";return;}
            if(database.Login(LoginInput.Text,PasswordInput.Password)==null)
            {LoginError.Text="Неверный логин или пароль.";PasswordInput.Clear();return;}
            OpenCatalog();
        }
        catch(Exception ex){LoginError.Text=Ui.Message(ex);}
    }
    private void GuestClick(object sender,RoutedEventArgs e)
    {
        database.Logout();
        try{OpenCatalog();}catch(Exception ex){Ui.Error(this,ex);}
    }
    private void OpenCatalog()
    {
        ready=false;
        var user=database.CurrentUser;
        UserName.Text=user?.FullName ?? "Гость";
        UserRole.Text=user?.RoleName ?? "Просмотр каталога";
        SearchPanel.Visibility=user?.CanSearch==true ? Visibility.Visible : Visibility.Collapsed;
        AdminButtons.Visibility=user?.CanManage==true ? Visibility.Visible : Visibility.Collapsed;
        OrdersButton.Visibility=user?.CanSearch==true ? Visibility.Visible : Visibility.Collapsed;
        SearchInput.Clear();SortInput.SelectedIndex=0;
        List<Lookup> filters=[new(0,"Все диапазоны")];
        if(database.Settings.FilterBy=="discount") filters.AddRange([new(1,"0–11,99 %"),new(2,"12–18,99 %"),new(3,"19 % и более")]);
        else
        {
            filters=[new(0,database.Settings.FilterBy=="supplier" ? "Все поставщики" : "Все производители")];
            filters.AddRange(database.Lookup(database.Settings.FilterBy=="supplier" ? "Suppliers" : "Manufacturers"));
        }
        FilterInput.ItemsSource=filters;FilterInput.SelectedIndex=0;
        ready=true;
        RefreshProducts();
        LoginPanel.Visibility=Visibility.Collapsed;CatalogPanel.Visibility=Visibility.Visible;
        Title=database.Settings.CompanyName+" — товары";
        PasswordInput.Clear();LoginError.Text="";
    }
    private void LogoutClick(object sender,RoutedEventArgs e)
    {
        ready=false;database.Logout();ProductList.ItemsSource=null;
        CatalogPanel.Visibility=Visibility.Collapsed;LoginPanel.Visibility=Visibility.Visible;
        PasswordInput.Clear();LoginError.Text="";Title=database.Settings.CompanyName+" — вход";LoginInput.Focus();
    }
    private void RefreshProducts()
    {
        if(!ready)return;
        try
        {
            var products=database.Products(SearchInput.Text,FilterInput.SelectedValue is int id ? id : 0,SortInput.SelectedIndex);
            ProductList.ItemsSource=products;
            CountLabel.Text=$"Товаров: {products.Count}";
            EmptyLabel.Visibility=products.Count==0 ? Visibility.Visible : Visibility.Collapsed;
            StatusLabel.Text=database.CurrentUser?.CanManage==true ? "Выберите товар для изменения. Двойной щелчок открывает карточку." : "Актуальные цены и остатки товаров";
        }
        catch(Exception ex){Ui.Error(this,ex);}
    }
    private void SearchChanged(object sender,TextChangedEventArgs e)=>RefreshProducts();
    private void FilterChanged(object sender,SelectionChangedEventArgs e)=>RefreshProducts();
    private void AddProductClick(object sender,RoutedEventArgs e)=>EditProduct(null);
    private void EditProductClick(object sender,RoutedEventArgs e)
    {
        if(ProductList.SelectedItem is Product product) EditProduct(product);
        else Ui.Info(this,"Выберите товар из списка.");
    }
    private void ProductDoubleClick(object sender,MouseButtonEventArgs e)
    {
        if(database.CurrentUser?.CanManage==true && ProductList.SelectedItem is Product product) EditProduct(product);
    }
    private void EditProduct(Product? product)
    {
        try{if(new ProductWindow(database,product){Owner=this}.ShowDialog()==true)RefreshProducts();}
        catch(Exception ex){Ui.Error(this,ex);}
    }
    private void DeleteProductClick(object sender,RoutedEventArgs e)
    {
        if(ProductList.SelectedItem is not Product product){Ui.Info(this,"Выберите товар из списка.");return;}
        if(MessageBox.Show(this,$"Удалить товар «{product.Name}»?","Удаление товара",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        try{database.DeleteProduct(product.Id);Ui.RemoveUnusedImage(database,product.ImagePath);RefreshProducts();Ui.Info(this,"Товар удален.");}catch(Exception ex){Ui.Error(this,ex);}
    }
    private void OrdersClick(object sender,RoutedEventArgs e)
    {
        try{new OrdersWindow(database){Owner=this}.ShowDialog();}catch(Exception ex){Ui.Error(this,ex);}
    }
}
