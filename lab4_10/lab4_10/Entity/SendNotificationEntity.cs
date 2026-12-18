namespace lab4_10.Entity;

public class SendNotificationEntity : BindableBase
{
    private string _recipient = "";
    private string _text = "";
    private string _errorText = "";
    private bool _isBusy;

    public string Recipient
    {
        get => _recipient;
        set => Set(ref _recipient, value);
    }

    public string Text
    {
        get => _text;
        set => Set(ref _text, value);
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

    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(Recipient)) return "Вкажіть логін одержувача.";
        if (string.IsNullOrWhiteSpace(Text)) return "Введіть текст сповіщення.";
        if (Text.Trim().Length > 500) return "Текст сповіщення задовгий (максимум 500 символів).";
        return "";
    }
}
