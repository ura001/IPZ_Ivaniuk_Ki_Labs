using System.Collections.ObjectModel;

namespace lab2_10.Entity;

/// <summary>Стан вікна «Сповіщення та графіки»: який список показано, самі списки й повідомлення.</summary>
public class ViewerEntity : BindableBase
{
    private bool _showNotifications = true;
    private string _infoText = "";
    private string _errorText = "";
    private bool _isBusy;
    private NotificationInfo? _selectedNotification;
    private ScheduleInfo? _selectedSchedule;

    public ObservableCollection<NotificationInfo> Notifications { get; } = new();
    public ObservableCollection<ScheduleInfo> Schedules { get; } = new();

    public bool ShowNotifications
    {
        get => _showNotifications;
        set
        {
            if (Set(ref _showNotifications, value)) OnPropertyChanged(nameof(ShowSchedules));
        }
    }

    public bool ShowSchedules => !ShowNotifications;

    public NotificationInfo? SelectedNotification
    {
        get => _selectedNotification;
        set => Set(ref _selectedNotification, value);
    }

    public ScheduleInfo? SelectedSchedule
    {
        get => _selectedSchedule;
        set => Set(ref _selectedSchedule, value);
    }

    /// <summary>Не помилка, а пояснення: «Сповіщень не знайдено.»</summary>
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
