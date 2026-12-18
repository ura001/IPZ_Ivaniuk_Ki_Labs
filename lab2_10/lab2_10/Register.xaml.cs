using System.Windows;
using lab2_10.Entity;
using lab2_10.Infrastructure;
using lab2_10.Request;

namespace lab2_10;

public partial class Register : Window
{
    public RegisterEntity RegisterEntity { get; } = new();

    public Register()
    {
        InitializeComponent();
        DataContext = RegisterEntity;
    }

    private async void RegisterButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            RegisterEntity.ErrorText = RegisterEntity.Validate();
            if (RegisterEntity.ErrorText.Length > 0) return;

            RegisterEntity.IsBusy = true;
            try
            {
                await RegisterRequest.Send(RegisterEntity.Login.Trim(), RegisterEntity.Password);
            }
            finally
            {
                RegisterEntity.IsBusy = false;
            }

            MessageBox.Show(this, "Реєстрація успішна! Тепер увійдіть у систему.", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            Close(sender, e);
        }
        catch (Exception ex)
        {
            if (ex is ApiException api)
                RegisterEntity.ErrorText = api.Message; // очікувана помилка – текст під формою, без зайвого діалогу
            else
                ErrorHelper.Show(ex, "виконати реєстрацію", this);
        }
    }

    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        RegisterEntity.Password = PasswordBox.Password;
    }

    private void ConfirmPasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        RegisterEntity.ConfirmPassword = ConfirmPasswordBox.Password;
    }

    private void Close(object sender, RoutedEventArgs e)
    {
        var login = new Login();
        login.Show();
        Close();
    }
}
