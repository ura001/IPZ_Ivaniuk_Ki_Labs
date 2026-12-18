using System.Globalization;
using lab2_10.Entity;
using lab2_10.Infrastructure;

namespace lab2_10.Request;

/// <summary>Доменна частина «сервера» в пам'яті: таймер, сповіщення, графіки, список успішних. Правила й тексти – як у lab3.</summary>
public static partial class MockServer
{
    private const int PeriodDays = 30;
    private const int NormHours = 160;

    private class MockEntry { public int Id; public int UserId; public DateTime StartedAt; public DateTime? EndedAt; public int Minutes; }
    private class MockNotification { public int Id; public int SenderId; public int RecipientId; public string Text = ""; public DateTime CreatedAt; }
    private class MockSchedule { public int Id; public int SenderId; public int EmployeeId; public DateTime WorkDate; public string Start = ""; public string End = ""; public string Note = ""; public DateTime CreatedAt; }

    private static readonly List<MockEntry> Entries = new();
    private static readonly List<MockNotification> NotificationList = new();
    private static readonly List<MockSchedule> ScheduleList = new();

    static partial void InitDomain()
    {
        var id = 1;
        foreach (var (userId, minutes) in MockData.Worked30Days)   // один «підсумковий» запис на працівника замість сотень рядків
            Entries.Add(new MockEntry { Id = id++, UserId = userId, StartedAt = DateTime.Now.AddDays(-5), EndedAt = DateTime.Now.AddDays(-5).AddMinutes(minutes), Minutes = minutes });
        foreach (var userId in MockData.RunningUsers)
            Entries.Add(new MockEntry { Id = id++, UserId = userId, StartedAt = DateTime.Now.AddHours(-2) });
        foreach (var n in MockData.Notifications)
            NotificationList.Add(new MockNotification { Id = n.Id, SenderId = n.SenderId, RecipientId = n.RecipientId, Text = n.Text, CreatedAt = Parse(n.CreatedAt) });
        foreach (var s in MockData.Schedules)
            ScheduleList.Add(new MockSchedule { Id = s.Id, SenderId = s.SenderId, EmployeeId = s.EmployeeId, WorkDate = Parse(s.WorkDate), Start = s.StartTime, End = s.EndTime, Note = s.Note, CreatedAt = Parse(s.CreatedAt) });
    }

    public static TimerInfo StartTimer()
    {
        var userId = RequireUser();
        var running = Entries.FirstOrDefault(e => e.UserId == userId && e.EndedAt == null);
        if (running != null)
            throw new ApiException("TIMER_RUNNING", $"Таймер уже запущено о {running.StartedAt:HH:mm}. Спершу завершіть його.");
        var entry = new MockEntry { Id = Entries.Max(e => e.Id) + 1, UserId = userId, StartedAt = DateTime.Now };
        Entries.Add(entry);
        return ToInfo(entry);
    }

    public static TimerInfo StopTimer()
    {
        var userId = RequireUser();
        var entry = Entries.FirstOrDefault(e => e.UserId == userId && e.EndedAt == null)
                    ?? throw new ApiException("TIMER_NOT_STARTED", "Початок відліку часу не знайдено. Спершу натисніть «Почати».");
        entry.EndedAt = DateTime.Now;
        entry.Minutes = (int)Math.Round((entry.EndedAt.Value - entry.StartedAt).TotalMinutes);
        return ToInfo(entry);
    }

    public static int SendNotification(string recipient, string text)
    {
        var senderId = RequireUser();
        var user = Users.FirstOrDefault(u => u.Login.Equals(recipient, StringComparison.OrdinalIgnoreCase))
                   ?? throw new ApiException("USER_NOT_FOUND", "Одержувача з таким логіном не знайдено.");
        var n = new MockNotification { Id = NotificationList.Max(x => x.Id) + 1, SenderId = senderId, RecipientId = user.Id, Text = text, CreatedAt = DateTime.Now };
        NotificationList.Add(n);
        return n.Id;
    }

