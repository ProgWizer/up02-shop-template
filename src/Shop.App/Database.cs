using System;
using System.Collections.Generic;
using System.Linq;
using System.Data.Entity;
using System.Data.SqlClient;
using System.Security.Cryptography;
using Shop.App.Data;

namespace Shop.App;

/// <summary>Работа с импортированной моделью EDMX через Entity Framework 6.</summary>
public sealed class Database
{
    public Settings Settings { get; }
    public User? CurrentUser { get; private set; }
    public Database(Settings settings) => Settings = settings;

    private ShopEntities Context()
    {
        var context = new ShopEntities();
        var connection = new SqlConnectionStringBuilder(context.Database.Connection.ConnectionString)
        {
            DataSource = Settings.Server,
            InitialCatalog = Settings.Database,
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        };
        context.Database.Connection.ConnectionString = connection.ConnectionString;
        return context;
    }

    public User? Login(string login, string password)
    {
        CurrentUser = null;
        using (var context = Context())
        {
            string normalizedLogin = login.Trim();
            var entity = context.Users.AsNoTracking().SingleOrDefault(u => u.Login == normalizedLogin);
            if (entity == null) return null;
            byte[] expected = Convert.FromBase64String(entity.PasswordHash);
            byte[] actual;
            using (var hash = new Rfc2898DeriveBytes(password, Convert.FromBase64String(entity.PasswordSalt), 100000, HashAlgorithmName.SHA256))
                actual = hash.GetBytes(32);
            // Сравнение без досрочного выхода при первом несовпадении.
            int difference = expected.Length ^ actual.Length;
            for (int i = 0; i < Math.Min(expected.Length, actual.Length); i++) difference |= expected[i] ^ actual[i];
            if (difference != 0) return null;
            CurrentUser = new User(entity.Id, entity.RoleId, entity.FullName);
            return CurrentUser;
        }
    }

    public void Logout() => CurrentUser = null;
    private void RequireAdmin()
    {
        if (CurrentUser?.CanManage != true) throw new InvalidOperationException("Изменять данные может только администратор.");
    }
    private void RequireOrders()
    {
        if (CurrentUser?.CanSearch != true) throw new InvalidOperationException("Заказы доступны менеджеру и администратору.");
    }

    public List<Lookup> Lookup(string table)
    {
        if (table is "Users" or "OrderStatuses" or "PickupPoints") RequireOrders();
        using (var context = Context())
        {
            switch (table)
            {
                case "Categories": return context.Categories.OrderBy(x => x.Name).AsEnumerable().Select(x => new Lookup(x.Id, x.Name)).ToList();
                case "Manufacturers": return context.Manufacturers.OrderBy(x => x.Name).AsEnumerable().Select(x => new Lookup(x.Id, x.Name)).ToList();
                case "Suppliers": return context.Suppliers.OrderBy(x => x.Name).AsEnumerable().Select(x => new Lookup(x.Id, x.Name)).ToList();
                case "Units": return context.Units.OrderBy(x => x.Name).AsEnumerable().Select(x => new Lookup(x.Id, x.Name)).ToList();
                case "OrderStatuses": return context.OrderStatuses.OrderBy(x => x.Id).AsEnumerable().Select(x => new Lookup(x.Id, x.Name)).ToList();
                case "PickupPoints": return context.PickupPoints.OrderBy(x => x.Id).AsEnumerable().Select(x => new Lookup(x.Id, x.Address)).ToList();
                case "Users": return context.Users.Where(x => x.RoleId == 1).OrderBy(x => x.FullName).AsEnumerable().Select(x => new Lookup(x.Id, x.FullName)).ToList();
                default: throw new ArgumentException("Неизвестный справочник.");
            }
        }
    }

