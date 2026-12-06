using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace Shop.App;

/// <summary>Добавление и редактирование одного товара.</summary>
public sealed class ProductWindow : Window
{
    private readonly Database database;
    private readonly Product? original;
    private readonly TextBox article,name,description,price,quantity,discount;
    private readonly ComboBox category,manufacturer,supplier,unit;
    private readonly Image preview=new(){Height=155,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,0,12)};
    private string? selectedImage;
    public ProductWindow(Database database,Product? product)
    {
        if(database.CurrentUser?.CanManage!=true)throw new InvalidOperationException("Недостаточно прав.");
        this.database=database;original=product;
        Title=product==null ? "Добавление товара" : "Редактирование товара";
        Width=690;Height=830;MinWidth=580;MinHeight=600;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new DockPanel{Margin=new Thickness(24)};
        var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,16,0,0)};
        buttons.Children.Add(Ui.Button("Сохранить",Save));buttons.Children.Add(Ui.Button("Отмена",()=>Close()));
        DockPanel.SetDock(buttons,Dock.Bottom);root.Children.Add(buttons);
        var fields=new StackPanel();root.Children.Add(new ScrollViewer{Content=fields,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});Content=root;
        if(product!=null)Ui.Field(fields,"ID",new TextBox{Text=product.Id.ToString(),IsReadOnly=true,Margin=new Thickness(0,0,0,12)});
        preview.Source=Ui.Image(product?.DisplayImage ?? Path.Combine(database.Settings.ImageDirectory,"picture.png"));fields.Children.Add(preview);
        var imageButton=Ui.Button("Выбрать фото",SelectImage);imageButton.Margin=new Thickness(0,0,0,16);fields.Children.Add(imageButton);
        article=Ui.Text(product?.Article ?? "",40);name=Ui.Text(product?.Name ?? "",400);
        description=Ui.Text(product?.Description ?? "");description.AcceptsReturn=true;description.TextWrapping=TextWrapping.Wrap;description.Height=85;
        category=Ui.Choice(database.Lookup("Categories"),product?.CategoryId ?? 0);
        manufacturer=Ui.Choice(database.Lookup("Manufacturers"),product?.ManufacturerId ?? 0);
        supplier=Ui.Choice(database.Lookup("Suppliers"),product?.SupplierId ?? 0);unit=Ui.Choice(database.Lookup("Units"),product?.UnitId ?? 0);
        price=Ui.Text(product?.Price.ToString("0.00") ?? "0,00");quantity=Ui.Text(product?.Quantity.ToString() ?? "0");discount=Ui.Text(product?.Discount.ToString("0.##") ?? "0");
        Ui.Field(fields,"Артикул",article);Ui.Field(fields,"Наименование",name);Ui.Field(fields,"Категория",category);Ui.Field(fields,"Описание",description);
        Ui.Field(fields,"Производитель",manufacturer);Ui.Field(fields,"Поставщик",supplier);Ui.Field(fields,"Цена, ₽",price);Ui.Field(fields,"Единица измерения",unit);
        Ui.Field(fields,"Количество на складе",quantity);Ui.Field(fields,"Скидка, %",discount);
    }
    private void SelectImage()
    {
        var picker=new OpenFileDialog{Title="Выберите фотографию товара",Filter="Изображения|*.png;*.jpg;*.jpeg;*.bmp"};
        if(picker.ShowDialog(this)!=true)return;
        try{preview.Source=Ui.Image(picker.FileName);selectedImage=picker.FileName;}
        catch(Exception ex){Ui.Error(this,new ArgumentException("Не удалось открыть изображение. Выберите другой файл.",ex));}
    }
    private void Save()
    {
        string? createdImage=null;
        bool saved=false;
        try
        {
            if(!decimal.TryParse(price.Text,NumberStyles.Number,CultureInfo.CurrentCulture,out decimal parsedPrice) ||
               !decimal.TryParse(discount.Text,NumberStyles.Number,CultureInfo.CurrentCulture,out decimal parsedDiscount) ||
               !int.TryParse(quantity.Text,out int parsedQuantity))throw new ArgumentException("Введите корректные числовые значения цены, количества и скидки.");
            var product=new Product{Id=original?.Id ?? 0,Article=article.Text,Name=name.Text,Description=description.Text,
                CategoryId=Ui.Id(category),ManufacturerId=Ui.Id(manufacturer),SupplierId=Ui.Id(supplier),UnitId=Ui.Id(unit),
                Price=parsedPrice,Quantity=parsedQuantity,Discount=parsedDiscount,ImagePath=original?.ImagePath};
            if(selectedImage!=null)
            {
                var bitmap=Ui.Image(selectedImage);
                double scale=Math.Min(1,Math.Min(300.0/bitmap.PixelWidth,200.0/bitmap.PixelHeight));
                var resized=new TransformedBitmap(bitmap,new ScaleTransform(scale,scale));
                var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(resized));
                Directory.CreateDirectory(database.Settings.ImageDirectory);
                product.ImagePath="product_"+Guid.NewGuid().ToString("N")+".png";
                createdImage=Path.Combine(database.Settings.ImageDirectory,product.ImagePath);
                using(var stream=File.Create(createdImage))encoder.Save(stream);
            }
            database.SaveProduct(product);saved=true;
            if(selectedImage!=null)Ui.RemoveUnusedImage(database,original?.ImagePath);
            DialogResult=true;
        }
        catch(Exception ex)
        {
            if(!saved && createdImage!=null && File.Exists(createdImage))File.Delete(createdImage);
            Ui.Error(this,ex);
        }
    }
}
