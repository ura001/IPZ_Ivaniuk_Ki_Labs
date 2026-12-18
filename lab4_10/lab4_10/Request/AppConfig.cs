namespace lab4_10.Request;

/// <summary>Адреса й таймаут сервера. Можна змінити змінними середовища LIB_SERVER_HOST, LIB_SERVER_PORT, LIB_TIMEOUT_MS.</summary>
public static class AppConfig
{
    public static string Host => Environment.GetEnvironmentVariable("LIB_SERVER_HOST") is { Length: > 0 } h ? h : "127.0.0.1";

    public static int Port => int.TryParse(Environment.GetEnvironmentVariable("LIB_SERVER_PORT"), out var p) ? p : 5055;

    public static int TimeoutMs => int.TryParse(Environment.GetEnvironmentVariable("LIB_TIMEOUT_MS"), out var t) ? t : 5000;
}
