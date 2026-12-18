namespace lab2_10.Request;

/// <summary>Сценарій «Реєстрація» (лаб. 2 – мок).</summary>
public static class RegisterRequest
{
    public static Task<int> Send(string login, string password) =>
        MockServer.Run(() => MockServer.Register(login, password));
}
