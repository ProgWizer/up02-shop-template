using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Up
{
    public partial class OrdersPage : Page
    {
        public OrdersPage()
        {
            InitializeComponent();
            if (CanViewOrders() == false)
            {
                return;
            }

            LoadUser();
            RefreshOrders();
        }

        private bool CanViewOrders()
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId == 1)
            {
                MessageBox.Show("Заказы доступны менеджеру и администратору.", "Информация");
                AdminPanel.IsEnabled = false;
                OrderList.IsEnabled = false;
                return false;
            }
            return true;
        }

        private void LoadUser()
        {
            UserLabel.Text = Core.CurrentUser.FullName;
            if (Core.CurrentUser.RoleId != 3)
            {
                AdminPanel.Visibility = Visibility.Collapsed;
            }
        }

        private void RefreshOrders()
        {
            // Читаем список без отслеживания, чтобы его просмотр не мешал редактированию.
            OrderList.ItemsSource = Core.DB.Orders.AsNoTracking().Include(o => o.OrderStatuses).Include(o => o.PickupPoints).Include(o => o.OrderItems.Select(i => i.Products)).OrderBy(o => o.Id).ToList();
        }

        private void AddClick(object sender, RoutedEventArgs e)
        {
            EditOrder(0);
        }

        private void EditClick(object sender, RoutedEventArgs e)
        {
            var order = OrderList.SelectedItem as Orders;
            if (order == null)
            {
                MessageBox.Show("Выберите заказ.", "Информация");
                return;
            }

            EditOrder(order.Id);
        }

        private void OrderDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var order = OrderList.SelectedItem as Orders;
            if (Core.CurrentUser != null && Core.CurrentUser.RoleId == 3 && order != null)
            {
                EditOrder(order.Id);
            }
        }

        private void EditOrder(int id)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            try
            {
                NavigationService.Navigate(new OrderEditPage(id));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void DeleteClick(object sender, RoutedEventArgs e)
        {
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId != 3)
            {
                return;
            }

            var selected = OrderList.SelectedItem as Orders;
            if (selected == null)
            {
                MessageBox.Show("Выберите заказ.", "Информация");
                return;
            }

            if (MessageBox.Show("Удалить заказ №" + selected.Id + "?", "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            {
                return;
            }

            Orders order = null;
            try
            {
                order = Core.DB.Orders.Include(o => o.OrderItems).FirstOrDefault(o => o.Id == selected.Id);
                if (order == null)
                {
                    MessageBox.Show("Заказ уже удален.", "Информация");
                    RefreshOrders();
                    return;
                }

                Core.DB.Orders.Remove(order);
                Core.DB.SaveChanges();
                RefreshOrders();
            }
            catch (Exception ex)
            {
                // После ошибки убираем несохранённые изменения.
                Core.CancelChanges(order);

                MessageBox.Show(ex.Message, "Ошибка");
            }
        }

        private void BackClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductsPage());
        }
    }

}
