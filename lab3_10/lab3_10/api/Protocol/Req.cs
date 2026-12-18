using System.Globalization;
using System.Text.Json;

namespace lab3_10.api.Protocol;

/// <summary>Безпечне читання полів запиту: замість KeyNotFoundException – зрозуміла AppException.</summary>
public sealed class Req
{
    // Словник полів JSON-об'єкта з пошуком без урахування регістру ключів
    private readonly Dictionary<string, JsonElement> _fields = new(StringComparer.OrdinalIgnoreCase);

    // Копіює всі властивості кореневого JSON-об'єкта у словник для зручного та безпечного доступу
    public Req(JsonElement root)
    {
        foreach (var p in root.EnumerateObject()) _fields[p.Name] = p.Value;
    }

    // Обов'язкове поле "command": перевіряє наявність і нормалізує до нижнього регістру без зайвих пробілів
    public string Command
    {
        get
        {
            var c = OptString("command");
            if (string.IsNullOrWhiteSpace(c)) throw new AppException("MISSING_FIELD", "Відсутнє поле 'command'.");
            return c.Trim().ToLowerInvariant();
        }
    }

    // Необов'язкове текстове поле: повертає null, якщо ключа немає або значення null, і контролює тип даних
    public string? OptString(string name)
    {
        if (!_fields.TryGetValue(name, out var v) || v.ValueKind == JsonValueKind.Null) return null;
        if (v.ValueKind != JsonValueKind.String) throw new AppException("INVALID_FIELD", $"Поле '{name}' має бути текстом.");
        return v.GetString();
    }

    // Обов'язкове текстове поле з перевіркою на порожнє значення (якщо allowEmpty == false) та максимальну довжину
    public string String(string name, int maxLength = 200, bool allowEmpty = false)
    {
        var s = OptString(name);
        if (s == null) throw new AppException("MISSING_FIELD", $"Відсутнє поле '{name}'.");
        s = s.Trim();
        if (!allowEmpty && s.Length == 0) throw new AppException("INVALID_FIELD", $"Поле '{name}' не може бути порожнім.");
        if (s.Length > maxLength) throw new AppException("INVALID_FIELD", $"Поле '{name}' задовге (максимум {maxLength} символів).");
        return s;
    }

    // Читає ціле число як із JSON-числа, так і з числового рядка в інваріантній культурі
    public int Int(string name)
    {
        if (!_fields.TryGetValue(name, out var v) || v.ValueKind == JsonValueKind.Null)
            throw new AppException("MISSING_FIELD", $"Відсутнє поле '{name}'.");
        if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)) return n;
        if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out n)) return n;
        throw new AppException("INVALID_FIELD", $"Поле '{name}' має бути цілим числом.");
    }

    /// <summary>Число з крапкою або комою (JSON-число чи рядок).</summary>
    public double Double(string name)
    {
        if (!_fields.TryGetValue(name, out var v) || v.ValueKind == JsonValueKind.Null)
            throw new AppException("MISSING_FIELD", $"Відсутнє поле '{name}'.");
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d)) return d;
        // Нормалізуємо кому на крапку, щоб коректно парсити десяткові числа незалежно від локалі клієнта
        if (v.ValueKind == JsonValueKind.String && double.TryParse(v.GetString()!.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
        throw new AppException("INVALID_FIELD", $"Поле '{name}' має бути числом.");
    }

    /// <summary>Грошова сума з крапкою або комою (JSON-число чи рядок).</summary>
    public decimal Decimal(string name)
    {
        if (!_fields.TryGetValue(name, out var v) || v.ValueKind == JsonValueKind.Null)
            throw new AppException("MISSING_FIELD", $"Відсутнє поле '{name}'.");
        if (v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d)) return d;
        // Використовуємо decimal і замінюємо кому на крапку для точних десяткових розрахунків
        if (v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString()!.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
        throw new AppException("INVALID_FIELD", $"Поле '{name}' має бути числом.");
    }
}