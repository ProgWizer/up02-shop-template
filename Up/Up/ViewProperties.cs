using System;
using System.IO;
using System.Linq;

namespace Up
{
    // Дополняем класс Products из Model1.tt свойствами для карточки товара.
    // Эти значения вычисляются в программе и не являются столбцами БД.
    public partial class Products
    {
        // Итоговая цена после применения скидки.
        public decimal FinalPrice
        {
            get
            {
                return decimal.Round(Price * (1 - Discount / 100), 2);
            }
        }

        public string PriceText
        {
            get
            {
                return FinalPrice.ToString("N2") + " ₽ / " + Units.Name;
            }
        }

        public string OriginalPriceText
        {
            get
            {
                if (Discount > 0)
                {
                    return Price.ToString("N2") + " ₽";
                }
                return "";
            }
        }

        public string DiscountText
        {
            get
            {
                return "Скидка " + Discount.ToString("0.##") + "%";
            }
        }

        public string StockText
        {
            get
            {
                return "На складе: " + Quantity + " " + Units.Name;
            }
        }

        // Нет товара — голубой фон. Скидка больше 12 % — оранжевый.
        public string CardBackground
        {
            get
            {
                if (Quantity == 0)
                {
                    return "#ADD8E6";
                }
                if (Discount > 12)
                {
                    return "#F4A460";
                }
                return "#FFFFFF";
            }
        }

        public string CardForeground
        {
            get
            {
                return "#171321";
            }
        }

        public string DetailText
        {
            get
            {
                return "Категория: " + Categories.Name + "\nПроизводитель: " + Manufacturers.Name + " · Поставщик: " + Suppliers.Name + "\n" + Description;
            }
        }

        // Если фотография не указана или отсутствует, показываем заглушку.
        public string DisplayImage
        {
            get
            {
                string fileName = ImagePath;
                if (string.IsNullOrWhiteSpace(fileName))
                {
                    fileName = "picture.png";
                }
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Path.GetFileName(fileName));
                if (File.Exists(path))
                {
                    return path;
                }
                return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
            }
        }
    }

    // Дополняем класс Orders для показа заказа на странице.
    public partial class Orders
    {
        public string Articles
        {
            get
            {
                string text = "";
                foreach (var item in OrderItems.OrderBy(i => i.ProductId))
                {
                    if (text != "")
                    {
                        text += "; ";
                    }
                    text += item.Products.Article + " × " + item.Quantity;
                }
                return text;
            }
        }

        public string Status
        {
            get
            {
                return OrderStatuses.Name;
            }
        }

        public string Address
        {
            get
            {
                return PickupPoints.Address;
            }
        }
    }
}
