namespace lab3_10.api.Models;

// Сутність користувача/працівника в базі даних (таблиця Users)
public class User
{
    // Первинний ключ запису в БД
    public int Id { get; set; }

    // Унікальний логін працівника (унікальність гарантується індексом у AppDbContext)
    public string Login { get; set; } = "";

    // Хеш пароля у форматі PBKDF2-SHA256 з сіллю (відкритий пароль у БД ніколи не зберігається)
    public string PasswordHash { get; set; } = "";

    // Дата й час створення облікового запису
    public DateTime CreatedAt { get; set; }
}