    public List<Product> Products(string search = "", int filter = 0, int sort = 0)
    {
        using (var context = Context())
        {
            IEnumerable<Product> products = context.Products.AsNoTracking()
                .Include(p => p.Category).Include(p => p.Manufacturer).Include(p => p.Supplier).Include(p => p.Unit)
                .OrderBy(p => p.Id).ToList().Select(p => new Product
                {
                    Id = p.Id, Article = p.Article, Name = p.Name, Description = p.Description,
                    CategoryId = p.CategoryId, ManufacturerId = p.ManufacturerId, SupplierId = p.SupplierId, UnitId = p.UnitId,
                    Category = p.Category.Name, Manufacturer = p.Manufacturer.Name, Supplier = p.Supplier.Name, Unit = p.Unit.Name,
                    Price = p.Price, Discount = p.Discount, Quantity = p.Quantity, ImagePath = p.ImagePath, Settings = Settings
                });
            if (CurrentUser?.CanSearch == true)
            {
                string[] words = search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim()).ToArray();
                products = products.Where(p => words.All(word => string.Join(" ", p.Article, p.Name, p.Description, p.Category, p.Manufacturer, p.Supplier, p.Unit, p.ImagePath)
                    .IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0));
                if (Settings.FilterBy == "discount")
                    products = products.Where(p => filter switch { 1 => p.Discount < 12, 2 => p.Discount >= 12 && p.Discount < 19, 3 => p.Discount >= 19, _ => true });
                else if (filter > 0)
                    products = products.Where(p => Settings.FilterBy == "supplier" ? p.SupplierId == filter : p.ManufacturerId == filter);
                products = sort switch
                {
                    1 => products.OrderBy(p => p.Quantity), 2 => products.OrderByDescending(p => p.Quantity),
                    3 => products.OrderBy(p => p.Price), 4 => products.OrderByDescending(p => p.Price),
                    5 => products.OrderBy(p => p.Discount), 6 => products.OrderByDescending(p => p.Discount), _ => products.OrderBy(p => p.Id)
                };
            }
            return products.ToList();
        }
    }

    public int SaveProduct(Product product)
    {
        RequireAdmin();
        if (string.IsNullOrWhiteSpace(product.Article) || string.IsNullOrWhiteSpace(product.Name))
            throw new ArgumentException("Заполните артикул и наименование товара.");
        if (product.Price < 0 || product.Quantity < 0 || product.Discount < 0 || product.Discount > 100)
            throw new ArgumentException("Цена и количество не могут быть отрицательными. Скидка должна быть от 0 до 100 %.");
        if (product.Price != decimal.Round(product.Price, 2)) throw new ArgumentException("Укажите цену с точностью до копеек.");
        using (var context = Context())
        {
            var entity = product.Id == 0 ? new Data.Product() : context.Products.Find(product.Id)
                ?? throw new InvalidOperationException("Товар уже удален. Обновите список.");
            entity.Article = product.Article.Trim(); entity.Name = product.Name.Trim(); entity.Description = product.Description.Trim();
            entity.CategoryId = product.CategoryId; entity.ManufacturerId = product.ManufacturerId; entity.SupplierId = product.SupplierId; entity.UnitId = product.UnitId;
            entity.Price = product.Price; entity.Quantity = product.Quantity; entity.Discount = product.Discount; entity.ImagePath = product.ImagePath;
            if (product.Id == 0) context.Products.Add(entity);
            context.SaveChanges();
            return entity.Id;
        }
    }
    public bool ImageInUse(string imagePath)
    {
        RequireAdmin();
        using (var context = Context()) return context.Products.Any(p => p.ImagePath == imagePath);
    }
    public void DeleteProduct(int id)
    {
        RequireAdmin();
        using (var context = Context())
        {
            var product = context.Products.Find(id) ?? throw new InvalidOperationException("Товар уже удален.");
            if (context.OrderItems.Any(item => item.ProductId == id)) throw new InvalidOperationException("Товар входит в заказ. Удалить его нельзя.");
            context.Products.Remove(product);
            context.SaveChanges();
        }
    }

    public List<Order> Orders()
    {
        RequireOrders();
        using (var context = Context())
        {
            return context.Orders.AsNoTracking().Include(o => o.User).Include(o => o.PickupPoint).Include(o => o.OrderStatus)
                .Include(o => o.OrderItems.Select(i => i.Product)).OrderBy(o => o.Id).ToList().Select(o => new Order
                {
                    Id = o.Id, CustomerId = o.CustomerId, PickupPointId = o.PickupPointId, StatusId = o.StatusId,
                    OrderedAt = o.OrderedAt, DeliveryAt = o.DeliveryAt, PickupCode = o.PickupCode,
                    Customer = o.User.FullName, Address = o.PickupPoint.Address, Status = o.OrderStatus.Name,
                    Articles = string.Join("; ", o.OrderItems.OrderBy(i => i.ProductId).Select(i => i.Product.Article + " × " + i.Quantity))
                }).ToList();
        }
    }
    public List<OrderLine> OrderLines(int orderId)
    {
        RequireOrders();
        using (var context = Context()) return context.OrderItems.AsNoTracking().Include(i => i.Product)
            .Where(i => i.OrderId == orderId).OrderBy(i => i.ProductId).ToList().Select(i => new OrderLine
            { ProductId = i.ProductId, Article = i.Product.Article, Name = i.Product.Name, Quantity = i.Quantity }).ToList();
    }

    public int SaveOrder(Order order, IEnumerable<OrderLine> orderLines)
    {
        RequireAdmin();
        var lines = orderLines.ToList();
        if (lines.Count == 0 || lines.Any(x => x.Quantity <= 0)) throw new ArgumentException("Добавьте хотя бы один товар. Количество должно быть положительным.");
        if (lines.Select(x => x.ProductId).Distinct().Count() != lines.Count) throw new ArgumentException("Товар указан в заказе несколько раз.");
        if (order.DeliveryAt.Date < order.OrderedAt.Date) throw new ArgumentException("Дата выдачи не может быть раньше даты заказа.");
        if (string.IsNullOrWhiteSpace(order.PickupCode) || order.PickupCode.Length > 20) throw new ArgumentException("Укажите код получения до 20 символов.");
        using (var context = Context())
        using (var transaction = context.Database.BeginTransaction())
        {
            var entity = order.Id == 0 ? new Data.Order() : context.Orders.Find(order.Id)
                ?? throw new InvalidOperationException("Заказ уже удален. Обновите список.");
            entity.CustomerId = order.CustomerId; entity.PickupPointId = order.PickupPointId; entity.StatusId = order.StatusId;
            entity.OrderedAt = order.OrderedAt.Date; entity.DeliveryAt = order.DeliveryAt.Date; entity.PickupCode = order.PickupCode.Trim();
            if (order.Id == 0) context.Orders.Add(entity);
            context.SaveChanges();
            var existing = context.OrderItems.Where(i => i.OrderId == entity.Id).ToDictionary(i => i.ProductId);
            foreach (var old in existing.Values.Where(i => !lines.Any(line => line.ProductId == i.ProductId)).ToList())
                context.OrderItems.Remove(old);
            foreach (var line in lines)
            {
                if (existing.TryGetValue(line.ProductId, out var item)) item.Quantity = line.Quantity;
                else context.OrderItems.Add(new Data.OrderItem { OrderId = entity.Id, ProductId = line.ProductId, Quantity = line.Quantity });
            }
            context.SaveChanges();
            transaction.Commit();
            return entity.Id;
        }
    }
    public void DeleteOrder(int id)
    {
        RequireAdmin();
        using (var context = Context())
        {
            var order = context.Orders.Find(id) ?? throw new InvalidOperationException("Заказ уже удален.");
            context.Orders.Remove(order);
            context.SaveChanges();
        }
    }
}
