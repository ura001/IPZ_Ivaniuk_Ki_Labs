using System.Windows;
using lab2_10.Entity;
using lab2_10.Infrastructure;
using lab2_10.Request;

namespace lab2_10;

public partial class SendNotificationWindow : Window
{
    public SendNotificationEntity NotificationEntity { get; } = new();

    public SendNotificationWindow()
    {
        InitializeComponent();
        DataContext = NotificationEntity;
    }

    // Система сповіщень: перевірка даних → запит на сервер → повідомлення про результат
    private async void SendClick(object sender, RoutedEventArgs e)
    {
        try
        {
            NotificationEntity.ErrorText = NotificationEntity.Validate();
            if (NotificationEntity.ErrorText.Length > 0) return;

            NotificationEntity.IsBusy = true;
            try
            {
                await SendNotificationRequest.Send(NotificationEntity.Recipient.Trim(), NotificationEntity.Text.Trim());
            }
            finally
            {
                NotificationEntity.IsBusy = false;
            }

            MessageBox.Show(this, "Сповіщення успішно відправлено.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            if (ex is ApiException { Code: not "UNAUTHORIZED" } api)
                NotificationEntity.ErrorText = api.Message; // очікувана помилка – текст під формою
            else
                ErrorHelper.Show(ex, "надіслати сповіщення", this);
        }
    }

    private void CancelClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
