using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Система сповіщень» – надсилання сповіщення (лаб. 2 – мок).</summary>
public static class SendNotificationRequest
{
    public static Task<int> Send(string recipient, string text) =>
        MockServer.Run(() => MockServer.SendNotification(recipient, text));
}
