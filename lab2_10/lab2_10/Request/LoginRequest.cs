using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Авторизація» (лаб. 2 – мок).</summary>
public static class LoginRequest
{
    public static Task<LoginInfo> Send(string login, string password) =>
        MockServer.Run(() => MockServer.Login(login, password));
}
