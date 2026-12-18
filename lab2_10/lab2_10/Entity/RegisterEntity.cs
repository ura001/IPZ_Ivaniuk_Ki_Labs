using System.Text.RegularExpressions;

namespace lab2_10.Entity;

public class RegisterEntity : BindableBase
{
    private static readonly Regex LoginRegex = new(@"^[A-Za-z0-9_.\-]{3,32}$");
    private const string SpecialChars = "!@#$%^&*()-_=+[]{}|;:'\",.<>?/";

    private string _login = "";
    private string _password = "";
    private string _confirmPassword = "";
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

    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => Set(ref _confirmPassword, value);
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

    /// <summary>Ті самі правила, що й на сервері: користувач бачить помилку одразу, без запиту.</summary>
    public string Validate()
    {
        var login = Login.Trim();
        if (!LoginRegex.IsMatch(login)) return "Логін має містити 3–32 символи: латинські літери, цифри, '_', '-' або '.'.";
        if (Password.Length < 8) return "Пароль має бути не коротшим за 8 символів.";
        if (!Password.Any(char.IsUpper)) return "Пароль має містити хоча б одну велику літеру.";
        if (!Password.Any(char.IsLower)) return "Пароль має містити хоча б одну малу літеру.";
        if (!Password.Any(char.IsDigit)) return "Пароль має містити хоча б одну цифру.";
        if (!Password.Any(c => SpecialChars.Contains(c))) return "Пароль має містити хоча б один спеціальний символ.";
        if (Password != ConfirmPassword) return "Паролі не збігаються.";
        return "";
    }
}
