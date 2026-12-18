using System.Globalization;

namespace lab4_10.Entity;

public class SendScheduleEntity : BindableBase
{
    private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd.MM.yyyy" };

    private string _employee = "";
    private string _date = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
    private string _start = "09:00";
    private string _end = "17:00";
    private string _note = "";
    private string _errorText = "";
    private bool _isBusy;

    public string Employee
    {
        get => _employee;
        set => Set(ref _employee, value);
    }

    public string Date
    {
        get => _date;
        set => Set(ref _date, value);
    }

    public string Start
    {
        get => _start;
        set => Set(ref _start, value);
    }

    public string End
    {
        get => _end;
        set => Set(ref _end, value);
    }

    public string Note
    {
        get => _note;
        set => Set(ref _note, value);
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

    /// <summary>Ті самі правила, що й на сервері (ScheduleService).</summary>
    public string Validate()
    {
        if (string.IsNullOrWhiteSpace(Employee)) return "Вкажіть логін працівника.";
        if (!DateTime.TryParseExact(Date.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return "Дата має формат РРРР-ММ-ДД або ДД.ММ.РРРР.";
        if (day.Date < DateTime.Today) return "Дата графіка не може бути в минулому.";
        if (!TimeSpan.TryParseExact(Start.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var from) ||
            !TimeSpan.TryParseExact(End.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var to))
            return "Час має формат ГГ:ХХ (наприклад, 09:00).";
        if (to <= from) return "Час завершення має бути пізніше за час початку.";
        if ((to - from).TotalHours > 12) return "Робочий день не може тривати більше 12 годин.";
        if (Note.Trim().Length > 200) return "Примітка задовга (максимум 200 символів).";
        return "";
    }
}
