using System.Security.Cryptography;

namespace lab3_10.api.Services;

/// <summary>PBKDF2-SHA256. Формат: pbkdf2$ітерацій$сіль(base64)$хеш(base64).</summary>
public class PasswordHasher
{
    // Кількість ітерацій PBKDF2 (уповільнює перебір паролів), розмір випадкової солі (16 байт) та довжина хешу (32 байти)
    private const int Iterations = 100_000;
    private const int SaltSize = 16;
    private const int HashSize = 32;

    // Генерує унікальну сіль для кожного пароля та обчислює PBKDF2-SHA256 хеш у текстовому форматі з метаданими
    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return $"pbkdf2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    // Перевіряє введений пароль проти збереженого в БД рядка без вразливості до timing-атак
    public bool Verify(string password, string stored)
    {
        // Розбираємо збережений рядок на 4 частини: префікс, ітерації, сіль і хеш
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2" || !int.TryParse(parts[1], out var iterations)) return false;
        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            // Повторно обчислюємо хеш із тією самою сіллю, кількістю ітерацій та довжиною ключа
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
            // FixedTimeEquals порівнює масиви за фіксований час, щоб не дати визначити правильні байти за часом відповіді
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            // Якщо сіль або хеш у рядку мають пошкоджений Base64 — пароль вважається непідтвердженим
            return false;
        }
    }
}