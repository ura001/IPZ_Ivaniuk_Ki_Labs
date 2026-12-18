using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Перегляд сповіщень та графіків» – графіки: команда schedules.</summary>
public static class SchedulesRequest
{
    public static async Task<List<ScheduleInfo>> Send()
    {
        var data = await NetworkClient.SendAsync(new { command = "schedules", token = AppSession.Token });
        return NetworkClient.Read<List<ScheduleInfo>>(data);
    }
}
