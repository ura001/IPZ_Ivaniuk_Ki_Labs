namespace lab3_10.api.Models;

// Сутність активної або завершеної сесії користувача в базі даних (таблиця Sessions)
public class Session
{
    // Первинний ключ запису сесії
    public int Id { get; set; }

    // Зовнішній ключ — ідентифікатор користувача, для якого відкрито сесію
    public int UserId { get; set; }

    // Унікальний випадковий токен автентифікації у форматі Base64Url, який клієнт передає в запитах
    public string Token { get; set; } = "";

    // Дата й час створення сесії під час входу в систему
    public DateTime CreatedAt { get; set; }

    // Дата й час автоматичного закінчення строку дії сесії (у нас +8 годин від створення)
    public DateTime ExpiresAt { get; set; }

    // Дата й час ручного закриття сесії при виході (logout); null означає, що сесію ще не закрито
    public DateTime? ClosedAt { get; set; }

    // Навігаційна властивість до сутності User (зв'язок «багато до одного»)
    public User User { get; set; } = null!;
}