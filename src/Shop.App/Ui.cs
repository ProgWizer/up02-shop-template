using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Data.SqlClient;
namespace Shop.App;
internal static class Ui
{
    public static string Message(Exception ex)
    {
        while(ex.InnerException!=null && ex is System.Data.Entity.Infrastructure.DbUpdateException or System.Data.Entity.Core.UpdateException or System.Data.Entity.Core.EntityException)
            ex=ex.InnerException;
        return ex is SqlException sql ? sql.Number switch
    {
        547=>"Действие нарушает связи данных. Товар, входящий в заказ, удалить нельзя. Проверьте выбранные значения.",
        2601 or 2627=>"Запись с таким артикулом уже существует. Укажите другой артикул.",
        -2 or 53 or 2 or 40=>"Не удалось подключиться к базе данных. Проверьте, что SQL Server запущен и база магазина создана.",
        _=>"Ошибка базы данных. Проверьте подключение к SQL Server и повторите действие."
    } : ex.Message;
    }
    public static void Error(Window owner,Exception ex)=>MessageBox.Show(owner,Message(ex),"Ошибка",MessageBoxButton.OK,MessageBoxImage.Error);
    public static void Info(Window owner,string message)=>MessageBox.Show(owner,message,"Информация",MessageBoxButton.OK,MessageBoxImage.Information);
    public static Button Button(string text,Action action)
    {
        var button=new Button{Content=text};button.Click+=(_,_)=>action();return button;
    }
    public static TextBox Text(string value="",int maxLength=0)=>new(){Text=value,MaxLength=maxLength,Margin=new Thickness(0,0,0,12)};
    public static ComboBox Choice(List<Lookup> items,int id=0)
    {
        var combo=new ComboBox{ItemsSource=items,DisplayMemberPath="Name",SelectedValuePath="Id",Margin=new Thickness(0,0,0,12)};
        if(id>0)combo.SelectedValue=id;else if(items.Count>0)combo.SelectedIndex=0;
        return combo;
    }
    public static int Id(ComboBox combo)=>combo.SelectedValue is int id ? id : throw new ArgumentException("Выберите значение из списка.");
    public static void Field(Panel panel,string label,FrameworkElement input)
    {
        panel.Children.Add(new TextBlock{Text=label,Margin=new Thickness(0,0,0,5)});
        System.Windows.Automation.AutomationProperties.SetName(input,label);
        panel.Children.Add(input);
    }
    public static BitmapImage Image(string path)
    {
        var bitmap=new BitmapImage();bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;
        bitmap.UriSource=new Uri(Path.GetFullPath(path));bitmap.EndInit();bitmap.Freeze();return bitmap;
    }
    public static void RemoveUnusedImage(Database database,string? fileName)
    {
        if(fileName==null || string.IsNullOrWhiteSpace(fileName) || fileName.Equals("picture.png",StringComparison.OrdinalIgnoreCase))return;
        // Удаляем только файл из каталога фотографий, на который больше нет ссылок.
        if(database.ImageInUse(fileName))return;
        string path=Path.Combine(database.Settings.ImageDirectory,Path.GetFileName(fileName));
        try{if(File.Exists(path))File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
}
