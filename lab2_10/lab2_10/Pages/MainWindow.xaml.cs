using System.Globalization;
using System.Windows;
using System.Windows.Threading;
using lab2_10.Entity;
using lab2_10.Infrastructure;
using lab2_10.Request;

namespace lab2_10;

public partial class MainWindow : Window
{
    public TimerEntity TimerEntity { get; } = new();

    private readonly DispatcherTimer _clock = new() { Interval = TimeSpan.FromSeconds(1) };
    private DateTime _startedAt;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = TimerEntity;
        HelloText.Text = $"Вітаємо, {AppSession.Login}!";
        _clock.Tick += (_, _) => ShowElapsed();
        Closed += (_, _) => _clock.Stop();
    }

    // Система контролю часу: кнопка «Почати» → запит на сервер → початок відліку на екрані
    private async void StartClick(object sender, RoutedEventArgs e)
    {
        try
        {
            TimerEntity.ErrorText = "";
            TimerEntity.ResultText = "";
            TimerEntity.IsBusy = true;
            try
            {
                var info = await StartTimerRequest.Send();
                _startedAt = DateTime.ParseExact(info.StartedAt, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                TimerEntity.IsRunning = true;
                TimerEntity.StatusText = $"Робочий час іде з {_startedAt:HH:mm}";
                ShowElapsed();
                _clock.Start();
            }
            finally
            {
                TimerEntity.IsBusy = false;
            }
        }
        catch (Exception ex)
        {
            if (ex is ApiException { Code: not "UNAUTHORIZED" } api)
                TimerEntity.ErrorText = api.Message;
            else
                ErrorHelper.Show(ex, "розпочати відлік часу", this);
        }
    }

    // Кнопка «Завершити» → запит на сервер → показуємо розрахований сервером відпрацьований час
    private async void StopClick(object sender, RoutedEventArgs e)
    {
        try
        {
            TimerEntity.ErrorText = "";
            TimerEntity.IsBusy = true;
            try
            {
                var info = await StopTimerRequest.Send();
                _clock.Stop();
                TimerEntity.IsRunning = false;
                TimerEntity.ElapsedText = "00:00:00";
                TimerEntity.StatusText = "Таймер не запущено.";
                TimerEntity.ResultText = $"Відпрацьовано: {TimerEntity.FormatMinutes(info.WorkedMinutes)}";
            }
            finally
            {
                TimerEntity.IsBusy = false;
            }
        }
        catch (Exception ex)
        {
            if (ex is ApiException { Code: not "UNAUTHORIZED" } api)
                TimerEntity.ErrorText = api.Message;
            else
                ErrorHelper.Show(ex, "завершити відлік часу", this);
        }
    }

    private void ShowElapsed()
    {
        var span = DateTime.Now - _startedAt;
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;
        TimerEntity.ElapsedText = $"{(int)span.TotalHours:00}:{span.Minutes:00}:{span.Seconds:00}";
    }

    private void OpenViewerClick(object sender, RoutedEventArgs e)
    {
        new ViewerWindow { Owner = this }.ShowDialog();
    }

    private void OpenSendNotificationClick(object sender, RoutedEventArgs e)
    {
        new SendNotificationWindow { Owner = this }.ShowDialog();
    }

    private void OpenSendScheduleClick(object sender, RoutedEventArgs e)
    {
        new SendScheduleWindow { Owner = this }.ShowDialog();
    }

    private void OpenSuccessfulClick(object sender, RoutedEventArgs e)
    {
        new SuccessfulWindow { Owner = this }.ShowDialog();
    }

    private async void LogoutClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await LogoutRequest.Send();
            MessageBox.Show(this, "Ви успішно вийшли з системи.", "Вихід", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            // повідомлення про помилку; якщо сесія вже завершена, ErrorHelper сам поверне до входу
            ErrorHelper.Show(ex, "повідомити сервер про вихід", this);
            if (ex is ApiException { Code: "UNAUTHORIZED" }) return;
        }

        WindowNavigator.ToLogin();
    }
}
