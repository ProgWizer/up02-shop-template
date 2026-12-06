using System;
using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Up
{
    public partial class OrderEditPage : Page
    {
        private readonly int? orderId;
        private readonly ObservableCollection<OrderItems> lines = new ObservableCollection<OrderItems>();
        public OrderEditPage(int? id)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                throw new InvalidOperationException("Изменять заказы может только администратор.");
            }

            InitializeComponent();
            orderId = id;
            if (id.HasValue)
            {
                Title = "Редактирование заказа №" + id.Value;
            }
            else
            {
                Title = "Добавление заказа";
            }

            CustomerInput.ItemsSource = Core.DB.Users.AsNoTracking().Where(u => u.RoleId == 1).OrderBy(u => u.FullName).ToList();
            CustomerInput.SelectedIndex = 0;
            StatusInput.ItemsSource = Core.DB.OrderStatuses.AsNoTracking().OrderBy(x => x.Id).ToList();
            StatusInput.SelectedIndex = 0;
            PickupInput.ItemsSource = Core.DB.PickupPoints.AsNoTracking().OrderBy(x => x.Id).ToList();
            PickupInput.SelectedIndex = 0;
            ProductInput.ItemsSource = Core.DB.Products.AsNoTracking().OrderBy(x => x.Name).ToList();
            ProductInput.SelectedIndex = 0;
            OrderedInput.SelectedDate = DateTime.Today;
            DeliveryInput.SelectedDate = DateTime.Today.AddDays(3);
            LinesGrid.ItemsSource = lines;
            if (id.HasValue)
            {
                var order = Core.DB.Orders.AsNoTracking().FirstOrDefault(o => o.Id == id.Value);
                if (order == null)
                {
                    throw new InvalidOperationException("Заказ уже удален.");
                }

                IdPanel.Visibility = Visibility.Visible;
                IdInput.Text = order.Id.ToString();
                CustomerInput.SelectedValue = order.CustomerId;
                StatusInput.SelectedValue = order.StatusId;
                PickupInput.SelectedValue = order.PickupPointId;
                OrderedInput.SelectedDate = order.OrderedAt;
                DeliveryInput.SelectedDate = order.DeliveryAt;
                CodeInput.Text = order.PickupCode;
                foreach (var item in Core.DB.OrderItems.AsNoTracking().Include(i => i.Products).Where(i => i.OrderId == id.Value).ToList())
                {
                    lines.Add(new OrderItems
                    {
                        ProductId = item.ProductId,
                        Products = item.Products,
                        Quantity = item.Quantity
                    });
                }
            }
        }

        private void AddLineClick(object sender, RoutedEventArgs e)
        {
            var product = ProductInput.SelectedItem as Products;
            int quantity;
            if (product == null || !int.TryParse(QuantityInput.Text, out quantity) || quantity <= 0)
            {
                MessageBox.Show("Выберите товар и укажите целое положительное количество.", "Информация");
                return;
            }

            if (lines.Any(i => i.ProductId == product.Id))
            {
                MessageBox.Show("Товар уже добавлен. Измените количество в таблице.", "Информация");
                return;
            }

            lines.Add(new OrderItems
            {
                ProductId = product.Id,
                Products = product,
                Quantity = quantity
            });
        }

        private void RemoveLineClick(object sender, RoutedEventArgs e)
        {
            var line = LinesGrid.SelectedItem as OrderItems;
            if (line != null)
            {
                lines.Remove(line);
            }
        }

        private void SaveClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            Orders order = null;
            var changedItems = new List<OrderItems>();
            try
            {
                if (!LinesGrid.CommitEdit(DataGridEditingUnit.Cell, true) || !LinesGrid.CommitEdit(DataGridEditingUnit.Row, true))
                {
                    MessageBox.Show("Исправьте количество в таблице товаров.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (lines.Count == 0 || lines.Any(i => i.Quantity <= 0))
                {
                    MessageBox.Show("Добавьте хотя бы один товар. Количество должно быть положительным.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (lines.Select(i => i.ProductId).Distinct().Count() != lines.Count)
                {
                    MessageBox.Show("Один товар указан несколько раз.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (CustomerInput.SelectedValue == null || PickupInput.SelectedValue == null || StatusInput.SelectedValue == null)
                {
                    MessageBox.Show("Выберите клиента, статус и пункт выдачи.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (!OrderedInput.SelectedDate.HasValue || !DeliveryInput.SelectedDate.HasValue)
                {
                    MessageBox.Show("Укажите дату заказа и дату выдачи.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (DeliveryInput.SelectedDate.Value < OrderedInput.SelectedDate.Value)
                {
                    MessageBox.Show("Дата выдачи не может быть раньше даты заказа.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(CodeInput.Text))
                {
                    MessageBox.Show("Укажите код получения.", "Проверка данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Заголовок заказа и товары сохраняются одной транзакцией.
                using (var transaction = Core.DB.Database.BeginTransaction())
                {
                    if (orderId.HasValue)
                    {
                        order = Core.DB.Orders.Find(orderId.Value);
                    }
                    else
                    {
                        order = new Orders();
                    }

                    if (order == null)
                    {
                        throw new InvalidOperationException("Заказ уже удален.");
                    }

                    order.CustomerId = (int)CustomerInput.SelectedValue;
                    order.StatusId = (int)StatusInput.SelectedValue;
                    order.PickupPointId = (int)PickupInput.SelectedValue;
                    order.OrderedAt = OrderedInput.SelectedDate.Value;
                    order.DeliveryAt = DeliveryInput.SelectedDate.Value;
                    order.PickupCode = CodeInput.Text.Trim();
                    if (!orderId.HasValue)
                    {
                        Core.DB.Orders.Add(order);
                    }

                    Core.DB.SaveChanges();
                    var existing = Core.DB.OrderItems.Where(i => i.OrderId == order.Id).ToDictionary(i => i.ProductId);
                    changedItems.AddRange(existing.Values);
                    foreach (var item in existing.Values.Where(i => !lines.Any(line => line.ProductId == i.ProductId)).ToList())
                    {
                        Core.DB.OrderItems.Remove(item);
                    }

                    foreach (var line in lines)
                    {
                        OrderItems item;
                        if (existing.TryGetValue(line.ProductId, out item))
                        {
                            item.Quantity = line.Quantity;
                        }
                        else
                        {
                            item = new OrderItems
                            {
                                OrderId = order.Id,
                                ProductId = line.ProductId,
                                Quantity = line.Quantity
                            };
                            Core.DB.OrderItems.Add(item);
                            changedItems.Add(item);
                        }
                    }

                    Core.DB.SaveChanges();
                    transaction.Commit();
                }

                foreach (var item in changedItems)
                {
                    Core.DB.Entry(item).State = EntityState.Detached;
                }

                Core.DB.Entry(order).State = EntityState.Detached;
                NavigationService.Navigate(new OrdersPage());
            }
            catch (Exception ex)
            {
                foreach (var item in changedItems)
                {
                    Core.DB.Entry(item).State = EntityState.Detached;
                }

                if (order != null)
                {
                    Core.DB.Entry(order).State = EntityState.Detached;
                }

                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new OrdersPage());
        }
    }
}
