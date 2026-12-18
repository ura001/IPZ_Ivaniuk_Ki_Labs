using System.Windows;
using lab2_10.Entity;

namespace lab2_10.Infrastructure;

public static class WindowNavigator
{
    /// <summary>Завершує сесію на клієнті, відкриває вікно входу і закриває всі інші вікна.</summary>
    public static void ToLogin()
    {
        AppSession.Clear();
        var login = new Login();
        login.Show();
        foreach (var w in Application.Current.Windows.OfType<Window>().Where(w => w != login).ToList())
            w.Close();
    }
}
