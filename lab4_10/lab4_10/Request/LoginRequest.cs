using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Авторизація»: команда login.</summary>
public static class LoginRequest
{
    public static async Task<LoginInfo> Send(string login, string password)
    {
        var data = await NetworkClient.SendAsync(new { command = "login", login = login, password = password });
        return NetworkClient.Read<LoginInfo>(data);
    }
}
