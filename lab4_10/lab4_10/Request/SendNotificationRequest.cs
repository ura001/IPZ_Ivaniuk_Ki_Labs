using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Система сповіщень» – надсилання сповіщення: команда sendnotification.</summary>
public static class SendNotificationRequest
{
    public static async Task<int> Send(string recipient, string text)
    {
        var data = await NetworkClient.SendAsync(new { command = "sendnotification", token = AppSession.Token, recipient = recipient, text = text });
        return data.TryGetProperty("notificationId", out var id) && id.TryGetInt32(out var n) ? n : 0;
    }
}
