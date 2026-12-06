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
            if (Core.CurrentUser == null || Core.CurrentUser.RoleId == 1)
            {
                throw new InvalidOperationException("Заказы доступны менеджеру и администратору.");
            }

            InitializeComponent();
            UserLabel.Text = Core.CurrentUser.FullName;
            if (Core.CurrentUser.RoleId != 3)
            {
                AdminPanel.Visibility = Visibility.Collapsed;
            }

            RefreshOrders();
        }

        private void RefreshOrders()
        {
            OrderList.ItemsSource = Core.DB.Orders.AsNoTracking().Include(o => o.OrderStatuses).Include(o => o.PickupPoints).Include(o => o.OrderItems.Select(i => i.Products)).OrderBy(o => o.Id).ToList();
        }

        private void AddClick(object sender, RoutedEventArgs e)
        {
            EditOrder(null);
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

        private void EditOrder(int? id)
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
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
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
                order = Core.DB.Orders.Find(selected.Id);
                if (order == null)
                {
                    throw new InvalidOperationException("Заказ уже удален.");
                }

                Core.DB.Orders.Remove(order);
                Core.DB.SaveChanges();
                RefreshOrders();
            }
            catch (Exception ex)
            {
                if (order != null)
                {
                    Core.DB.Entry(order).State = EntityState.Detached;
                }

                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BackClick(object sender, RoutedEventArgs e)
        {
            NavigationService.Navigate(new ProductsPage());
        }
    }
}
