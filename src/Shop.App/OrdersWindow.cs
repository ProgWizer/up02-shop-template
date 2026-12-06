using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;
namespace Shop.App;

public sealed class OrdersWindow : Window
{
    private readonly Database database;
    private readonly ListBox grid=new(){BorderThickness=new Thickness(0),HorizontalContentAlignment=HorizontalAlignment.Stretch};
    public OrdersWindow(Database database)
    {
        this.database=database;Title=database.Settings.CompanyName+" — заказы";
        Width=1180;Height=700;MinWidth=900;MinHeight=500;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new DockPanel{Margin=new Thickness(24)};Content=root;
        var heading=new DockPanel{Margin=new Thickness(0,0,0,18)};
        heading.Children.Add(new TextBlock{Text="Заказы",FontSize=26,FontWeight=FontWeights.Bold});
        heading.Children.Add(new TextBlock{Text=database.CurrentUser?.FullName,HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Center});
        DockPanel.SetDock(heading,Dock.Top);root.Children.Add(heading);
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,Margin=new Thickness(0,16,0,0)};
        if(database.CurrentUser?.CanManage==true)
        {
            buttons.Children.Add(Ui.Button("Добавить заказ",()=>Edit(null)));
            buttons.Children.Add(Ui.Button("Изменить",()=>{if(grid.SelectedItem is Order o)Edit(o);else Ui.Info(this,"Выберите заказ.");}));
            buttons.Children.Add(Ui.Button("Удалить",Delete));
        }
        buttons.Children.Add(Ui.Button("Назад",()=>Close()));DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);
        grid.SetValue(ScrollViewer.HorizontalScrollBarVisibilityProperty,ScrollBarVisibility.Disabled);
        var itemStyle=new Style(typeof(ListBoxItem));
        itemStyle.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
        itemStyle.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(0)));
        itemStyle.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,12)));
        grid.ItemContainerStyle=itemStyle;
        grid.ItemTemplate=(DataTemplate)XamlReader.Parse("""
            <DataTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
             <Border BorderBrush="#BFB7CB" BorderThickness="1" CornerRadius="5" Padding="14" Background="White">
              <Grid><Grid.ColumnDefinitions><ColumnDefinition Width="*"/><ColumnDefinition Width="165"/></Grid.ColumnDefinitions>
               <StackPanel Margin="0,0,18,0">
                <TextBlock Text="{Binding Articles}" FontSize="17" FontWeight="Bold" TextWrapping="Wrap"/>
                <TextBlock Text="{Binding Status,StringFormat=Статус: {0}}" Margin="0,7,0,0"/>
                <TextBlock Text="{Binding Address,StringFormat=Пункт выдачи: {0}}" TextWrapping="Wrap" Margin="0,5,0,0"/>
                <TextBlock Text="{Binding OrderedAt,StringFormat=Дата заказа: {0:dd.MM.yyyy}}" Margin="0,5,0,0"/>
               </StackPanel>
               <Border Grid.Column="1" BorderBrush="#BFB7CB" BorderThickness="1" Padding="12">
                <StackPanel VerticalAlignment="Center"><TextBlock Text="Дата доставки" HorizontalAlignment="Center"/><TextBlock Text="{Binding DeliveryAt,StringFormat=dd.MM.yyyy}" FontSize="18" FontWeight="Bold" HorizontalAlignment="Center" Margin="0,10,0,0"/></StackPanel>
               </Border>
              </Grid>
             </Border>
            </DataTemplate>
            """);
        grid.MouseDoubleClick+=(_,_)=>{if(database.CurrentUser?.CanManage==true && grid.SelectedItem is Order o)Edit(o);};
        root.Children.Add(grid);Refresh();
    }
    private void Refresh()=>grid.ItemsSource=database.Orders();
    private void Edit(Order? order)
    {
        try{if(new OrderWindow(database,order){Owner=this}.ShowDialog()==true)Refresh();}catch(Exception ex){Ui.Error(this,ex);}
    }
    private void Delete()
    {
        if(grid.SelectedItem is not Order order){Ui.Info(this,"Выберите заказ.");return;}
        if(MessageBox.Show(this,$"Удалить заказ №{order.Id}?","Удаление заказа",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
        try{database.DeleteOrder(order.Id);Refresh();Ui.Info(this,"Заказ удален.");}catch(Exception ex){Ui.Error(this,ex);}
    }
}
