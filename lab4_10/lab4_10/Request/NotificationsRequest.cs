using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Перегляд сповіщень та графіків» – сповіщення: команда notifications.</summary>
public static class NotificationsRequest
{
    public static async Task<List<NotificationInfo>> Send()
    {
        var data = await NetworkClient.SendAsync(new { command = "notifications", token = AppSession.Token });
        return NetworkClient.Read<List<NotificationInfo>>(data);
    }
}
