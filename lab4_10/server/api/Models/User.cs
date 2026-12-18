namespace lab4_10.Server.api.Models;

// Сутність користувача/працівника в базі даних
public class User
{
    // Первинний ключ користувача в таблиці Users
    public int Id { get; set; }

    // Унікальний логін користувача для входу та звернень (пошук/надсилання сповіщень і графіків)
    public string Login { get; set; } = "";

    // Хеш пароля у форматі PBKDF2-SHA256 (відкритий пароль у БД не зберігається)
    public string PasswordHash { get; set; } = "";

    // Дата та час реєстрації облікового запису
    public DateTime CreatedAt { get; set; }
}