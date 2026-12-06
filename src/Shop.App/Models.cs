using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
namespace Shop.App;

public sealed class User
{
    public int Id { get; }
    public int RoleId { get; }
    public string FullName { get; }
    public User(int id,int roleId,string fullName) { Id=id;RoleId=roleId;FullName=fullName; }
    public bool CanManage => RoleId == 3;
    public bool CanSearch => RoleId is 2 or 3;
    public string RoleName => RoleId switch { 3 => "Администратор", 2 => "Менеджер", _ => "Клиент" };
}
public sealed class Lookup
{
    public int Id { get; }
    public string Name { get; }
    public Lookup(int id,string name) { Id=id;Name=name; }
}

/// <summary>Товар и вычисляемые значения для карточки каталога.</summary>
public sealed class Product
{
    public int Id { get; set; }
    public string Article { get; set; } = "";
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int CategoryId { get; set; }
    public int ManufacturerId { get; set; }
    public int SupplierId { get; set; }
    public int UnitId { get; set; }
    public string Category { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public string Supplier { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Price { get; set; }
    public decimal Discount { get; set; }
    public int Quantity { get; set; }
    public string? ImagePath { get; set; }
    public Settings Settings { get; set; } = new();
    public decimal FinalPrice => decimal.Round(Price * (1 - Discount / 100), 2);
    public string PriceText => $"{FinalPrice:N2} ₽ / {Unit}";
    public string OriginalPriceText => Discount > 0 ? $"{Price:N2} ₽" : "";
    public string DiscountText => $"Скидка {Discount:0.##}%";
    public string StockText => $"На складе: {Quantity} {Unit}";
    // Отсутствие товара имеет приоритет над цветом скидки.
    public string CardBackground => Quantity == 0 ? "#D3D3D3" : Discount > Settings.DiscountThreshold ? Settings.DiscountBackground : "#FFFFFF";
    public string CardForeground => Quantity > 0 && Discount > Settings.DiscountThreshold ? "#FFFFFF" : "#171321";
    public string DetailText => $"Категория: {Category}\nПроизводитель: {Manufacturer} · Поставщик: {Supplier}\n{Description}";
    public string DisplayImage
    {
        get
        {
            string candidate = Path.Combine(Settings.ImageDirectory, Path.GetFileName(ImagePath ?? ""));
            return File.Exists(candidate) ? candidate : Path.Combine(Settings.ImageDirectory, "picture.png");
        }
    }
}
public sealed class Order
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int PickupPointId { get; set; }
    public int StatusId { get; set; }
    public DateTime OrderedAt { get; set; } = DateTime.Today;
    public DateTime DeliveryAt { get; set; } = DateTime.Today.AddDays(3);
    public string PickupCode { get; set; } = "";
    public string Customer { get; set; } = "";
    public string Address { get; set; } = "";
    public string Status { get; set; } = "";
    public string Articles { get; set; } = "";
}
public sealed class OrderLine
{
    public int ProductId { get; set; }
    public string Article { get; set; } = "";
    public string Name { get; set; } = "";
    public int Quantity { get; set; } = 1;
}
