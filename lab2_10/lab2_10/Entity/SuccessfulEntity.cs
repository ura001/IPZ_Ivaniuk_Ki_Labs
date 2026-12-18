using System.Collections.ObjectModel;

namespace lab2_10.Entity;

public class SuccessfulEntity : BindableBase
{
    private string _infoText = "";
    private string _errorText = "";
    private bool _isBusy;

    public ObservableCollection<SuccessfulInfo> Workers { get; } = new();

    /// <summary>Пояснення, коли список порожній.</summary>
    public string InfoText
    {
        get => _infoText;
        set => Set(ref _infoText, value);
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
}
