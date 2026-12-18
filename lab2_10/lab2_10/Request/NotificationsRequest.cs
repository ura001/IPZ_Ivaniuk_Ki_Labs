using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Перегляд сповіщень та графіків» – сповіщення (лаб. 2 – мок).</summary>
public static class NotificationsRequest
{
    public static Task<List<NotificationInfo>> Send() =>
        MockServer.Run(() => MockServer.Notifications());
}
