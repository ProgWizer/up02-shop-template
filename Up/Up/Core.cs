using System.Linq;

namespace Up
{
    internal static class Core
    {
        public static UP02_MaterialsEntities DB = new UP02_MaterialsEntities();
        public static Users CurrentUser;

        // Возвращаем заказ к данным, которые были сохранены в БД.
        public static void CancelChanges(Orders order)
        {
            if (order == null)
            {
                return;
            }

            var savedItems = DB.OrderItems.Where(i => i.OrderId == order.Id).ToList();

            // Убираем новые позиции, которых ещё нет в БД.
            foreach (var item in order.OrderItems.ToList())
            {
                bool exists = savedItems.Any(i => i.ProductId == item.ProductId);
                if (exists == false)
                {
                    DB.OrderItems.Remove(item);
                }
            }

            bool orderExists = DB.Orders.Any(o => o.Id == order.Id);
            if (orderExists == false)
            {
                // Заказ не был сохранён — отменяем его добавление.
                DB.Orders.Remove(order);
                return;
            }

            // Reload перечитывает конкретную запись из БД и отменяет её изменения.
            DB.Entry(order).Reload();
            foreach (var item in savedItems)
            {
                DB.Entry(item).Reload();
            }
        }
        // Отмена неудачного добавления, изменения или удаления товара.
        public static void CancelProductChanges(Products product, bool newProduct)
        {
            if (product == null)
            {
                return;
            }

            if (newProduct)
            {
                DB.Products.Remove(product);
            }
            else
            {
                DB.Entry(product).Reload();
            }
        }
    }
}
