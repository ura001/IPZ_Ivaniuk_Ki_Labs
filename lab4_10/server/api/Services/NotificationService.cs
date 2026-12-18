using System.Globalization;
using lab4_10.Server.api.Models;
using lab4_10.Server.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api.Services;

// DTO сповіщення для передачі клієнту (з логіном відправника та відформатованою датою створення)
public record NotificationDto(int Id, string Sender, string Text, string CreatedAt);

/// <summary>Система сповіщень: надсилання сповіщення обраному працівнику та перегляд власних сповіщень.</summary>
public class NotificationService
{
    // Контекст БД для роботи з таблицями Notifications та Users
    private readonly AppDbContext _db;

    // Отримуємо контекст БД через Dependency Injection
    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Запис сповіщення, відправника й часу; вибір одержувача за логіном.</summary>
    public async Task<int> SendAsync(int senderId, string recipientLogin, string text, CancellationToken ct)
    {
        // Нормалізуємо логін одержувача та шукаємо його в таблиці користувачів
        var login = recipientLogin.ToLowerInvariant();
        var recipient = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == login, ct);
        if (recipient == null)
            throw new AppException("USER_NOT_FOUND", "Одержувача з таким логіном не знайдено.");

        // Створюємо запис сповіщення із прив'язкою до відправника (SenderId) та одержувача (RecipientId)
        var n = new Notification { SenderId = senderId, RecipientId = recipient.Id, Text = text, CreatedAt = DateTime.Now };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync(ct);
        return n.Id;
    }

    /// <summary>Сповіщення, адресовані користувачеві (нові першими). Якщо їх немає – NOT_FOUND.</summary>
    public async Task<List<NotificationDto>> ListAsync(int userId, CancellationToken ct)
    {
        // Отримуємо вхідні сповіщення користувача без трекінгу змін, підтягуємо відправника та сортуємо за новизною
        var rows = await _db.Notifications.AsNoTracking().Include(n => n.Sender)
            .Where(n => n.RecipientId == userId).OrderByDescending(n => n.CreatedAt).ToListAsync(ct);

        // Якщо вхідних сповіщень немає — повертаємо контрольовану помилку NOT_FOUND
        if (rows.Count == 0)
            throw new AppException("NOT_FOUND", "Сповіщень не знайдено.");

        // Перетворюємо сутності Notification у зручний для клієнта список NotificationDto
        return rows.Select(n => new NotificationDto(n.Id, n.Sender.Login, n.Text,
            n.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))).ToList();
    }
}