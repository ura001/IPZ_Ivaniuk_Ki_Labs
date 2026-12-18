using System.Text.Encodings.Web;
using System.Text.Json;

namespace lab4_10.Server.api.Protocol;

/// <summary>Формат відповіді: {"success":bool,"code":"...","message":"...","data":{...}}.</summary>
public static class Responses
{
    // Налаштування JSON-серіалізації: веб-правила (camelCase) та розслаблене екранування,
    // щоб кирилиця в повідомленнях і даних записувалася читабельно без \uXXXX послідовностей
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Формує стандартну JSON-відповідь про успішне виконання команди
    public static string Ok(object? data = null, string message = "")
    {
        return JsonSerializer.Serialize(new { success = true, code = "OK", message, data }, Options);
    }

    // Формує стандартну JSON-відповідь про помилку з кодом (наприклад, UNAUTHORIZED, VALIDATION) та текстом
    public static string Fail(string code, string message)
    {
        return JsonSerializer.Serialize(new { success = false, code, message }, Options);
    }
}