using lab2_10.Entity;

namespace lab2_10.Request;

/// <summary>Сценарій «Система контролю часу» – кінець відліку (лаб. 2 – мок).</summary>
public static class StopTimerRequest
{
    public static Task<TimerInfo> Send() =>
        MockServer.Run(() => MockServer.StopTimer());
}
