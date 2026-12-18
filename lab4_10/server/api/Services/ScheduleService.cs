using System.Globalization;
using lab4_10.Server.api.Models;
using lab4_10.Server.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api.Services;

// DTO робочого графіка для передачі клієнту (включно з розрахованою тривалістю зміни та логіном відправника)
public record ScheduleDto(int Id, string Sender, string WorkDate, string StartTime, string EndTime, string Hours, string Note, string CreatedAt);

/// <summary>Система графіків: надсилання робочого графіка працівнику та перегляд власних графіків.</summary>
public class ScheduleService
{
    // Допустимі формати дати при створенні графіка
    private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd.MM.yyyy" };

    // Контекст БД для роботи з таблицею Schedules та Users
    private readonly AppDbContext _db;

    // Отримуємо контекст БД через Dependency Injection
    public ScheduleService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Перевірка даних → пошук працівника → запис графіка, відправника й часу.</summary>
    public async Task<int> SendAsync(int senderId, string employeeLogin, string date, string start, string end, string note, CancellationToken ct)
    {
        // Перевіряємо коректність формату дати (РРРР-ММ-ДД або ДД.ММ.РРРР)
        if (!DateTime.TryParseExact(date, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new AppException("VALIDATION", "Дата має формат РРРР-ММ-ДД або ДД.ММ.РРРР.");

        // Забороняємо призначати графік на минулу дату
        if (day.Date < DateTime.Today)
            throw new AppException("VALIDATION", "Дата графіка не може бути в минулому.");

        // Перевіряємо формат часу початку і завершення зміни (ГГ:ХХ)
        if (!TimeSpan.TryParseExact(start, @"hh\:mm", CultureInfo.InvariantCulture, out var from) ||
            !TimeSpan.TryParseExact(end, @"hh\:mm", CultureInfo.InvariantCulture, out var to))
            throw new AppException("VALIDATION", "Час має формат ГГ:ХХ (наприклад, 09:00).");

        // Час завершення зміни має бути пізнішим за час початку
        if (to <= from)
            throw new AppException("VALIDATION", "Час завершення має бути пізніше за час початку.");

        // Обмежуємо максимальну тривалість робочого дня 12 годинами
        if ((to - from).TotalHours > 12)
            throw new AppException("VALIDATION", "Робочий день не може тривати більше 12 годин.");

        // Нормалізуємо логін і шукаємо працівника в базі даних
        var login = employeeLogin.ToLowerInvariant();
        var employee = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == login, ct);
        if (employee == null)
            throw new AppException("USER_NOT_FOUND", "Працівника з таким логіном не знайдено.");

        // Створюємо запис графіка із прив'язкою до відправника (SenderId) та працівника (EmployeeId)
        var s = new Schedule
        {
            SenderId = senderId,
            EmployeeId = employee.Id,
            WorkDate = day.Date,
            StartTime = start,
            EndTime = end,
            Note = note,
            CreatedAt = DateTime.Now
        };
        _db.Schedules.Add(s);
        await _db.SaveChangesAsync(ct);
        return s.Id;
    }

    /// <summary>Графіки користувача (нові дати першими). Якщо їх немає – NOT_FOUND.</summary>
    public async Task<List<ScheduleDto>> ListAsync(int userId, CancellationToken ct)
    {
        // Підтягуємо відправника (Include(s => s.Sender)) без трекінгу змін і сортуємо від новіших дат до старіших
        var rows = await _db.Schedules.AsNoTracking().Include(s => s.Sender)
            .Where(s => s.EmployeeId == userId).OrderByDescending(s => s.WorkDate).ToListAsync(ct);

        // Якщо графіків для користувача немає — повертаємо контрольовану помилку NOT_FOUND
        if (rows.Count == 0)
            throw new AppException("NOT_FOUND", "Графіків не знайдено.");

        // Обчислюємо кількість годин кожної зміни та формуємо список ScheduleDto для клієнта
        return rows.Select(s =>
        {
            var hours = TimeSpan.ParseExact(s.EndTime, @"hh\:mm", CultureInfo.InvariantCulture)
- TimeSpan.ParseExact(s.StartTime, @"hh\:mm", CultureInfo.InvariantCulture);
            return new ScheduleDto(s.Id, s.Sender.Login, s.WorkDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                s.StartTime, s.EndTime, hours.TotalHours.ToString("0.#", CultureInfo.InvariantCulture), s.Note,
                s.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }).ToList();
    }
}