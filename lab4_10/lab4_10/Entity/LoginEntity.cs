namespace lab4_10.Entity;

public class LoginEntity : BindableBase
{
    private string _login = "";
    private string _password = "";
    private string _errorText = "";
    private bool _isBusy;

    public string Login
    {
        get => _login;
        set => Set(ref _login, value);
    }

    public string Password
    {
        get => _password;
        set => Set(ref _password, value);
    }

    public string ErrorText
    {
        get => _errorText;
        set => Set(ref _errorText, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            if (Set(ref _isBusy, value)) OnPropertyChanged(nameof(IsIdle));
        }
    }

    public bool IsIdle => !IsBusy;

    /// <summary>Повертає текст помилки або порожній рядок, якщо дані коректні.</summary>
    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(Login)) return "Введіть логін.";
        if (string.IsNullOrEmpty(Password)) return "Введіть пароль.";
        return "";
    }
}
