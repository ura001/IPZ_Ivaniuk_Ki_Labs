using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Список успішних працівників» (лаб. 2 – мок).</summary>
public static class SuccessfulRequest
{
    public static Task<List<SuccessfulInfo>> Send() =>
        MockServer.Run(() => MockServer.Successful());
}
