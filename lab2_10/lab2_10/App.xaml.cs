using System.Windows;
using System.Windows.Threading;
using lab2_10.Infrastructure;

namespace lab2_10;

public partial class App : Application
{
    public App()
    {
        // Остання лінія захисту: жодна помилка не повинна «валити» програму мовчки.
        DispatcherUnhandledException += OnUnhandledException;
    }

    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        ErrorHelper.Show(e.Exception, "виконати дію");
        e.Handled = true;
    }
}
