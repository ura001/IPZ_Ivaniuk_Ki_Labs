using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Система контролю часу» – початок відліку: команда starttimer.</summary>
public static class StartTimerRequest
{
    public static async Task<TimerInfo> Send()
    {
        var data = await NetworkClient.SendAsync(new { command = "starttimer", token = AppSession.Token });
        return NetworkClient.Read<TimerInfo>(data);
    }
}
