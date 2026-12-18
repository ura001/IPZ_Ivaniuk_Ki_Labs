using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Перегляд сповіщень та графіків» – графіки (лаб. 2 – мок).</summary>
public static class SchedulesRequest
{
    public static Task<List<ScheduleInfo>> Send() =>
        MockServer.Run(() => MockServer.Schedules());
}
