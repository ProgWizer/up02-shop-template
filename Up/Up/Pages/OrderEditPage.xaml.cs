using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Up
{
    public partial class OrderEditPage : Page
    {
        // Номер 0 означает, что создаётся новый заказ.
        private int orderId;
        private Orders savingOrder;
        private List<OrderItems> lines = new List<OrderItems>();

        public OrderEditPage(int id)
        {
            InitializeComponent();
            orderId = id;

            if (CanEditOrder() == false)
            {
                return;
            }

            LoadLists();
            if (orderId != 0)
            {
                if (LoadOrder() == false)
                {
                    return;
                }
            }

            LinesGrid.ItemsSource = lines;
        }

        private bool CanEditOrder()
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                MessageBox.Show("Изменять заказы может только администратор.", "Информация");
                OrderForm.IsEnabled = false;
                SaveButton.IsEnabled = false;
                return false;
            }

            return true;
        }

        private void LoadLists()
        {
            Title = "Добавление заказа";

            CustomerInput.ItemsSource = Core.DB.Users.AsNoTracking().OrderBy(u => u.FullName).ToList();
            CustomerInput.SelectedIndex = 0;

            StatusInput.ItemsSource = Core.DB.OrderStatuses.AsNoTracking().OrderBy(s => s.Id).ToList();
            StatusInput.SelectedIndex = 0;

            PickupInput.ItemsSource = Core.DB.PickupPoints.AsNoTracking().OrderBy(p => p.Id).ToList();
            PickupInput.SelectedIndex = 0;

            ProductInput.ItemsSource = Core.DB.Products.AsNoTracking().OrderBy(p => p.Name).ToList();
            ProductInput.SelectedIndex = 0;

            OrderedInput.SelectedDate = DateTime.Today;
            DeliveryInput.SelectedDate = DateTime.Today.AddDays(3);

        }

        private bool LoadOrder()
        {
            Orders order = Core.DB.Orders.AsNoTracking().FirstOrDefault(o => o.Id == orderId);

            if (order == null)
            {
                MessageBox.Show("Заказ уже удален.", "Информация");
                OrderForm.IsEnabled = false;
                SaveButton.IsEnabled = false;
                return false;
            }

            Title = "Редактирование заказа №" + orderId;
            IdPanel.Visibility = Visibility.Visible;
            IdInput.Text = orderId.ToString();
            CustomerInput.SelectedValue = order.CustomerId;
            StatusInput.SelectedValue = order.StatusId;
            PickupInput.SelectedValue = order.PickupPointId;
            OrderedInput.SelectedDate = order.OrderedAt;
            DeliveryInput.SelectedDate = order.DeliveryAt;
            CodeInput.Text = order.PickupCode;

            // Загружаем товары для формы. Отмена не должна сохранять их изменения.
            lines = Core.DB.OrderItems.AsNoTracking().Include(i => i.Products).Where(i => i.OrderId == orderId).ToList();
            return true;
        }

        private void AddLineClick(object sender, RoutedEventArgs e)
        {
            var product = ProductInput.SelectedItem as Products;
            int quantity;
            if (product == null)
            {
                MessageBox.Show("Выберите товар.", "Информация");
                return;
            }
            if (int.TryParse(QuantityInput.Text, out quantity) == false)
            {
                MessageBox.Show("Введите целое число.", "Информация");
                return;
            }
            if (quantity <= 0)
            {
                MessageBox.Show("Количество должно быть больше нуля.", "Информация");
                return;
            }

            if (lines.Any(i => i.ProductId == product.Id))
            {
                MessageBox.Show("Товар уже добавлен. Выберите его в таблице и нажмите «Изменить количество».", "Информация");
                return;
            }

            OrderItems item = new OrderItems();
            item.ProductId = product.Id;
            item.Products = product;
            item.Quantity = quantity;
            lines.Add(item);
            LinesGrid.Items.Refresh();
        }

        private void LinesSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var line = LinesGrid.SelectedItem as OrderItems;
            if (line != null)
            {
                QuantityInput.Text = line.Quantity.ToString();
            }
        }

        private void ChangeQuantityClick(object sender, RoutedEventArgs e)
        {
            var line = LinesGrid.SelectedItem as OrderItems;
            if (line == null)
            {
                MessageBox.Show("Выберите товар в таблице.", "Информация");
                return;
            }

            int quantity;
            if (int.TryParse(QuantityInput.Text, out quantity) == false)
            {
                MessageBox.Show("Введите целое число.", "Информация");
                return;
            }

            if (quantity <= 0)
            {
                MessageBox.Show("Количество должно быть больше нуля.", "Информация");
                return;
            }

            line.Quantity = quantity;
            LinesGrid.Items.Refresh();
        }

        private void RemoveLineClick(object sender, RoutedEventArgs e)
        {
            var line = LinesGrid.SelectedItem as OrderItems;
            if (line != null)
            {
                lines.Remove(line);
                LinesGrid.Items.Refresh();
            }
        }

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            if (SaveButton.IsEnabled == false)
            {
                return;
            }

            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            try
            {
                if (CheckOrder() == false)
                {
                    return;
                }

                if (SaveOrder() == false)
                {
                    return;
                }

                NavigationService.Navigate(new OrdersPage());
            }
            catch (Exception ex)
            {
                Core.CancelChanges(savingOrder);
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private bool CheckOrder()
        {
            if (lines.Count == 0 || lines.Any(i => i.Quantity <= 0))
            {
                MessageBox.Show("Добавьте хотя бы один товар. Количество должно быть положительным.", "Проверка данных");
                return false;
            }

            if (lines.Select(i => i.ProductId).Distinct().Count() != lines.Count)
            {
                MessageBox.Show("Один товар указан несколько раз.", "Проверка данных");
                return false;
            }

            if (CustomerInput.SelectedValue == null || PickupInput.SelectedValue == null || StatusInput.SelectedValue == null)
            {
                MessageBox.Show("Выберите клиента, статус и пункт выдачи.", "Проверка данных");
                return false;
            }

            if (!OrderedInput.SelectedDate.HasValue || !DeliveryInput.SelectedDate.HasValue)
            {
                MessageBox.Show("Укажите дату заказа и дату выдачи.", "Проверка данных");
                return false;
            }

            if (DeliveryInput.SelectedDate.Value < OrderedInput.SelectedDate.Value)
            {
                MessageBox.Show("Дата выдачи не может быть раньше даты заказа.", "Проверка данных");
                return false;
            }

            if (string.IsNullOrWhiteSpace(CodeInput.Text))
            {
                MessageBox.Show("Укажите код получения.", "Проверка данных");
                return false;
            }
            return true;
        }

        private bool SaveOrder()
        {
            Orders order;
            if (orderId != 0)
            {
                order = Core.DB.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.Id == orderId);

                if (order == null)
                {
                    MessageBox.Show("Заказ уже удален.", "Информация");
                    return false;
                }
            }
            else
            {
                order = new Orders();
                Core.DB.Orders.Add(order);
            }

            savingOrder = order;
            order.CustomerId = (int)CustomerInput.SelectedValue;
            order.StatusId = (int)StatusInput.SelectedValue;
            order.PickupPointId = (int)PickupInput.SelectedValue;
            order.OrderedAt = OrderedInput.SelectedDate.Value;
            order.DeliveryAt = DeliveryInput.SelectedDate.Value;
            order.PickupCode = CodeInput.Text.Trim();

            // Убираем из заказа товары, которые удалили из таблицы на экране.
            foreach (var item in order.OrderItems.ToList())
            {
                var line = lines.FirstOrDefault(i => i.ProductId == item.ProductId);
                if (line == null)
                {
                    Core.DB.OrderItems.Remove(item);
                }
            }

            // Меняем количество уже добавленных товаров или добавляем новые.
            foreach (var line in lines)
            {
                var item = order.OrderItems.FirstOrDefault(i => i.ProductId == line.ProductId);
                if (item == null)
                {
                    item = new OrderItems();
                    item.ProductId = line.ProductId;
                    order.OrderItems.Add(item);
                }

                item.Quantity = line.Quantity;
            }

            // EF сохранит заказ и все его товары вместе за один SaveChanges().
            // Если возникнет ошибка, вся операция будет отменена.
            Core.DB.SaveChanges();

            return true;
        }

        private void CancelClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId == 1)
            {
                NavigationService.Navigate(new ProductsPage());
                return;
            }

            NavigationService.Navigate(new OrdersPage());
        }
    }
}
