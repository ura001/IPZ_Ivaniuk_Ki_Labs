using System.Globalization;
using lab4_10.Server.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api.Services;

// DTO рядка рейтингу успішних працівників для передачі клієнту
public record SuccessfulDto(int Place, string Login, string WorkedHours, int NormPercent);

/// <summary>Список успішних працівників: за останні 30 днів відпрацьовано не менше норми (160 годин).</summary>
public class SuccessService
{
    // Аналізований період у днях (останні 30 днів)
    public const int PeriodDays = 30;

    // Норма відпрацьованого часу за період у годинах (160 годин)
    public const int NormHours = 160;

    // Контекст БД для зчитування записів робочого часу та даних користувачів
    private readonly AppDbContext _db;

    // Отримуємо контекст БД через Dependency Injection
    public SuccessService(AppDbContext db)
    {
        _db = db;
    }

    // Формує відсортований список працівників, які виконали або перевиконали норму за останні 30 днів
    public async Task<List<SuccessfulDto>> ListAsync(CancellationToken ct)
    {
        // Визначаємо нижню межу періоду: поточний момент мінус 30 днів
        var from = DateTime.Now.AddDays(-PeriodDays);

        // Завантажуємо завершені інтервали (EndedAt != null) за останні 30 днів без трекінгу змін (AsNoTracking)
        var rows = await _db.TimeEntries.AsNoTracking()
            .Where(t => t.EndedAt != null && t.StartedAt >= from)
            .Select(t => new { t.UserId, t.WorkedMinutes, t.User.Login }).ToListAsync(ct);

        // Якщо за період немає жодного завершеного запису — кидаємо контрольовану помилку NOT_FOUND
        if (rows.Count == 0)
            throw new AppException("NOT_FOUND", "Даних про відпрацьований час не знайдено.");

        // формула: сума хвилин за період / норма (160 год = 9600 хв) → відсоток виконання норми
        var norm = NormHours * 60.0;

        // Групуємо записи по користувачу, підсумовуємо хвилини, фільтруємо тих, хто виконав норму (>= 9600 хв),
        // сортуємо за спаданням відпрацьованих хвилин (при рівності — за логіном) і формуємо рейтинг із місцем
        return rows.GroupBy(r => new { r.UserId, r.Login })
            .Select(g => new { g.Key.Login, Minutes = g.Sum(x => x.WorkedMinutes ?? 0) })
            .Where(x => x.Minutes >= norm)
            .OrderByDescending(x => x.Minutes).ThenBy(x => x.Login)
            .Select((x, i) => new SuccessfulDto(i + 1, x.Login,
                (x.Minutes / 60.0).ToString("0.0", CultureInfo.InvariantCulture), (int)Math.Round(x.Minutes / norm * 100)))
            .ToList();
    }
}