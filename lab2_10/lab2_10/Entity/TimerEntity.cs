namespace lab2_10.Entity;

/// <summary>Стан системи контролю часу на головному вікні (прив'язується до XAML).</summary>
public class TimerEntity : BindableBase
{
    private string _elapsedText = "00:00:00";
    private string _statusText = "Таймер не запущено.";
    private string _resultText = "";
    private string _errorText = "";
    private bool _isRunning;
    private bool _isBusy;

    public string ElapsedText
    {
        get => _elapsedText;
        set => Set(ref _elapsedText, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => Set(ref _statusText, value);
    }

    /// <summary>Підсумок останнього завершеного відрізка («Відпрацьовано: 8 год 05 хв»).</summary>
    public string ResultText
    {
        get => _resultText;
        set => Set(ref _resultText, value);
    }

    public string ErrorText
    {
        get => _errorText;
        set => Set(ref _errorText, value);
    }

    public bool IsRunning
    {
        get => _isRunning;
        set => Set(ref _isRunning, value);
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

    /// <summary>«540» → «9 год 00 хв».</summary>
    public static string FormatMinutes(int minutes) => $"{minutes / 60} год {minutes % 60:00} хв";
}
