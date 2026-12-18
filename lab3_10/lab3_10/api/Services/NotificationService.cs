using System.Globalization;
using lab3_10.api.Models;
using lab3_10.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api.Services;

// DTO-об'єкт сповіщення для передачі клієнту в JSON-відповіді
public record NotificationDto(int Id, string Sender, string Text, string CreatedAt);

/// <summary>Система сповіщень: надсилання сповіщення обраному працівнику та перегляд власних сповіщень.</summary>
public class NotificationService
{
    private readonly AppDbContext _db;

    // Отримуємо DbContext поточного запиту через DI
    public NotificationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Запис сповіщення, відправника й часу; вибір одержувача за логіном.</summary>
    public async Task<int> SendAsync(int senderId, string recipientLogin, string text, CancellationToken ct)
    {
        // Приводимо логін одержувача до нижнього регістру та шукаємо відповідного користувача в БД
        var login = recipientLogin.ToLowerInvariant();
        var recipient = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == login, ct);
        if (recipient == null)
            throw new AppException("USER_NOT_FOUND", "Одержувача з таким логіном не знайдено.");

        // Створюємо сповіщення із зазначенням відправника (з авторизованої сесії), одержувача, тексту та часу створення
        var n = new Notification { SenderId = senderId, RecipientId = recipient.Id, Text = text, CreatedAt = DateTime.Now };
        _db.Notifications.Add(n);
        await _db.SaveChangesAsync(ct);
        return n.Id;
    }

    /// <summary>Сповіщення, адресовані користувачеві (нові першими). Якщо їх немає – NOT_FOUND.</summary>
    public async Task<List<NotificationDto>> ListAsync(int userId, CancellationToken ct)
    {
        // Вибираємо сповіщення, де поточний користувач є одержувачем, підвантажуємо логін відправника та сортуємо за спаданням дати
        var rows = await _db.Notifications.AsNoTracking().Include(n => n.Sender)
            .Where(n => n.RecipientId == userId).OrderByDescending(n => n.CreatedAt).ToListAsync(ct);
        if (rows.Count == 0)
            throw new AppException("NOT_FOUND", "Сповіщень не знайдено.");

        // Формуємо список DTO із форматованою датою й часом створення
        return rows.Select(n => new NotificationDto(n.Id, n.Sender.Login, n.Text,
            n.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))).ToList();
    }
}