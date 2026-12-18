using System.Globalization;
using lab4_10.Server.api.Models;
using lab4_10.Server.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api.Services;

// DTO (об'єкт передачі даних) з актуальним станом робочого інтервалу для відповіді клієнту
public record TimerDto(int EntryId, string StartedAt, string? EndedAt, int WorkedMinutes);

/// <summary>Система контролю часу: початок і кінець робочого відрізка, розрахунок відпрацьованого часу.</summary>
public class TimerService
{
    // Контекст БД для роботи з таблицею TimeEntries
    private readonly AppDbContext _db;

    // Отримуємо контекст БД через Dependency Injection
    public TimerService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Початок відліку: запис до БД часу натискання кнопки.</summary>
    public async Task<TimerDto> StartAsync(int userId, CancellationToken ct)
    {
        // Перевіряємо, чи в працівника вже є незавершений запис (EndedAt == null)
        var running = await _db.TimeEntries.FirstOrDefaultAsync(t => t.UserId == userId && t.EndedAt == null, ct);
        if (running != null)
            throw new AppException("TIMER_RUNNING", $"Таймер уже запущено о {running.StartedAt:HH:mm}. Спершу завершіть його.");

        // Створюємо новий запис із поточним часом старту (EndedAt залишається null)
        var entry = new TimeEntry { UserId = userId, StartedAt = DateTime.Now };
        _db.TimeEntries.Add(entry);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Захист на випадок паралельного натискання «Почати» з двох запитів одночасно:
            // спрацює унікальний фільтрований індекс по UserId де EndedAt IS NULL
            throw new AppException("TIMER_RUNNING", "Таймер уже запущено. Спершу завершіть його.");
        }

        return ToDto(entry);
    }

    /// <summary>Кінець відліку: перевірка, що початок є в БД → запис часу натискання → розрахунок → запис результату.</summary>
    public async Task<TimerDto> StopAsync(int userId, CancellationToken ct)
    {
        // Шукаємо активний незавершений інтервал працівника
        var entry = await _db.TimeEntries.FirstOrDefaultAsync(t => t.UserId == userId && t.EndedAt == null, ct);
        if (entry == null)
            throw new AppException("TIMER_NOT_STARTED", "Початок відліку часу не знайдено. Спершу натисніть «Почати».");

        // Фіксуємо час завершення та округлюємо тривалість у хвилинах
        entry.EndedAt = DateTime.Now;
        entry.WorkedMinutes = (int)Math.Round((entry.EndedAt.Value - entry.StartedAt).TotalMinutes);

        // Зберігаємо оновлений запис у БД
        await _db.SaveChangesAsync(ct);
        return ToDto(entry);
    }

    // Перетворює сутність TimeEntry у TimerDto зі стандартизованим форматуванням дат
    private static TimerDto ToDto(TimeEntry e) =>
        new(e.Id, Fmt(e.StartedAt), e.EndedAt == null ? null : Fmt(e.EndedAt.Value), e.WorkedMinutes ?? 0);

    // Форматує дату та час у єдиному інваріантному форматі "yyyy-MM-dd HH:mm:ss"
    private static string Fmt(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}