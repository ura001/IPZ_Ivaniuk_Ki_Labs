using System.Security.Cryptography;

namespace lab4_10.Server.api.Services;

/// <summary>PBKDF2-SHA256. Формат: pbkdf2$ітерацій$сіль(base64)$хеш(base64).</summary>
public class PasswordHasher
{
    // Кількість ітерацій PBKDF2 — ускладнює підбір паролів перебором (brute-force)
    private const int Iterations = 100_000;

    // Довжина криптографічної солі в байтах (128 біт)
    private const int SaltSize = 16;

    // Довжина похідного ключа (хешу) в байтах (256 біт)
    private const int HashSize = 32;

    // Генерує випадкову сіль та обчислює PBKDF2-SHA256 хеш пароля у форматі "pbkdf2$ітерацій$сіль$хеш"
    public string Hash(string password)
    {
        // Окремі випадкові байти солі для кожного пароля гарантують різні хеші для однакових паролів
        var salt = RandomNumberGenerator.GetBytes(SaltSize);

        // Виконуємо PBKDF2 з алгоритмом SHA-256
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);

        // Упаковуємо параметри, сіль і хеш у єдиний рядок для збереження в БД
        return $"pbkdf2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    // Перевіряє введений пароль проти збереженого в БД рядка хешу
    public bool Verify(string password, string stored)
    {
        // Розбираємо збережений рядок на 4 частини: префікс, ітерації, сіль (Base64), хеш (Base64)
        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "pbkdf2" || !int.TryParse(parts[1], out var iterations)) return false;
        try
        {
            // Відновлюємо сіль та очікуваний хеш із Base64
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);

            // Повторно обчислюємо PBKDF2-SHA256 для введеного пароля з тією ж сіллю та кількістю ітерацій
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

            // Порівнюємо масиви байтів за константний час, щоб запобігти timing-атакам
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            // Якщо збережений рядок пошкоджений або містить невалідний Base64 — перевірка не пройдена
            return false;
        }
    }
}