using System.Windows;
using lab2_10.Entity;
using lab2_10.Infrastructure;
using lab2_10.Request;

namespace lab2_10;

public partial class ViewerWindow : Window
{
    public ViewerEntity ViewerEntity { get; } = new();

    public ViewerWindow()
    {
        InitializeComponent();
        DataContext = ViewerEntity;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadNotificationsAsync();
        }
        catch (Exception ex)
        {
            HandleError(ex, "завантажити сповіщення");
        }
    }

    private async void ShowNotificationsClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadNotificationsAsync();
        }
        catch (Exception ex)
        {
            HandleError(ex, "завантажити сповіщення");
        }
    }

    private async void ShowSchedulesClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadSchedulesAsync();
        }
        catch (Exception ex)
        {
            HandleError(ex, "завантажити графіки");
        }
    }

    // Перегляд сповіщень: запит → список; «не знайдено» – не помилка, а пояснення під списком
    private async Task LoadNotificationsAsync()
    {
        ViewerEntity.ShowNotifications = true;
        ViewerEntity.ErrorText = "";
        ViewerEntity.InfoText = "";
        ViewerEntity.IsBusy = true;
        try
        {
            var list = await NotificationsRequest.Send();
            ViewerEntity.Notifications.Clear();
            foreach (var n in list) ViewerEntity.Notifications.Add(n);
            ViewerEntity.SelectedNotification = ViewerEntity.Notifications.FirstOrDefault();
        }
        catch (ApiException api) when (api.Code == "NOT_FOUND")
        {
            ViewerEntity.Notifications.Clear();
            ViewerEntity.InfoText = api.Message;
        }
        finally
        {
            ViewerEntity.IsBusy = false;
        }
    }

    private async Task LoadSchedulesAsync()
    {
        ViewerEntity.ShowNotifications = false;
        ViewerEntity.ErrorText = "";
        ViewerEntity.InfoText = "";
        ViewerEntity.IsBusy = true;
        try
        {
            var list = await SchedulesRequest.Send();
            ViewerEntity.Schedules.Clear();
            foreach (var s in list) ViewerEntity.Schedules.Add(s);
            ViewerEntity.SelectedSchedule = ViewerEntity.Schedules.FirstOrDefault();
        }
        catch (ApiException api) when (api.Code == "NOT_FOUND")
        {
            ViewerEntity.Schedules.Clear();
            ViewerEntity.InfoText = api.Message;
        }
        finally
        {
            ViewerEntity.IsBusy = false;
        }
    }

    private void HandleError(Exception ex, string action)
    {
        if (ex is ApiException { Code: not "UNAUTHORIZED" } api)
            ViewerEntity.ErrorText = api.Message;
        else
            ErrorHelper.Show(ex, action, this);
    }

    private void CloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
