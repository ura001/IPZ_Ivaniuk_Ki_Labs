namespace lab4_10.Server.api.Protocol;

/// <summary>Очікувана (бізнес/валідаційна) помилка: код + повідомлення українською, яке побачить користувач.</summary>
public class AppException : Exception
{
    // Машиночитаний код помилки (наприклад, VALIDATION, UNAUTHORIZED, TIMER_RUNNING), за яким клієнт може розпізнати сценарій
    public string Code { get; }

    // Створюємо виняток із кодом помилки та зрозумілим повідомленням для користувача (передається в base(message))
    public AppException(string code, string message) : base(message)
    {
        Code = code;
    }
}