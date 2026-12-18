namespace lab2_10.Entity;

public class LoginInfo
{
    public int UserId { get; set; }
    public string Login { get; set; } = "";
    public string Token { get; set; } = "";
}

/// <summary>Робочий відрізок після «Почати» / «Завершити» (дати – рядки «РРРР-ММ-ДД ГГ:ХХ:СС»).</summary>
public class TimerInfo
{
    public int EntryId { get; set; }
    public string StartedAt { get; set; } = "";
    public string? EndedAt { get; set; }
    public int WorkedMinutes { get; set; }
}

public class NotificationInfo
{
    public int Id { get; set; }
    public string Sender { get; set; } = "";
    public string Text { get; set; } = "";
    public string CreatedAt { get; set; } = "";
}

public class ScheduleInfo
{
    public int Id { get; set; }
    public string Sender { get; set; } = "";
    public string WorkDate { get; set; } = "";
    public string StartTime { get; set; } = "";
    public string EndTime { get; set; } = "";
    public string Hours { get; set; } = "";
    public string Note { get; set; } = "";
    public string CreatedAt { get; set; } = "";
}

public class SuccessfulInfo
{
    public int Place { get; set; }
    public string Login { get; set; } = "";
    public string WorkedHours { get; set; } = "";
    public int NormPercent { get; set; }
}
