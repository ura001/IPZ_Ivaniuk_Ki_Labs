using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Система графіків» – надсилання графіка (лаб. 2 – мок).</summary>
public static class SendScheduleRequest
{
    public static Task<int> Send(string employee, string date, string start, string end, string note) =>
        MockServer.Run(() => MockServer.SendSchedule(employee, date, start, end, note));
}
