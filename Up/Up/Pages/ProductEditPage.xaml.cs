using System;
using System.Data.Entity;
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
        // 0 — новый товар, другое число — номер существующего товара.
        private int productId;
        private bool canSave;
        private string selectedImage;
        private string originalImage;
        private string newImagePath;
        private Products savingProduct;
        private decimal price;
        private decimal discount;
        private int quantity;

        public ProductEditPage(int id)
        {
            InitializeComponent();
            productId = id;

            if (CanEditProduct() == false)
            {
                Loaded += ReturnToProducts;
                return;
            }

            LoadLists();
            if (productId != 0)
            {
                if (LoadProduct() == false)
                {
                    Loaded += ReturnToProducts;
                    return;
                }
            }
            else
            {
                Title = "Добавление товара";
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "picture.png");
                PreviewImage.Source = LoadImage(path);
            }

            canSave = true;
        }

        private bool CanEditProduct()
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                MessageBox.Show("Изменять товары может только администратор.", "Информация");
                return false;
            }
            return true;
        }

        private void LoadLists()
        {
            CategoryInput.ItemsSource = Core.DB.Categories.AsNoTracking().OrderBy(c => c.Name).ToList();
            CategoryInput.SelectedIndex = 0;
            ManufacturerInput.ItemsSource = Core.DB.Manufacturers.AsNoTracking().OrderBy(m => m.Name).ToList();
            ManufacturerInput.SelectedIndex = 0;
            SupplierInput.ItemsSource = Core.DB.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToList();
            SupplierInput.SelectedIndex = 0;
            UnitInput.ItemsSource = Core.DB.Units.AsNoTracking().OrderBy(u => u.Name).ToList();
            UnitInput.SelectedIndex = 0;
        }

        private bool LoadProduct()
        {
            Products product = Core.DB.Products.AsNoTracking().FirstOrDefault(p => p.Id == productId);
            if (product == null)
            {
                MessageBox.Show("Товар уже удален.", "Информация");
                return false;
            }

            Title = "Редактирование товара";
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
            PreviewImage.Source = LoadImage(product.DisplayImage);
            return true;
        }

        // Если открыть форму нельзя, после загрузки страницы возвращаемся в каталог.
        private void ReturnToProducts(object sender, RoutedEventArgs e)
        {
            Loaded -= ReturnToProducts;
            NavigationService.Navigate(new ProductsPage());
        }

        // Загружаем изображение в память, чтобы файл не оставался заблокированным.
        private static BitmapImage LoadImage(string path)
        {
            BitmapImage bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(Path.GetFullPath(path));
            bitmap.EndInit();
            return bitmap;
        }

        private void ImageClick(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp";
            dialog.Title = "Фотография товара";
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
                MessageBox.Show("Не удалось открыть изображение. Выберите другой файл.", "Ошибка");
            }
        }

        private bool CheckProduct()
        {
            if (string.IsNullOrWhiteSpace(ArticleInput.Text) || string.IsNullOrWhiteSpace(NameInput.Text))
            {
                MessageBox.Show("Заполните артикул и наименование.", "Проверка данных");
                return false;
            }

            if (decimal.TryParse(PriceInput.Text, out price) == false)
            {
                MessageBox.Show("Введите цену числом.", "Проверка данных");
                return false;
            }
            if (price < 0 || price != decimal.Round(price, 2))
            {
                MessageBox.Show("Цена должна быть не меньше 0, не более двух знаков после запятой.", "Проверка данных");
                return false;
            }

            if (int.TryParse(QuantityInput.Text, out quantity) == false)
            {
                MessageBox.Show("Количество должно быть целым числом.", "Проверка данных");
                return false;
            }
            if (quantity < 0)
            {
                MessageBox.Show("Количество не может быть отрицательным.", "Проверка данных");
                return false;
            }

            if (decimal.TryParse(DiscountInput.Text, out discount) == false)
            {
                MessageBox.Show("Введите скидку числом.", "Проверка данных");
                return false;
            }
            if (discount < 0 || discount > 100 || discount != decimal.Round(discount, 2))
            {
                MessageBox.Show("Скидка должна быть от 0 до 100, не более двух знаков после запятой.", "Проверка данных");
                return false;
            }

            if (CategoryInput.SelectedValue == null || ManufacturerInput.SelectedValue == null || SupplierInput.SelectedValue == null || UnitInput.SelectedValue == null)
            {
                MessageBox.Show("Выберите значения из всех справочников.", "Проверка данных");
                return false;
            }

            string article = ArticleInput.Text.Trim();
            if (Core.DB.Products.Any(p => p.Article == article && p.Id != productId))
            {
                MessageBox.Show("Такой артикул уже существует.", "Проверка данных");
                return false;
            }
            return true;
        }

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            if (canSave == false || Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            bool saved = false;
            try
            {
                if (CheckProduct() == false)
                {
                    return;
                }
                if (SaveProduct() == false)
                {
                    return;
                }
                saved = true;

                if (selectedImage != null)
                {
                    RemoveUnusedImage(originalImage);
                }
                NavigationService.Navigate(new ProductsPage());
            }
            catch (Exception ex)
            {
                if (saved == false)
                {
                    Core.CancelProductChanges(savingProduct, productId == 0);
                    RemoveNewImage();
                }
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private bool SaveProduct()
        {
            savingProduct = null;
            newImagePath = null;
            Products product;
            if (productId == 0)
            {
                product = new Products();
                Core.DB.Products.Add(product);
            }
            else
            {
                product = Core.DB.Products.FirstOrDefault(p => p.Id == productId);
                if (product == null)
                {
                    MessageBox.Show("Товар уже удален.", "Информация");
                    return false;
                }
            }

            savingProduct = product;
            product.Article = ArticleInput.Text.Trim();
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
                product.ImagePath = SaveImage();
            }

            Core.DB.SaveChanges();
            return true;
        }

        // Уменьшаем выбранное фото до размера не больше 300 на 200.
        private string SaveImage()
        {
            BitmapImage bitmap = LoadImage(selectedImage);
            double scale = 1;
            if (bitmap.PixelWidth > 300)
            {
                scale = 300.0 / bitmap.PixelWidth;
            }
            if (bitmap.PixelHeight * scale > 200)
            {
                scale = 200.0 / bitmap.PixelHeight;
            }

            // Получаем уменьшенную копию выбранной фотографии.
            TransformedBitmap resized = new TransformedBitmap(bitmap, new ScaleTransform(scale, scale));
            // Подготавливаем эту копию к сохранению в формате PNG.
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(resized));

            // Папка Images находится рядом с файлом программы.
            string imageDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
            Directory.CreateDirectory(imageDirectory);
            // Уникальное имя защищает фотографии разных товаров от перезаписи.
            string fileName = "product_" + Guid.NewGuid().ToString("N") + ".png";
            newImagePath = Path.Combine(imageDirectory, fileName);
            // Создаём файл и записываем фотографию. using затем закрывает файл.
            using (var stream = File.Create(newImagePath))
            {
                encoder.Save(stream);
            }
            return fileName;
        }

        // Если сохранение в БД не удалось, новая фотография больше не нужна.
        private void RemoveNewImage()
        {
            if (newImagePath == null)
            {
                return;
            }
            RemoveUnusedImage(Path.GetFileName(newImagePath));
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
                // Файл занят другой программой. Товар уже сохранён.
            }
            catch (UnauthorizedAccessException)
            {
                // Нет доступа к файлу. Данные товара в БД не меняем.
            }
        }

        private void CancelClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
