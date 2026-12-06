using System.IO;
using System.Text.Json;
namespace Shop.App;

/// <summary>Оформление и параметры выбранного магазина.</summary>
public sealed class Settings
{
    public string Shop { get; set; } = "bicycles";
    public string CompanyName { get; set; } = "ВелосипедДрайв";
    public string Database { get; set; } = "UP02_Bicycles";
    public string Server { get; set; } = "localhost";
    public string FontFamily { get; set; } = "Arial";
    public string Background { get; set; } = "#FFFFFF";
    public string SecondaryBackground { get; set; } = "#6A5ACD";
    public string Accent { get; set; } = "#4B0082";
    public string DiscountBackground { get; set; } = "#483D8B";
    public decimal DiscountThreshold { get; set; } = 15;
    public string FilterBy { get; set; } = "discount";
    public string ImagesFolder { get; set; } = "images/bicycles";
    public string ImageDirectory => Path.Combine(AppContext.BaseDirectory, ImagesFolder);
    public static Settings Load(string shop)
    {
        if (shop is not ("bicycles" or "toys" or "materials"))
            throw new ArgumentException("Неизвестный магазин.");
        string path = Path.Combine(AppContext.BaseDirectory, "profiles", shop + ".json");
        return JsonSerializer.Deserialize<Settings>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("Не удалось прочитать настройки магазина.");
    }
}
