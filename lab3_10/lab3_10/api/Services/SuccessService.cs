using System.Globalization;
using lab3_10.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api.Services;

// DTO-об'єкт рядка рейтингу успішних працівників для JSON-відповіді клієнту
public record SuccessfulDto(int Place, string Login, string WorkedHours, int NormPercent);

/// <summary>Список успішних працівників: за останні 30 днів відпрацьовано не менше норми (160 годин).</summary>
public class SuccessService
{
    // Період аналізу відпрацьованого часу (останні 30 днів) та місячна норма в годинах
    public const int PeriodDays = 30;
    public const int NormHours = 160;

    private readonly AppDbContext _db;

    // Отримуємо DbContext поточного запиту через DI
    public SuccessService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<SuccessfulDto>> ListAsync(CancellationToken ct)
    {
        // Визначаємо нижню межу періоду: 30 днів тому від поточного моменту
        var from = DateTime.Now.AddDays(-PeriodDays);

        // Читаємо лише завершені відрізки часу (EndedAt != null) за вибраний період без трекінгу змін у EF Core
        var rows = await _db.TimeEntries.AsNoTracking()
            .Where(t => t.EndedAt != null && t.StartedAt >= from)
            .Select(t => new { t.UserId, t.WorkedMinutes, t.User.Login }).ToListAsync(ct);

        // Якщо за останні 30 днів немає жодних завершених записів — повертаємо NOT_FOUND
        if (rows.Count == 0)
            throw new AppException("NOT_FOUND", "Даних про відпрацьований час не знайдено.");

        // Формула: сума хвилин за період / норма (160 год = 9600 хв) → відсоток виконання норми
        var norm = NormHours * 60.0;

        return rows
            // Групуємо записи за працівником (UserId + Login) і підсумовуємо відпрацьовані хвилини
            .GroupBy(r => new { r.UserId, r.Login })
            .Select(g => new { g.Key.Login, Minutes = g.Sum(x => x.WorkedMinutes ?? 0) })
            // Відбираємо лише тих, хто виконав або перевищив 100% норми (160 годин = 9600 хвилин)
            .Where(x => x.Minutes >= norm)
            // Сортуємо за спаданням відпрацьованих хвилин, а за рівності — за алфавітом логіна
            .OrderByDescending(x => x.Minutes).ThenBy(x => x.Login)
            // Формуємо підсумковий список із місцем (1..N), годинами (з одним знаком після коми) та відсотком норми
            .Select((x, i) => new SuccessfulDto(
                i + 1,
                x.Login,
                (x.Minutes / 60.0).ToString("0.0", CultureInfo.InvariantCulture),
                (int)Math.Round(x.Minutes / norm * 100)))
            .ToList();
    }
}