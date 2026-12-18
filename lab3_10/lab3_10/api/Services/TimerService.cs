using System.Globalization;
using lab3_10.api.Models;
using lab3_10.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api.Services;

// DTO-об'єкт для передачі стану робочого відрізка клієнту в JSON-відповіді
public record TimerDto(int EntryId, string StartedAt, string? EndedAt, int WorkedMinutes);

/// <summary>Система контролю часу: початок і кінець робочого відрізка, розрахунок відпрацьованого часу.</summary>
public class TimerService
{
    private readonly AppDbContext _db;

    // Отримуємо DbContext поточного запиту через конструктор
    public TimerService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Початок відліку: запис до БД часу натискання кнопки.</summary>
    public async Task<TimerDto> StartAsync(int userId, CancellationToken ct)
    {
        // Перевіряємо, чи в користувача вже немає незавершеного запису (EndedAt == null)
        var running = await _db.TimeEntries.FirstOrDefaultAsync(t => t.UserId == userId && t.EndedAt == null, ct);
        if (running != null)
            throw new AppException("TIMER_RUNNING", $"Таймер уже запущено о {running.StartedAt:HH:mm}. Спершу завершіть його.");

        // Створюємо новий робочий відрізок із поточним часом початку
        var entry = new TimeEntry { UserId = userId, StartedAt = DateTime.Now };
        _db.TimeEntries.Add(entry);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // Захист від стану гонки (race condition): спрацьовує, якщо паралельний запит уже створив активний таймер
            // і БД відхилила вставку через унікальний частковий індекс на (UserId) де EndedAt IS NULL
            throw new AppException("TIMER_RUNNING", "Таймер уже запущено. Спершу завершіть його.");
        }

        return ToDto(entry);
    }

    /// <summary>Кінець відліку: перевірка, що початок є в БД → запис часу натискання → розрахунок → запис результату.</summary>
    public async Task<TimerDto> StopAsync(int userId, CancellationToken ct)
    {
        // Шукаємо активний (незавершений) відрізок часу для користувача
        var entry = await _db.TimeEntries.FirstOrDefaultAsync(t => t.UserId == userId && t.EndedAt == null, ct);
        if (entry == null)
            throw new AppException("TIMER_NOT_STARTED", "Початок відліку часу не знайдено. Спершу натисніть «Почати».");

        // Фіксуємо час завершення та обчислюємо тривалість у хвилинах (округлену до цілого)
        entry.EndedAt = DateTime.Now;
        entry.WorkedMinutes = (int)Math.Round((entry.EndedAt.Value - entry.StartedAt).TotalMinutes);
        await _db.SaveChangesAsync(ct);
        return ToDto(entry);
    }

    // Перетворює сутність БД TimeEntry на зручний для серіалізації TimerDto
    private static TimerDto ToDto(TimeEntry e) =>
        new(e.Id, Fmt(e.StartedAt), e.EndedAt == null ? null : Fmt(e.EndedAt.Value), e.WorkedMinutes ?? 0);

    // Форматує дату й час у єдиному інваріантному форматі "yyyy-MM-dd HH:mm:ss"
    private static string Fmt(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}