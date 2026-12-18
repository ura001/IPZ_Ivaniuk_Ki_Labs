namespace lab3_10.api.Protocol;

/// <summary>Очікувана (бізнес/валідаційна) помилка: код + повідомлення українською, яке побачить користувач.</summary>
public class AppException : Exception
{
    // Машиночитаний код помилки (наприклад: VALIDATION, UNAUTHORIZED, TIMER_RUNNING), за яким клієнт може розпізнати сценарій
    public string Code { get; }

    // Передає текст помилки в базовий Exception та зберігає протокольний код помилки
    public AppException(string code, string message) : base(message)
    {
        Code = code;
    }
}