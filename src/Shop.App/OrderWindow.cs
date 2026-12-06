using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
namespace Shop.App;

/// <summary>Редактирование заказа и набора его товаров.</summary>
public sealed class OrderWindow : Window
{
    private readonly Database database;
    private readonly Order? original;
    private readonly ComboBox customer,pickup,status,product;
    private readonly DatePicker ordered,delivery;
    private readonly TextBox code,quantity;
    private readonly ObservableCollection<OrderLine> lines;
    private readonly DataGrid grid=new();
    public OrderWindow(Database database,Order? order)
    {
        if(database.CurrentUser?.CanManage!=true)throw new InvalidOperationException("Недостаточно прав.");
        this.database=database;original=order;Title=order==null ? "Добавление заказа" : $"Редактирование заказа №{order.Id}";
        Width=850;Height=850;MinWidth=700;MinHeight=650;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new DockPanel{Margin=new Thickness(24)};Content=root;
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};
        buttons.Children.Add(Ui.Button("Сохранить",Save));buttons.Children.Add(Ui.Button("Отмена",()=>Close()));DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);
        var fields=new StackPanel();root.Children.Add(new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        if(order!=null)Ui.Field(fields,"Номер заказа",new TextBox{Text=order.Id.ToString(),IsReadOnly=true,Margin=new Thickness(0,0,0,12)});
        customer=Ui.Choice(database.Lookup("Users"),order?.CustomerId ?? 0);pickup=Ui.Choice(database.Lookup("PickupPoints"),order?.PickupPointId ?? 0);status=Ui.Choice(database.Lookup("OrderStatuses"),order?.StatusId ?? 0);
        ordered=new DatePicker{SelectedDate=order?.OrderedAt ?? DateTime.Today,Margin=new Thickness(0,0,0,12)};
        delivery=new DatePicker{SelectedDate=order?.DeliveryAt ?? DateTime.Today.AddDays(3),Margin=new Thickness(0,0,0,12)};
        code=Ui.Text(order?.PickupCode ?? "",20);
        Ui.Field(fields,"Клиент",customer);Ui.Field(fields,"Статус заказа",status);Ui.Field(fields,"Адрес пункта выдачи",pickup);
        Ui.Field(fields,"Дата заказа",ordered);Ui.Field(fields,"Дата выдачи",delivery);Ui.Field(fields,"Код получения",code);
        fields.Children.Add(new TextBlock{Text="Товары заказа",FontSize=18,FontWeight=FontWeights.Bold,Margin=new Thickness(0,8,0,12)});
        var addRow=new DockPanel{Margin=new Thickness(0,0,0,12)};
        var add=Ui.Button("Добавить",AddLine);DockPanel.SetDock(add,Dock.Right);addRow.Children.Add(add);
        quantity=Ui.Text("1");quantity.Width=60;quantity.Margin=new Thickness(8,0,8,0);System.Windows.Automation.AutomationProperties.SetName(quantity,"Количество товара");DockPanel.SetDock(quantity,Dock.Right);addRow.Children.Add(quantity);
        product=new ComboBox{ItemsSource=database.Products(),DisplayMemberPath="Name",SelectedValuePath="Id"};product.SelectedIndex=0;addRow.Children.Add(product);fields.Children.Add(addRow);
        lines=new ObservableCollection<OrderLine>(order==null ? [] : database.OrderLines(order.Id));grid.ItemsSource=lines;grid.Height=170;
        grid.Columns.Add(new DataGridTextColumn{Header="Артикул",Binding=new Binding("Article"),IsReadOnly=true,Width=100});
        grid.Columns.Add(new DataGridTextColumn{Header="Товар",Binding=new Binding("Name"),IsReadOnly=true,Width=new DataGridLength(1,DataGridLengthUnitType.Star)});
        grid.Columns.Add(new DataGridTextColumn{Header="Количество",Binding=new Binding("Quantity"){ValidatesOnExceptions=true},Width=110});
        fields.Children.Add(grid);
        var remove=Ui.Button("Убрать выбранный товар",()=>{if(grid.SelectedItem is OrderLine line)lines.Remove(line);});remove.Margin=new Thickness(0,12,0,0);fields.Children.Add(remove);
    }
    private void AddLine()
    {
        if(product.SelectedItem is not Product selected)return;
        if(!int.TryParse(quantity.Text,out int count)||count<=0){Ui.Info(this,"Количество должно быть целым положительным числом.");return;}
        if(lines.Any(x=>x.ProductId==selected.Id)){Ui.Info(this,"Товар уже добавлен. Измените его количество в таблице.");return;}
        lines.Add(new OrderLine{ProductId=selected.Id,Article=selected.Article,Name=selected.Name,Quantity=count});
    }
    private void Save()
    {
        try
        {
            if(!grid.CommitEdit(DataGridEditingUnit.Cell,true)||!grid.CommitEdit(DataGridEditingUnit.Row,true))throw new ArgumentException("Исправьте количество в таблице товаров.");
            if(ordered.SelectedDate==null || delivery.SelectedDate==null)throw new ArgumentException("Укажите даты заказа и выдачи.");
            database.SaveOrder(new Order{Id=original?.Id ?? 0,CustomerId=Ui.Id(customer),PickupPointId=Ui.Id(pickup),StatusId=Ui.Id(status),
                OrderedAt=ordered.SelectedDate.Value,DeliveryAt=delivery.SelectedDate.Value,PickupCode=code.Text},lines);
            DialogResult=true;
        }
        catch(Exception ex){Ui.Error(this,ex);}
    }
}
