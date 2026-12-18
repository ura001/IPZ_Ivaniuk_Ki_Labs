using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Система контролю часу» – кінець відліку: команда stoptimer.</summary>
public static class StopTimerRequest
{
    public static async Task<TimerInfo> Send()
    {
        var data = await NetworkClient.SendAsync(new { command = "stoptimer", token = AppSession.Token });
        return NetworkClient.Read<TimerInfo>(data);
    }
}
