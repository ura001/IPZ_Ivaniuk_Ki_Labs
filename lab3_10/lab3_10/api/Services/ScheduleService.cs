using System.Globalization;
using lab3_10.api.Models;
using lab3_10.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api.Services;

// DTO-об'єкт робочого графіка для передачі клієнту в JSON-відповіді
public record ScheduleDto(int Id, string Sender, string WorkDate, string StartTime, string EndTime, string Hours, string Note, string CreatedAt);

/// <summary>Система графіків: надсилання робочого графіка працівнику та перегляд власних графіків.</summary>
public class ScheduleService
{
    // Допустимі формати дати при створенні графіка
    private static readonly string[] DateFormats = { "yyyy-MM-dd", "dd.MM.yyyy" };

    private readonly AppDbContext _db;

    // Отримуємо DbContext поточного запиту через конструктор
    public ScheduleService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Перевірка даних → пошук працівника → запис графіка, відправника й часу.</summary>
    public async Task<int> SendAsync(int senderId, string employeeLogin, string date, string start, string end, string note, CancellationToken ct)
    {
        // Перевіряємо формат дати та забороняємо призначати графік на минулу дату
        if (!DateTime.TryParseExact(date, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            throw new AppException("VALIDATION", "Дата має формат РРРР-ММ-ДД або ДД.ММ.РРРР.");
        if (day.Date < DateTime.Today)
            throw new AppException("VALIDATION", "Дата графіка не може бути в минулому.");

        // Перевіряємо формат часу початку й кінця (ГГ:ХХ), коректність інтервалу та обмеження тривалості до 12 годин
        if (!TimeSpan.TryParseExact(start, @"hh\:mm", CultureInfo.InvariantCulture, out var from) ||
            !TimeSpan.TryParseExact(end, @"hh\:mm", CultureInfo.InvariantCulture, out var to))
            throw new AppException("VALIDATION", "Час має формат ГГ:ХХ (наприклад, 09:00).");
        if (to <= from)
            throw new AppException("VALIDATION", "Час завершення має бути пізніше за час початку.");
        if ((to - from).TotalHours > 12)
            throw new AppException("VALIDATION", "Робочий день не може тривати більше 12 годин.");

        // Шукаємо працівника за логіном без урахування регістру
        var login = employeeLogin.ToLowerInvariant();
        var employee = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == login, ct);
        if (employee == null)
            throw new AppException("USER_NOT_FOUND", "Працівника з таким логіном не знайдено.");

        // Створюємо запис графіка з прив'язкою до відправника (senderId) та працівника (employee.Id)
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
        // Вибираємо графіки, призначені поточному користувачу, підтягуємо логін відправника і сортуємо за спаданням дати
        var rows = await _db.Schedules.AsNoTracking().Include(s => s.Sender)
            .Where(s => s.EmployeeId == userId).OrderByDescending(s => s.WorkDate).ToListAsync(ct);
        if (rows.Count == 0)
            throw new AppException("NOT_FOUND", "Графіків не знайдено.");

        // Формуємо DTO для кожного графіка та обчислюємо тривалість зміни в годинах
        return rows.Select(s =>
        {
            var hours = TimeSpan.ParseExact(s.EndTime, @"hh\:mm", CultureInfo.InvariantCulture)
- TimeSpan.ParseExact(s.StartTime, @"hh\:mm", CultureInfo.InvariantCulture);
            return new ScheduleDto(
                s.Id,
                s.Sender.Login,
                s.WorkDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                s.StartTime,
                s.EndTime,
                hours.TotalHours.ToString("0.#", CultureInfo.InvariantCulture),
                s.Note,
                s.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }).ToList();
    }
}