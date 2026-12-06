using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Up
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ru-RU");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("ru-RU");
            string icon = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "icon.ico");
            if (File.Exists(icon))
            {
                Resources["ShopIcon"] = BitmapFrame.Create(new Uri(icon));
            }

            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Core.DB.Dispose();
            base.OnExit(e);
        }
    }
}
