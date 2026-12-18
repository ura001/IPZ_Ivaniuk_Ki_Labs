using System.Security.Cryptography;
using System.Text.RegularExpressions;
using lab4_10.Server.api.Models;
using lab4_10.Server.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api.Services;

// Результат успішної автентифікації: дані користувача, токен сесії та час її завершення
public record LoginResult(int UserId, string Login, string Token, DateTime ExpiresAt);

// Сервіс реєстрації, входу, перевірки сесій та виходу користувачів
public class AuthService
{
    // Час життя однієї сесії (8 годин)
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    // Допустимий формат логіна: 3–32 символи (латинські літери, цифри, '_', '-', '.')
    private static readonly Regex LoginRegex = new(@"^[A-Za-z0-9_.\-]{3,32}$", RegexOptions.Compiled);

    // Набір спецсимволів, один з яких обов'язковий у паролі
    private const string SpecialChars = "!@#$%^&*()-_=+[]{}|;:'\",.<>?/";

    // Контекст БД для роботи з таблицями Users та Sessions
    private readonly AppDbContext _db;

    // Сервіс хешування та перевірки паролів через PBKDF2-SHA256
    private readonly PasswordHasher _hasher;

    // Отримуємо залежності через Dependency Injection
    public AuthService(AppDbContext db, PasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    /// <summary>Реєстрація нового користувача (валідація → перевірка дубліката → запис хеша).</summary>
    public async Task<int> RegisterAsync(string login, string password, CancellationToken ct)
    {
        // Перевіряємо формат логіна та складність пароля
        if (!LoginRegex.IsMatch(login))
            throw new AppException("VALIDATION", "Логін має містити 3–32 символи: латинські літери, цифри, '_', '-' або '.'.");
        ValidatePassword(password);

        // Перевіряємо, чи не зайнятий логін (без урахування регістру)
        var loginLower = login.ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Login.ToLower() == loginLower, ct))
            throw new AppException("CONFLICT", "Користувач з таким логіном уже існує.");

        // Створюємо користувача та зберігаємо лише PBKDF2-хеш пароля, а не відкритий текст
        var user = new User
        {
            Login = login,
            PasswordHash = _hasher.Hash(password),
            CreatedAt = DateTime.Now
        };
        _db.Users.Add(user);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // гонка: інший клієнт встиг зареєструвати той самий логін/пошту
            // Унікальний індекс по Login у БД гарантує відсутність дублікатів навіть при паралельних запитах
            throw new AppException("CONFLICT", "Користувач з таким логіном вже існує.");
        }

        return user.Id;
    }

    /// <summary>Вхід: перевірка наявності користувача → верифікація пароля → створення сесії.</summary>
    public async Task<LoginResult> LoginAsync(string login, string password, CancellationToken ct)
    {
        // Шукаємо користувача за логіном
        var loginLower = login.ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == loginLower, ct);
        if (user == null)
            throw new AppException("USER_NOT_FOUND", "Користувача з таким логіном не знайдено.");

        // Перевіряємо пароль проти збереженого хешу
        if (!_hasher.Verify(password, user.PasswordHash))
            throw new AppException("WRONG_PASSWORD", "Невірний пароль.");

        // Генеруємо криптографічно стійкий випадковий токен (32 байти у Base64Url) і відкриваємо сесію на 8 годин
        var now = DateTime.Now;
        var session = new Session
        {
            UserId = user.Id,
            Token = Base64Url(RandomNumberGenerator.GetBytes(32)),
            CreatedAt = now,
            ExpiresAt = now + SessionLifetime
        };
        _db.Sessions.Add(session);
        await _db.SaveChangesAsync(ct);
        return new LoginResult(user.Id, user.Login, session.Token, session.ExpiresAt);
    }

    /// <summary>Повертає активну сесію або кидає UNAUTHORIZED.</summary>
    public async Task<Session> RequireSessionAsync(string token, CancellationToken ct)
    {
        // Шукаємо сесію за токеном разом із пов'язаним користувачем
        var s = await _db.Sessions.Include(x => x.User).FirstOrDefaultAsync(x => x.Token == token, ct);

        // Сесія невалідна, якщо її не існує, вона вже закрита (ClosedAt != null) або вийшов термін дії
        if (s == null || s.ClosedAt != null || s.ExpiresAt <= DateTime.Now)
            throw new AppException("UNAUTHORIZED", "Сесія не активна або завершилась. Увійдіть у систему знову.");
        return s;
    }

    /// <summary>Вихід: перевірка сесії → закриття сесії в БД.</summary>
    public async Task LogoutAsync(string token, CancellationToken ct)
    {
        // Перевіряємо, що токен належить активній сесії, і фіксуємо час її закриття
        var s = await RequireSessionAsync(token, ct);
        s.ClosedAt = DateTime.Now;
        await _db.SaveChangesAsync(ct);
    }

    // Перевіряє політику складності пароля: довжина, регістр, цифра та спецсимвол
    private static void ValidatePassword(string password)
    {
        if (password.Length < 8) throw new AppException("VALIDATION", "Пароль має бути не коротшим за 8 символів.");
        if (!password.Any(char.IsUpper)) throw new AppException("VALIDATION", "Пароль має містити хоча б одну велику літеру.");
        if (!password.Any(char.IsLower)) throw new AppException("VALIDATION", "Пароль має містити хоча б одну малу літеру.");
        if (!password.Any(char.IsDigit)) throw new AppException("VALIDATION", "Пароль має містити хоча б одну цифру.");
        if (!password.Any(c => SpecialChars.Contains(c))) throw new AppException("VALIDATION", "Пароль має містити хоча б один спеціальний символ.");
    }

    // Перетворює випадкові байти у URL-безпечний Base64-рядок без символів '='
    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}