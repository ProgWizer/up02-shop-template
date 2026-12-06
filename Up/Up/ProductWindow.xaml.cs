using System;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace Up
{
    public partial class ProductWindow : Window
    {
        private readonly int? productId;
        private string selectedImage;
        private string originalImage;
        public ProductWindow(int? id)
        {
            if (!Core.IsAdmin) throw new InvalidOperationException("Изменять товары может только администратор.");
            InitializeComponent(); productId = id;
            Title = id.HasValue ? "Редактирование товара" : "Добавление товара";
            CategoryInput.ItemsSource = Core.DB.Categories.AsNoTracking().OrderBy(x => x.Name).ToList(); CategoryInput.SelectedIndex = 0;
            ManufacturerInput.ItemsSource = Core.DB.Manufacturers.AsNoTracking().OrderBy(x => x.Name).ToList(); ManufacturerInput.SelectedIndex = 0;
            SupplierInput.ItemsSource = Core.DB.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToList(); SupplierInput.SelectedIndex = 0;
            UnitInput.ItemsSource = Core.DB.Units.AsNoTracking().OrderBy(x => x.Name).ToList(); UnitInput.SelectedIndex = 0;
            string preview = Path.Combine(Core.ImagesFolder, "picture.png");
            if (id.HasValue)
            {
                var product = Core.DB.Products.AsNoTracking().FirstOrDefault(x => x.Id == id.Value);
                if (product == null) throw new InvalidOperationException("Товар уже удален.");
                IdPanel.Visibility = Visibility.Visible; IdInput.Text = product.Id.ToString();
                ArticleInput.Text = product.Article; NameInput.Text = product.Name; DescriptionInput.Text = product.Description;
                CategoryInput.SelectedValue = product.CategoryId; ManufacturerInput.SelectedValue = product.ManufacturerId;
                SupplierInput.SelectedValue = product.SupplierId; UnitInput.SelectedValue = product.UnitId;
                PriceInput.Text = product.Price.ToString("0.00"); QuantityInput.Text = product.Quantity.ToString(); DiscountInput.Text = product.Discount.ToString("0.##");
                originalImage = product.ImagePath; preview = product.DisplayImage;
            }
            PreviewImage.Source = LoadImage(preview);
        }
        private static BitmapImage LoadImage(string path)
        {
            var bitmap = new BitmapImage(); bitmap.BeginInit(); bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(Path.GetFullPath(path)); bitmap.EndInit(); bitmap.Freeze(); return bitmap;
        }
        private void ImageClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp", Title = "Фотография товара" };
            if (dialog.ShowDialog(this) != true) return;
            try { PreviewImage.Source = LoadImage(dialog.FileName); selectedImage = dialog.FileName; }
            catch (Exception ex) { Core.ShowError(this, new ArgumentException("Не удалось открыть изображение. Выберите другой файл.", ex)); }
        }
        private void SaveClick(object sender, RoutedEventArgs e)
        {
            if (!Core.IsAdmin) return;
            string newImagePath = null;
            bool saved = false;
            try
            {
                decimal price, discount; int quantity;
                if (string.IsNullOrWhiteSpace(ArticleInput.Text) || string.IsNullOrWhiteSpace(NameInput.Text)) throw new ArgumentException("Заполните артикул и наименование.");
                if (!decimal.TryParse(PriceInput.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out price) || price < 0 || price != decimal.Round(price, 2))
                    throw new ArgumentException("Цена должна быть неотрицательным числом с точностью до копеек.");
                if (!int.TryParse(QuantityInput.Text, out quantity) || quantity < 0) throw new ArgumentException("Количество должно быть целым неотрицательным числом.");
                if (!decimal.TryParse(DiscountInput.Text, out discount) || discount < 0 || discount > 100 || discount != decimal.Round(discount, 2))
                    throw new ArgumentException("Скидка должна быть от 0 до 100 %, не более двух знаков после запятой.");
                if (CategoryInput.SelectedValue == null || ManufacturerInput.SelectedValue == null || SupplierInput.SelectedValue == null || UnitInput.SelectedValue == null)
                    throw new ArgumentException("Выберите значения из всех справочников.");
                string article = ArticleInput.Text.Trim();
                int currentId = productId ?? 0;
                if (Core.DB.Products.Any(p => p.Article == article && p.Id != currentId)) throw new ArgumentException("Такой артикул уже существует.");
                var product = productId.HasValue ? Core.DB.Products.Find(productId.Value) : new Products();
                if (product == null) throw new InvalidOperationException("Товар уже удален.");
                product.Article = article; product.Name = NameInput.Text.Trim(); product.Description = DescriptionInput.Text.Trim();
                product.CategoryId = (int)CategoryInput.SelectedValue; product.ManufacturerId = (int)ManufacturerInput.SelectedValue;
                product.SupplierId = (int)SupplierInput.SelectedValue; product.UnitId = (int)UnitInput.SelectedValue;
                product.Price = price; product.Quantity = quantity; product.Discount = discount;
                if (selectedImage != null)
                {
                    var bitmap = LoadImage(selectedImage);
                    double scale = Math.Min(1, Math.Min(300.0 / bitmap.PixelWidth, 200.0 / bitmap.PixelHeight));
                    var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(new TransformedBitmap(bitmap, new ScaleTransform(scale, scale))));
                    Directory.CreateDirectory(Core.ImagesFolder); product.ImagePath = "product_" + Guid.NewGuid().ToString("N") + ".png";
                    newImagePath = Path.Combine(Core.ImagesFolder, product.ImagePath);
                    using (var stream = File.Create(newImagePath)) encoder.Save(stream);
                }
                if (!productId.HasValue) Core.DB.Products.Add(product);
                Core.DB.SaveChanges(); saved = true;
                if (selectedImage != null) RemoveUnusedImage(originalImage);
                DialogResult = true;
            }
            catch (Exception ex)
            {
                if (!saved)
                {
                    Core.ResetDB();
                    if (newImagePath != null && File.Exists(newImagePath)) File.Delete(newImagePath);
                }
                Core.ShowError(this, ex);
            }
        }
        internal static void RemoveUnusedImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Equals("picture.png", StringComparison.OrdinalIgnoreCase)) return;
            if (Core.DB.Products.Any(p => p.ImagePath == fileName)) return;
            string path = Path.Combine(Core.ImagesFolder, Path.GetFileName(fileName));
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        private void CancelClick(object sender, RoutedEventArgs e) { Close(); }
    }
}
