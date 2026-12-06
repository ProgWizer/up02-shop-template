using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
namespace Shop.App;

/// <summary>Операции с SQL Server. Проверка роли выполняется перед изменением данных.</summary>
public sealed class Database
{
    public Settings Settings { get; }
    public User? CurrentUser { get; private set; }
    public Database(Settings settings) => Settings = settings;
    private SqlConnection Connect()
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = Settings.Server, InitialCatalog = Settings.Database,
            IntegratedSecurity = true, TrustServerCertificate = true, ConnectTimeout = 5
        };
        var connection = new SqlConnection(builder.ConnectionString);
        connection.Open();
        return connection;
    }
    private static void Param(SqlCommand cmd, string key, object? value) => cmd.Parameters.AddWithValue(key, value ?? DBNull.Value);
    private DataTable Read(string sql, params (string Name, object? Value)[] parameters)
    {
        using var connection = Connect();
        using var cmd = new SqlCommand(sql, connection);
        foreach (var p in parameters) Param(cmd, p.Name, p.Value);
        using var adapter = new SqlDataAdapter(cmd);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }
    public User? Login(string login, string password)
    {
        CurrentUser = null;
        var table = Read("SELECT * FROM Users WHERE Login=@login", ("@login", login.Trim()));
        if (table.Rows.Count != 1) return null;
        var row = table.Rows[0];
        byte[] expected = Convert.FromBase64String((string)row["PasswordHash"]);
        byte[] actual = Rfc2898DeriveBytes.Pbkdf2(password,
            Convert.FromBase64String((string)row["PasswordSalt"]), 100000, HashAlgorithmName.SHA256, 32);
        if (!CryptographicOperations.FixedTimeEquals(expected, actual)) return null;
        CurrentUser = new User((int)row["Id"], (int)row["RoleId"], (string)row["FullName"]);
        return CurrentUser;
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
        string sql = table switch
        {
            "Categories" => "SELECT Id,Name FROM Categories ORDER BY Name",
            "Manufacturers" => "SELECT Id,Name FROM Manufacturers ORDER BY Name",
            "Suppliers" => "SELECT Id,Name FROM Suppliers ORDER BY Name",
            "Units" => "SELECT Id,Name FROM Units ORDER BY Name",
            "OrderStatuses" => "SELECT Id,Name FROM OrderStatuses ORDER BY Id",
            "PickupPoints" => "SELECT Id,Address AS Name FROM PickupPoints ORDER BY Id",
            "Users" => "SELECT Id,FullName AS Name FROM Users WHERE RoleId=1 ORDER BY FullName",
            _ => throw new ArgumentException("Неизвестный справочник.")
        };
        if (table is "Users" or "OrderStatuses" or "PickupPoints") RequireOrders();
        return Read(sql).Rows.Cast<DataRow>().Select(r => new Lookup((int)r["Id"], (string)r["Name"])).ToList();
    }
    public List<Product> Products(string search="", int filter=0, int sort=0)
    {
        var table = Read("""
            SELECT p.*,c.Name AS Category,m.Name AS Manufacturer,s.Name AS Supplier,u.Name AS Unit
            FROM Products p JOIN Categories c ON p.CategoryId=c.Id
            JOIN Manufacturers m ON p.ManufacturerId=m.Id JOIN Suppliers s ON p.SupplierId=s.Id
            JOIN Units u ON p.UnitId=u.Id
            """);
        IEnumerable<Product> products = table.Rows.Cast<DataRow>().Select(r => new Product
        {
            Id=(int)r["Id"], Article=(string)r["Article"], Name=(string)r["Name"], Description=(string)r["Description"],
            CategoryId=(int)r["CategoryId"], ManufacturerId=(int)r["ManufacturerId"], SupplierId=(int)r["SupplierId"], UnitId=(int)r["UnitId"],
            Category=(string)r["Category"], Manufacturer=(string)r["Manufacturer"], Supplier=(string)r["Supplier"], Unit=(string)r["Unit"],
            Price=(decimal)r["Price"], Discount=(decimal)r["Discount"], Quantity=(int)r["Quantity"],
            ImagePath=r["ImagePath"] is DBNull ? null : (string)r["ImagePath"], Settings=Settings
        });
        if (CurrentUser?.CanSearch == true)
        {
            string[] words=search.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            products=products.Where(p => words.All(word => string.Join(" ",p.Article,p.Name,p.Description,p.Category,p.Manufacturer,p.Supplier,p.Unit,p.ImagePath)
                .Contains(word,StringComparison.OrdinalIgnoreCase)));
            if (Settings.FilterBy=="discount")
                products=products.Where(p => filter switch { 1=>p.Discount<12, 2=>p.Discount>=12 && p.Discount<19, 3=>p.Discount>=19, _=>true });
            else if (filter>0)
                products=products.Where(p => Settings.FilterBy=="supplier" ? p.SupplierId==filter : p.ManufacturerId==filter);
            products=sort switch
            {
                1=>products.OrderBy(p=>p.Quantity),2=>products.OrderByDescending(p=>p.Quantity),
                3=>products.OrderBy(p=>p.Price),4=>products.OrderByDescending(p=>p.Price),
                5=>products.OrderBy(p=>p.Discount),6=>products.OrderByDescending(p=>p.Discount),_=>products.OrderBy(p=>p.Id)
            };
        }
        return products.ToList();
    }
    public int SaveProduct(Product product)
    {
        RequireAdmin();
        if (string.IsNullOrWhiteSpace(product.Article) || string.IsNullOrWhiteSpace(product.Name))
            throw new ArgumentException("Заполните артикул и наименование товара.");
        if (product.Price<0 || product.Quantity<0 || product.Discount<0 || product.Discount>100)
            throw new ArgumentException("Цена и количество не могут быть отрицательными. Скидка должна быть от 0 до 100 %.");
        if (product.Price!=decimal.Round(product.Price,2)) throw new ArgumentException("Укажите цену с точностью до копеек.");
        using var connection=Connect();
        using var cmd=connection.CreateCommand();
        cmd.CommandText=product.Id==0 ? """
            INSERT Products(Article,Name,Description,CategoryId,ManufacturerId,SupplierId,UnitId,Price,Quantity,Discount,ImagePath)
            OUTPUT INSERTED.Id VALUES(@article,@name,@description,@category,@manufacturer,@supplier,@unit,@price,@quantity,@discount,@image)
            """ : """
            UPDATE Products SET Article=@article,Name=@name,Description=@description,CategoryId=@category,
            ManufacturerId=@manufacturer,SupplierId=@supplier,UnitId=@unit,Price=@price,Quantity=@quantity,
            Discount=@discount,ImagePath=@image OUTPUT INSERTED.Id WHERE Id=@id
            """;
        Param(cmd,"@id",product.Id);Param(cmd,"@article",product.Article.Trim());Param(cmd,"@name",product.Name.Trim());
        Param(cmd,"@description",product.Description.Trim());Param(cmd,"@category",product.CategoryId);
        Param(cmd,"@manufacturer",product.ManufacturerId);Param(cmd,"@supplier",product.SupplierId);Param(cmd,"@unit",product.UnitId);
        Param(cmd,"@price",product.Price);Param(cmd,"@quantity",product.Quantity);Param(cmd,"@discount",product.Discount);Param(cmd,"@image",product.ImagePath);
        return Convert.ToInt32(cmd.ExecuteScalar() ?? throw new InvalidOperationException("Товар уже удален. Обновите список."));
    }
    public bool ImageInUse(string imagePath)
    {
        RequireAdmin();
        return Read("SELECT Id FROM Products WHERE ImagePath=@path",("@path",imagePath)).Rows.Count>0;
    }
    public void DeleteProduct(int id)
    {
        RequireAdmin();
        using var connection=Connect();
        using var cmd=new SqlCommand("DELETE Products WHERE Id=@id",connection);Param(cmd,"@id",id);cmd.ExecuteNonQuery();
    }
    public List<Order> Orders()
    {
        RequireOrders();
        return Read("""
            SELECT o.*,u.FullName AS Customer,p.Address,s.Name AS Status,
             (SELECT STRING_AGG(CONVERT(nvarchar(max),p2.Article+N' × '+CONVERT(nvarchar(10),i.Quantity)),N'; ')
              FROM OrderItems i JOIN Products p2 ON p2.Id=i.ProductId WHERE i.OrderId=o.Id) AS Articles
            FROM Orders o JOIN Users u ON u.Id=o.CustomerId JOIN PickupPoints p ON p.Id=o.PickupPointId
            JOIN OrderStatuses s ON s.Id=o.StatusId ORDER BY o.Id
            """).Rows.Cast<DataRow>().Select(r=>new Order
        {
            Id=(int)r["Id"],CustomerId=(int)r["CustomerId"],PickupPointId=(int)r["PickupPointId"],StatusId=(int)r["StatusId"],
            OrderedAt=(DateTime)r["OrderedAt"],DeliveryAt=(DateTime)r["DeliveryAt"],PickupCode=(string)r["PickupCode"],
            Customer=(string)r["Customer"],Address=(string)r["Address"],Status=(string)r["Status"],Articles=r["Articles"] as string ?? ""
        }).ToList();
    }
    public List<OrderLine> OrderLines(int orderId)
    {
        RequireOrders();
        return Read("SELECT i.*,p.Article,p.Name FROM OrderItems i JOIN Products p ON p.Id=i.ProductId WHERE OrderId=@id",("@id",orderId))
            .Rows.Cast<DataRow>().Select(r=>new OrderLine{ProductId=(int)r["ProductId"],Article=(string)r["Article"],Name=(string)r["Name"],Quantity=(int)r["Quantity"]}).ToList();
    }
    public int SaveOrder(Order order, IEnumerable<OrderLine> orderLines)
    {
        RequireAdmin();
        var lines=orderLines.ToList();
        if(lines.Count==0 || lines.Any(x=>x.Quantity<=0)) throw new ArgumentException("Добавьте хотя бы один товар. Количество должно быть положительным.");
        if(lines.Select(x=>x.ProductId).Distinct().Count()!=lines.Count) throw new ArgumentException("Товар указан в заказе несколько раз.");
        if(order.DeliveryAt.Date<order.OrderedAt.Date) throw new ArgumentException("Дата выдачи не может быть раньше даты заказа.");
        if(string.IsNullOrWhiteSpace(order.PickupCode) || order.PickupCode.Length>20) throw new ArgumentException("Укажите код получения до 20 символов.");
        using var connection=Connect();
        // Заказ и его позиции сохраняются вместе: при любой ошибке все изменения откатываются.
        using var transaction=connection.BeginTransaction();
        using var cmd=connection.CreateCommand();cmd.Transaction=transaction;
        cmd.CommandText=order.Id==0 ? """
            INSERT Orders(CustomerId,PickupPointId,StatusId,OrderedAt,DeliveryAt,PickupCode)
            OUTPUT INSERTED.Id VALUES(@customer,@pickup,@status,@ordered,@delivery,@code)
            """ : """
            UPDATE Orders SET CustomerId=@customer,PickupPointId=@pickup,StatusId=@status,
            OrderedAt=@ordered,DeliveryAt=@delivery,PickupCode=@code OUTPUT INSERTED.Id WHERE Id=@id
            """;
        Param(cmd,"@id",order.Id);Param(cmd,"@customer",order.CustomerId);Param(cmd,"@pickup",order.PickupPointId);Param(cmd,"@status",order.StatusId);
        Param(cmd,"@ordered",order.OrderedAt.Date);Param(cmd,"@delivery",order.DeliveryAt.Date);Param(cmd,"@code",order.PickupCode.Trim());
        int id=Convert.ToInt32(cmd.ExecuteScalar() ?? throw new InvalidOperationException("Заказ уже удален. Обновите список."));
        cmd.Parameters.Clear();cmd.CommandText="DELETE OrderItems WHERE OrderId=@id";Param(cmd,"@id",id);cmd.ExecuteNonQuery();
        foreach(var line in lines)
        {
            cmd.Parameters.Clear();cmd.CommandText="INSERT OrderItems(OrderId,ProductId,Quantity) VALUES(@order,@product,@quantity)";
            Param(cmd,"@order",id);Param(cmd,"@product",line.ProductId);Param(cmd,"@quantity",line.Quantity);cmd.ExecuteNonQuery();
        }
        transaction.Commit();return id;
    }
    public void DeleteOrder(int id)
    {
        RequireAdmin();using var connection=Connect();using var cmd=new SqlCommand("DELETE Orders WHERE Id=@id",connection);
        Param(cmd,"@id",id);cmd.ExecuteNonQuery();
    }
}
