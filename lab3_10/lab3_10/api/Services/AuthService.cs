using System.Security.Cryptography;
using System.Text.RegularExpressions;
using lab3_10.api.Models;
using lab3_10.api.Protocol;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api.Services;

// Результат успішного входу: ідентифікатор і логін користувача, згенерований токен та час його завершення
public record LoginResult(int UserId, string Login, string Token, DateTime ExpiresAt);

public class AuthService
{
    // Тривалість життя сесії після входу (8 годин)
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    // Допустимий формат логіна: від 3 до 32 символів (латиниця, цифри, '_', '-', '.')
    private static readonly Regex LoginRegex = new(@"^[A-Za-z0-9_.\-]{3,32}$", RegexOptions.Compiled);
    // Набір дозволених спеціальних символів для перевірки складності пароля
    private const string SpecialChars = "!@#$%^&*()-_=+[]{}|;:'\",.<>?/";

    private readonly AppDbContext _db;
    private readonly PasswordHasher _hasher;

    // Отримуємо DbContext поточного запиту та хешер паролів через DI
    public AuthService(AppDbContext db, PasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    /// <summary>Реєстрація нового користувача (валідація → перевірка дубліката → запис хеша).</summary>
    public async Task<int> RegisterAsync(string login, string password, CancellationToken ct)
    {
        // Перевіряємо формат логіна та вимоги до складності пароля
        if (!LoginRegex.IsMatch(login))
            throw new AppException("VALIDATION", "Логін має містити 3–32 символи: латинські літери, цифри, '_', '-' або '.'.");
        ValidatePassword(password);

        // Перевіряємо, чи користувач із таким логіном (без урахування регістру) ще не зареєстрований
        var loginLower = login.ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Login.ToLower() == loginLower, ct))
            throw new AppException("CONFLICT", "Користувач з таким логіном уже існує.");

        // Хешуємо пароль через PBKDF2 і зберігаємо нового користувача в таблиці Users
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
            // Гонка: інший клієнт встиг зареєструвати той самий логін між перевіркою та збереженням,
            // і спрацювало унікальне обмеження індексу в БД
            throw new AppException("CONFLICT", "Користувач з таким логіном вже існує.");
        }

        return user.Id;
    }

    /// <summary>Вхід: перевірка наявності користувача → верифікація пароля → створення сесії.</summary>
    public async Task<LoginResult> LoginAsync(string login, string password, CancellationToken ct)
    {
        // Шукаємо користувача за логіном без урахування регістру
        var loginLower = login.ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Login.ToLower() == loginLower, ct);
        if (user == null)
            throw new AppException("USER_NOT_FOUND", "Користувача з таким логіном не знайдено.");

        // Перевіряємо пароль проти збереженого PBKDF2-хешу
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
        // Підтягуємо сесію разом із пов'язаним користувачем і перевіряємо, що вона існує, не закрита та не прострочена
        var s = await _db.Sessions.Include(x => x.User).FirstOrDefaultAsync(x => x.Token == token, ct);
        if (s == null || s.ClosedAt != null || s.ExpiresAt <= DateTime.Now)
            throw new AppException("UNAUTHORIZED", "Сесія не активна або завершилась. Увійдіть у систему знову.");
        return s;
    }

    /// <summary>Вихід: перевірка сесії → закриття сесії в БД.</summary>
    public async Task LogoutAsync(string token, CancellationToken ct)
    {
        // Перевіряємо, що токен належить активній сесії, і фіксуємо час її закриття (ClosedAt)
        var s = await RequireSessionAsync(token, ct);
        s.ClosedAt = DateTime.Now;
        await _db.SaveChangesAsync(ct);
    }

    // Комплексна перевірка надійності пароля: довжина та наявність усіх обов'язкових типів символів
    private static void ValidatePassword(string password)
    {
        if (password.Length < 8) throw new AppException("VALIDATION", "Пароль має бути не коротшим за 8 символів.");
        if (!password.Any(char.IsUpper)) throw new AppException("VALIDATION", "Пароль має містити хоча б одну велику літеру.");
        if (!password.Any(char.IsLower)) throw new AppException("VALIDATION", "Пароль має містити хоча б одну малу літеру.");
        if (!password.Any(char.IsDigit)) throw new AppException("VALIDATION", "Пароль має містити хоча б одну цифру.");
        if (!password.Any(c => SpecialChars.Contains(c))) throw new AppException("VALIDATION", "Пароль має містити хоча б один спеціальний символ.");
    }

    // Перетворює випадкові байти у URL-безпечний рядок Base64 без символів '=' наприкінці
    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}