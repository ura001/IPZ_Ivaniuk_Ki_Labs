using System.Text.Json;

namespace lab4_10.Request;

/// <summary>Сценарій «Реєстрація»: команда register.</summary>
public static class RegisterRequest
{
    public static async Task<int> Send(string login, string password)
    {
        var data = await NetworkClient.SendAsync(new { command = "register", login = login, password = password });
        return data.TryGetProperty("userId", out var id) && id.TryGetInt32(out var n) ? n : 0;
    }
}