    public static int SendSchedule(string employee, string date, string start, string end, string note)
    {
        var senderId = RequireUser();
        if (!DateTime.TryParseExact(date, new[] { "yyyy-MM-dd", "dd.MM.yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new ApiException("VALIDATION", "Дата має формат РРРР-ММ-ДД або ДД.ММ.РРРР.");
        if (day.Date < DateTime.Today)
            throw new ApiException("VALIDATION", "Дата графіка не може бути в минулому.");
        if (!TimeSpan.TryParseExact(start, @"hh\:mm", CultureInfo.InvariantCulture, out var from) ||
            !TimeSpan.TryParseExact(end, @"hh\:mm", CultureInfo.InvariantCulture, out var to))
            throw new ApiException("VALIDATION", "Час має формат ГГ:ХХ (наприклад, 09:00).");
        if (to <= from)
            throw new ApiException("VALIDATION", "Час завершення має бути пізніше за час початку.");
        if ((to - from).TotalHours > 12)
            throw new ApiException("VALIDATION", "Робочий день не може тривати більше 12 годин.");
        var user = Users.FirstOrDefault(u => u.Login.Equals(employee, StringComparison.OrdinalIgnoreCase))
                   ?? throw new ApiException("USER_NOT_FOUND", "Працівника з таким логіном не знайдено.");
        var s = new MockSchedule { Id = ScheduleList.Max(x => x.Id) + 1, SenderId = senderId, EmployeeId = user.Id, WorkDate = day.Date, Start = start, End = end, Note = note, CreatedAt = DateTime.Now };
        ScheduleList.Add(s);
        return s.Id;
    }

    public static List<NotificationInfo> Notifications()
    {
        var userId = RequireUser();
        var rows = NotificationList.Where(n => n.RecipientId == userId).OrderByDescending(n => n.CreatedAt).ToList();
        if (rows.Count == 0) throw new ApiException("NOT_FOUND", "Сповіщень не знайдено.");
        return rows.Select(n => new NotificationInfo { Id = n.Id, Sender = LoginOf(n.SenderId), Text = n.Text, CreatedAt = Fmt(n.CreatedAt) }).ToList();
    }

    public static List<ScheduleInfo> Schedules()
    {
        var userId = RequireUser();
        var rows = ScheduleList.Where(s => s.EmployeeId == userId).OrderByDescending(s => s.WorkDate).ToList();
        if (rows.Count == 0) throw new ApiException("NOT_FOUND", "Графіків не знайдено.");
        return rows.Select(s => new ScheduleInfo
        {
            Id = s.Id,
            Sender = LoginOf(s.SenderId),
            WorkDate = s.WorkDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            StartTime = s.Start,
            EndTime = s.End,
            Hours = (TimeSpan.ParseExact(s.End, @"hh\:mm", CultureInfo.InvariantCulture) - TimeSpan.ParseExact(s.Start, @"hh\:mm", CultureInfo.InvariantCulture))
                .TotalHours.ToString("0.#", CultureInfo.InvariantCulture),
            Note = s.Note,
            CreatedAt = Fmt(s.CreatedAt)
        }).ToList();
    }

    /// <summary>Формула: сума хвилин за 30 днів порівнюється з нормою 160 год; у списку – ті, хто норму виконав.</summary>
    public static List<SuccessfulInfo> Successful()
    {
        RequireUser();
        var from = DateTime.Now.AddDays(-PeriodDays);
        var rows = Entries.Where(e => e.EndedAt != null && e.StartedAt >= from).ToList();
        if (rows.Count == 0) throw new ApiException("NOT_FOUND", "Даних про відпрацьований час не знайдено.");
        const double norm = NormHours * 60.0;
        return rows.GroupBy(e => e.UserId)
            .Select(g => new { UserId = g.Key, Minutes = g.Sum(x => x.Minutes) })
            .Where(x => x.Minutes >= norm)
            .OrderByDescending(x => x.Minutes).ThenBy(x => LoginOf(x.UserId))
            .Select((x, i) => new SuccessfulInfo
            {
                Place = i + 1,
                Login = LoginOf(x.UserId),
                WorkedHours = (x.Minutes / 60.0).ToString("0.0", CultureInfo.InvariantCulture),
                NormPercent = (int)Math.Round(x.Minutes / norm * 100)
            }).ToList();
    }

    private static TimerInfo ToInfo(MockEntry e) => new()
    {
        EntryId = e.Id,
        StartedAt = e.StartedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        EndedAt = e.EndedAt?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        WorkedMinutes = e.Minutes
    };

    private static string LoginOf(int userId) => Users.First(u => u.Id == userId).Login;

    private static string Fmt(DateTime d) => d.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    private static DateTime Parse(string s) => DateTime.Parse(s, CultureInfo.InvariantCulture);
}
