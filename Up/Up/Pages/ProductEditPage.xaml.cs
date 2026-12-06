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
    public partial class ProductEditPage : Page
    {
        private readonly int? productId;
        private string selectedImage;
        private string originalImage;
        public ProductEditPage(int? id)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                throw new InvalidOperationException("Изменять товары может только администратор.");
            }

            InitializeComponent();
            productId = id;
            if (id.HasValue)
            {
                Title = "Редактирование товара";
            }
            else
            {
                Title = "Добавление товара";
            }

            CategoryInput.ItemsSource = Core.DB.Categories.AsNoTracking().OrderBy(x => x.Name).ToList();
            CategoryInput.SelectedIndex = 0;
            ManufacturerInput.ItemsSource = Core.DB.Manufacturers.AsNoTracking().OrderBy(x => x.Name).ToList();
            ManufacturerInput.SelectedIndex = 0;
            SupplierInput.ItemsSource = Core.DB.Suppliers.AsNoTracking().OrderBy(x => x.Name).ToList();
            SupplierInput.SelectedIndex = 0;
            UnitInput.ItemsSource = Core.DB.Units.AsNoTracking().OrderBy(x => x.Name).ToList();
            UnitInput.SelectedIndex = 0;
            string preview = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
            if (id.HasValue)
            {
                var product = Core.DB.Products.AsNoTracking().FirstOrDefault(x => x.Id == id.Value);
                if (product == null)
                {
                    throw new InvalidOperationException("Товар уже удален.");
                }

                IdPanel.Visibility = Visibility.Visible;
                IdInput.Text = product.Id.ToString();
                ArticleInput.Text = product.Article;
                NameInput.Text = product.Name;
                DescriptionInput.Text = product.Description;
                CategoryInput.SelectedValue = product.CategoryId;
                ManufacturerInput.SelectedValue = product.ManufacturerId;
                SupplierInput.SelectedValue = product.SupplierId;
                UnitInput.SelectedValue = product.UnitId;
                PriceInput.Text = product.Price.ToString("0.00");
                QuantityInput.Text = product.Quantity.ToString();
                DiscountInput.Text = product.Discount.ToString("0.##");
                originalImage = product.ImagePath;
                preview = product.DisplayImage;
            }

            PreviewImage.Source = LoadImage(preview);
        }

        private static BitmapImage LoadImage(string path)
        {
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(Path.GetFullPath(path));
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }

        private void ImageClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp",
                Title = "Фотография товара"
            };
            if (dialog.ShowDialog() != true)
            {
                return;
            }

            try
            {
                PreviewImage.Source = LoadImage(dialog.FileName);
                selectedImage = dialog.FileName;
            }
            catch (Exception)
            {
                MessageBox.Show("Не удалось открыть изображение. Выберите другой файл.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            string newImagePath = null;
            bool saved = false;
            Products product = null;
            try
            {
                decimal price;
                decimal discount;
                int quantity;
                if (string.IsNullOrWhiteSpace(ArticleInput.Text) || string.IsNullOrWhiteSpace(NameInput.Text))
                {
                    MessageBox.Show("Заполните артикул и наименование.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!decimal.TryParse(PriceInput.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out price) || price < 0 || price != decimal.Round(price, 2))
                {
                    MessageBox.Show("Цена должна быть неотрицательным числом с точностью до копеек.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!int.TryParse(QuantityInput.Text, out quantity) || quantity < 0)
                {
                    MessageBox.Show("Количество должно быть целым неотрицательным числом.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!decimal.TryParse(DiscountInput.Text, out discount) || discount < 0 || discount > 100 || discount != decimal.Round(discount, 2))
                {
                    MessageBox.Show("Скидка должна быть от 0 до 100 %, не более двух знаков после запятой.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (CategoryInput.SelectedValue == null || ManufacturerInput.SelectedValue == null || SupplierInput.SelectedValue == null || UnitInput.SelectedValue == null)
                {
                    MessageBox.Show("Выберите значения из всех справочников.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                string article = ArticleInput.Text.Trim();
                int currentId = productId ?? 0;
                if (Core.DB.Products.Any(p => p.Article == article && p.Id != currentId))
                {
                    MessageBox.Show("Такой артикул уже существует.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (productId.HasValue)
                {
                    product = Core.DB.Products.AsNoTracking().FirstOrDefault(p => p.Id == productId.Value);
                }
                else
                {
                    product = new Products();
                }

                if (product == null)
                {
                    throw new InvalidOperationException("Товар уже удален.");
                }

                product.Article = article;
                product.Name = NameInput.Text.Trim();
                product.Description = DescriptionInput.Text.Trim();
                product.CategoryId = (int)CategoryInput.SelectedValue;
                product.ManufacturerId = (int)ManufacturerInput.SelectedValue;
                product.SupplierId = (int)SupplierInput.SelectedValue;
                product.UnitId = (int)UnitInput.SelectedValue;
                product.Price = price;
                product.Quantity = quantity;
                product.Discount = discount;
                if (selectedImage != null)
                {
                    var bitmap = LoadImage(selectedImage);
                    double scale = Math.Min(1, Math.Min(300.0 / bitmap.PixelWidth, 200.0 / bitmap.PixelHeight));
                    var encoder = new PngBitmapEncoder();
                    encoder.Frames.Add(BitmapFrame.Create(new TransformedBitmap(bitmap, new ScaleTransform(scale, scale))));
                    Directory.CreateDirectory(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images"));
                    product.ImagePath = "product_" + Guid.NewGuid().ToString("N") + ".png";
                    newImagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", product.ImagePath);
                    using (var stream = File.Create(newImagePath))
                    {
                        encoder.Save(stream);
                    }
                }

                if (!productId.HasValue)
                {
                    Core.DB.Products.Add(product);
                }
                else
                {
                    Core.DB.Entry(product).State = EntityState.Modified;
                }

                Core.DB.SaveChanges();
                saved = true;
                Core.DB.Entry(product).State = EntityState.Detached;
                if (selectedImage != null)
                {
                    RemoveUnusedImage(originalImage);
                }

                NavigationService.Navigate(new ProductsPage());
            }
            catch (Exception ex)
            {
                if (!saved)
                {
                    if (product != null)
                    {
                        Core.DB.Entry(product).State = EntityState.Detached;
                    }

                    if (newImagePath != null && File.Exists(newImagePath))
                    {
                        File.Delete(newImagePath);
                    }
                }

                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        internal static void RemoveUnusedImage(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || fileName.Equals("picture.png", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            if (Core.DB.Products.Any(p => p.ImagePath == fileName))
            {
                return;
            }

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", Path.GetFileName(fileName));
            try
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        private void CancelClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
