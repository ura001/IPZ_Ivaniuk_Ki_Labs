using System.Text.Json;
using lab4_10.Entity;

namespace lab4_10.Request;

/// <summary>Сценарій «Список успішних працівників»: команда successful.</summary>
public static class SuccessfulRequest
{
    public static async Task<List<SuccessfulInfo>> Send()
    {
        var data = await NetworkClient.SendAsync(new { command = "successful", token = AppSession.Token });
        return NetworkClient.Read<List<SuccessfulInfo>>(data);
    }
}
