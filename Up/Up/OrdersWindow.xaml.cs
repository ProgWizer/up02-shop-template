using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Up
{
    public partial class OrdersWindow : Window
    {
        public OrdersWindow()
        {
            if (!Core.CanSearch) throw new InvalidOperationException("Заказы доступны менеджеру и администратору.");
            InitializeComponent(); UserLabel.Text = Core.CurrentUser.FullName;
            AdminPanel.Visibility = Core.IsAdmin ? Visibility.Visible : Visibility.Collapsed;
            RefreshOrders();
        }
        private void RefreshOrders()
        {
            OrderList.ItemsSource = Core.DB.Orders.AsNoTracking().Include(o => o.OrderStatuses).Include(o => o.PickupPoints)
                .Include(o => o.OrderItems.Select(i => i.Products)).OrderBy(o => o.Id).ToList();
        }
        private void AddClick(object sender, RoutedEventArgs e) { EditOrder(null); }
        private void EditClick(object sender, RoutedEventArgs e)
        {
            var order = OrderList.SelectedItem as Orders;
            if (order == null) { MessageBox.Show(this, "Выберите заказ.", "Информация"); return; }
            EditOrder(order.Id);
        }
        private void OrderDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var order = OrderList.SelectedItem as Orders;
            if (Core.IsAdmin && order != null) EditOrder(order.Id);
        }
        private void EditOrder(int? id)
        {
            if (!Core.IsAdmin) return;
            try { new OrderWindow(id) { Owner = this }.ShowDialog(); RefreshOrders(); }
            catch (Exception ex) { Core.ShowError(this, ex); }
        }
        private void DeleteClick(object sender, RoutedEventArgs e)
        {
            if (!Core.IsAdmin) return;
            var selected = OrderList.SelectedItem as Orders;
            if (selected == null) { MessageBox.Show(this, "Выберите заказ.", "Информация"); return; }
            if (MessageBox.Show(this, "Удалить заказ №" + selected.Id + "?", "Удаление заказа", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                var order = Core.DB.Orders.Find(selected.Id);
                if (order == null) throw new InvalidOperationException("Заказ уже удален.");
                Core.DB.Orders.Remove(order); Core.DB.SaveChanges(); RefreshOrders();
            }
            catch (Exception ex) { Core.ResetDB(); Core.ShowError(this, ex); }
        }
        private void BackClick(object sender, RoutedEventArgs e) { Close(); }
    }
}
