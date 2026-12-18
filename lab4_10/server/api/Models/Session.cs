namespace lab4_10.Server.api.Models;

// Сутність сесії автентифікації користувача та її життєвого циклу
public class Session
{
    // Первинний ключ сесії в таблиці Sessions
    public int Id { get; set; }

    // Зовнішній ключ на користувача (User.Id), якому видано цю сесію
    public int UserId { get; set; }

    // Унікальний криптографічно випадковий токен доступу, який клієнт передає в запитах
    public string Token { get; set; } = "";

    // Дата та час створення сесії (момент успішного входу)
    public DateTime CreatedAt { get; set; }

    // Дата та час автоматичного завершення сесії (наприклад, через 8 годин)
    public DateTime ExpiresAt { get; set; }

    // Дата та час явного закриття сесії при виході користувача (null — якщо сесію явно не закривали)
    public DateTime? ClosedAt { get; set; }

    // Навігаційна властивість до сутності User для отримання даних власника сесії
    public User User { get; set; } = null!;
}