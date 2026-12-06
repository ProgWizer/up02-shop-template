using System;
using System.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Windows;

namespace Up
{
    internal static class Core
    {
        public static UP02_BicyclesEntities DB = new UP02_BicyclesEntities();
        public static Users CurrentUser;
        public static bool IsAdmin { get { return CurrentUser != null && CurrentUser.RoleId == 3; } }
        public static bool CanSearch { get { return CurrentUser != null && (CurrentUser.RoleId == 2 || CurrentUser.RoleId == 3); } }
        public static string ImagesFolder { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images"); } }

        public static bool VerifyPassword(Users user, string password)
        {
            byte[] expected = Convert.FromBase64String(user.PasswordHash);
            byte[] actual;
            using (var hash = new Rfc2898DeriveBytes(password, Convert.FromBase64String(user.PasswordSalt), 100000, HashAlgorithmName.SHA256))
                actual = hash.GetBytes(32);
            int difference = expected.Length ^ actual.Length;
            for (int i = 0; i < Math.Min(expected.Length, actual.Length); i++) difference |= expected[i] ^ actual[i];
            return difference == 0;
        }

        // После ошибки записи сбрасываем несохраненные изменения общего контекста.
        public static void ResetDB()
        {
            DB.Dispose();
            DB = new UP02_BicyclesEntities();
        }

        public static void ShowError(Window owner, Exception error)
        {
            Exception current = error;
            while (current.InnerException != null) current = current.InnerException;
            string message = current.Message;
            var sql = current as SqlException;
            if (sql != null)
            {
                if (sql.Number == 547) message = "Действие нарушает связи данных. Товар, входящий в заказ, удалить нельзя.";
                else if (sql.Number == 2601 || sql.Number == 2627) message = "Такой артикул уже существует. Укажите другой.";
                else message = "Ошибка работы с базой данных. Проверьте подключение к SQL Server и повторите действие.";
            }
            MessageBox.Show(owner, message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
