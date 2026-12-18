using System.Windows;
using lab4_10.Entity;
using lab4_10.Infrastructure;
using lab4_10.Request;

namespace lab4_10;

public partial class Login : Window
{
    public LoginEntity LoginEntity { get; } = new();

    public Login()
    {
        InitializeComponent();
        DataContext = LoginEntity;
    }

    private async void LoginButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            LoginEntity.ErrorText = LoginEntity.Validate();
            if (LoginEntity.ErrorText.Length > 0) return;

            LoginEntity.IsBusy = true;
            try
            {
                var info = await LoginRequest.Send(LoginEntity.Login.Trim(), LoginEntity.Password);
                AppSession.Start(info);
            }
            finally
            {
                LoginEntity.IsBusy = false;
            }

            var main = new MainWindow();
            main.Show();
            Close();
        }
        catch (Exception ex)
        {
            if (ex is ApiException api)
                LoginEntity.ErrorText = api.Message; // очікувана помилка – текст під формою, без зайвого діалогу
            else
                ErrorHelper.Show(ex, "виконати вхід", this);
        }
    }

    private void OpenRegisterWindow_Click(object sender, RoutedEventArgs e)
    {
        var register = new Register();
        register.Show();
        Close();
    }

    // PasswordBox не підтримує прив'язку даних – переносимо значення у модель вручну.
    private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
    {
        LoginEntity.Password = PasswordBox.Password;
    }
}
