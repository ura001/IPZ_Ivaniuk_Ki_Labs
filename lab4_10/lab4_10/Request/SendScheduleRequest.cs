using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Система графіків» – надсилання графіка: команда sendschedule.</summary>
public static class SendScheduleRequest
{
    public static async Task<int> Send(string employee, string date, string start, string end, string note)
    {
        var data = await NetworkClient.SendAsync(new { command = "sendschedule", token = AppSession.Token, employee = employee, date = date, start = start, end = end, note = note });
        return data.TryGetProperty("scheduleId", out var id) && id.TryGetInt32(out var n) ? n : 0;
    }
}
