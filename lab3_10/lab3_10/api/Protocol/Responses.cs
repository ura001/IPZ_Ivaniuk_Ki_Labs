using System.Text.Encodings.Web;
using System.Text.Json;

namespace lab3_10.api.Protocol;

/// <summary>Формат відповіді: {"success":bool,"code":"...","message":"...","data":{...}}.</summary>
public static class Responses
{
    // Налаштування серіалізації JSON: веб-сумісність (camelCase для властивостей) та UnsafeRelaxedJsonEscaping,
    // щоб українські літери та спецсимволи у повідомленнях записувались читабельно, а не як \u041f...
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    // Формує стандартну JSON-відповідь про успішне виконання команди (code = "OK", success = true)
    public static string Ok(object? data = null, string message = "")
    {
        return JsonSerializer.Serialize(new { success = true, code = "OK", message, data }, Options);
    }

    // Формує стандартну JSON-відповідь про помилку із заданим кодом помилки та зрозумілим повідомленням
    public static string Fail(string code, string message)
    {
        return JsonSerializer.Serialize(new { success = false, code, message }, Options);
    }
}