namespace lab2_10.Request;

/// <summary>Сценарій «Вихід з системи» (лаб. 2 – мок).</summary>
public static class LogoutRequest
{
    public static Task<bool> Send() =>
        MockServer.Run(() =>
        {
            MockServer.Logout();
            return true;
        });
}
