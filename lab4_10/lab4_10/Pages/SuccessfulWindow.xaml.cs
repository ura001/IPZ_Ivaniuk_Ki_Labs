using System.Windows;
using lab4_10.Entity;
using lab4_10.Infrastructure;
using lab4_10.Request;

namespace lab4_10;

public partial class SuccessfulWindow : Window
{
    public SuccessfulEntity SuccessfulEntity { get; } = new();

    public SuccessfulWindow()
    {
        InitializeComponent();
        DataContext = SuccessfulEntity;
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            HandleError(ex);
        }
    }

    private async void RefreshClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await LoadAsync();
        }
        catch (Exception ex)
        {
            HandleError(ex);
        }
    }

    // Запит списку → якщо успішних немає, пояснення; якщо дані не знайдені – повідомлення сервера
    private async Task LoadAsync()
    {
        SuccessfulEntity.ErrorText = "";
        SuccessfulEntity.InfoText = "";
        SuccessfulEntity.IsBusy = true;
        try
        {
            var list = await SuccessfulRequest.Send();
            SuccessfulEntity.Workers.Clear();
            foreach (var w in list) SuccessfulEntity.Workers.Add(w);
            if (list.Count == 0) SuccessfulEntity.InfoText = "Успішних людей не знайдено.";
        }
        catch (ApiException api) when (api.Code == "NOT_FOUND")
        {
            SuccessfulEntity.Workers.Clear();
            SuccessfulEntity.InfoText = api.Message;
        }
        finally
        {
            SuccessfulEntity.IsBusy = false;
        }
    }

    private void HandleError(Exception ex)
    {
        if (ex is ApiException { Code: not "UNAUTHORIZED" } api)
            SuccessfulEntity.ErrorText = api.Message;
        else
            ErrorHelper.Show(ex, "завантажити список успішних працівників", this);
    }

    private void CloseClick(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
