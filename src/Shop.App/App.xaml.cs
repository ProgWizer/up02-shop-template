using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
namespace Shop.App;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo("ru-RU");
        CultureInfo.CurrentUICulture=CultureInfo.GetCultureInfo("ru-RU");
        try
        {
            var settings=Settings.Load(e.Args.Length>0 ? e.Args[0] : "bicycles");
            Resources["AccentBrush"]=(SolidColorBrush)new BrushConverter().ConvertFromString(settings.Accent)!;
            Resources["SecondaryBrush"]=(SolidColorBrush)new BrushConverter().ConvertFromString(settings.SecondaryBackground)!;
            Resources["ShopFont"]=new FontFamily(settings.FontFamily);
            new MainWindow(new Database(settings)).Show();
        }
        catch(Exception ex)
        {
            MessageBox.Show(ex.Message,"Не удалось запустить магазин",MessageBoxButton.OK,MessageBoxImage.Error);
            Shutdown();
        }
    }
}
