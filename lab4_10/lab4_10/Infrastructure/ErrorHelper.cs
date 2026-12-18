using System.IO;
using System.Windows;

namespace lab4_10.Infrastructure;

/// <summary>Єдине місце показу помилок: зрозумілий текст користувачу, технічні деталі – у client.log.</summary>
public static class ErrorHelper
{
    public static void Show(Exception ex, string action, Window? owner = null)
    {
        string text;
        if (ex is ApiException api)
        {
            text = api.Message;
        }
        else
        {
            text = $"Не вдалося {action}. Спробуйте ще раз; якщо помилка повторюється – перезапустіть програму.\nДеталі записано у файл client.log.";
            WriteLog(action, ex);
        }

        try
        {
            if (owner != null && owner.IsLoaded)
                MessageBox.Show(owner, text, "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
            else
                MessageBox.Show(text, "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (InvalidOperationException)
        {
            MessageBox.Show(text, "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        if (ex is ApiException { Code: "UNAUTHORIZED" })
            WindowNavigator.ToLogin();
    }

    private static void WriteLog(string action, Exception ex)
    {
        try
        {
            File.AppendAllText("client.log", $"{DateTime.Now:s} [{action}] {ex}{Environment.NewLine}");
        }
        catch (Exception)
        {
            // журнал недоступний – не заважаємо користувачу
        }
    }
}
