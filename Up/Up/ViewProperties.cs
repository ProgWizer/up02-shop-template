using System;
using System.IO;
using System.Linq;

namespace Up
{
    public partial class Products
    {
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
                return string.Format("{0:N2} ₽ / {1}", FinalPrice, Units.Name);
            }
        }

        public string OriginalPriceText
        {
            get
            {
                if (Discount > 0)
                {
                    return string.Format("{0:N2} ₽", Price);
                }
                else
                {
                    return "";
                }
            }
        }

        public string DiscountText
        {
            get
            {
                return string.Format("Скидка {0:0.##}%", Discount);
            }
        }

        public string StockText
        {
            get
            {
                return string.Format("На складе: {0} {1}", Quantity, Units.Name);
            }
        }

        public string CardBackground
        {
            get
            {
                if (Quantity == 0)
                {
                    return "#ADD8E6";
                }
                else
                {
                    if (Discount > 17)
                    {
                        return "#FFDEAD";
                    }
                    else
                    {
                        return "#FFFFFF";
                    }
                }
            }
        }

        public string CardForeground
        {
            get
            {
                if (Quantity > 0 && Discount > 17)
                {
                    return "#171321";
                }
                else
                {
                    return "#171321";
                }
            }
        }

        public string DetailText
        {
            get
            {
                return string.Format("Категория: {0}\nПроизводитель: {1} · Поставщик: {2}\n{3}", Categories.Name, Manufacturers.Name, Suppliers.Name, Description);
            }
        }

        public string DisplayImage
        {
            get
            {
                string path = Path.Combine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images"), Path.GetFileName(ImagePath ?? ""));
                if (File.Exists(path))
                {
                    return path;
                }
                else
                {
                    return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
                }
            }
        }
    }

    public partial class Orders
    {
        public string Articles
        {
            get
            {
                return string.Join("; ", OrderItems.OrderBy(i => i.ProductId).Select(i => i.Products.Article + " × " + i.Quantity));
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
