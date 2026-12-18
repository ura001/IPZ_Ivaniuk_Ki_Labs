using System.Windows;
using lab4_10.Entity;
using lab4_10.Infrastructure;
using lab4_10.Request;

namespace lab4_10;

public partial class SendScheduleWindow : Window
{
    public SendScheduleEntity ScheduleEntity { get; } = new();

    public SendScheduleWindow()
    {
        InitializeComponent();
        DataContext = ScheduleEntity;
    }

    // Система графіків: перевірка даних → запит на сервер (графік, відправник, час) → повідомлення про результат
    private async void SendClick(object sender, RoutedEventArgs e)
    {
        try
        {
            ScheduleEntity.ErrorText = ScheduleEntity.Validate();
            if (ScheduleEntity.ErrorText.Length > 0) return;

            ScheduleEntity.IsBusy = true;
            try
            {
                await SendScheduleRequest.Send(ScheduleEntity.Employee.Trim(), ScheduleEntity.Date.Trim(),
                    ScheduleEntity.Start.Trim(), ScheduleEntity.End.Trim(), ScheduleEntity.Note.Trim());
            }
            finally
            {
                ScheduleEntity.IsBusy = false;
            }

            MessageBox.Show(this, "Графік успішно відправлено.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            Close();
        }
        catch (Exception ex)
        {
            if (ex is ApiException { Code: not "UNAUTHORIZED" } api)
                ScheduleEntity.ErrorText = api.Message; // очікувана помилка – текст під формою
            else
                ErrorHelper.Show(ex, "надіслати графік", this);
        }
    }

    private void CancelClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
