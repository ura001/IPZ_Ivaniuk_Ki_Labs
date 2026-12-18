namespace lab4_10.Server.api.Models;

/// <summary>Робочий графік працівника на день (час початку й кінця у форматі ГГ:ХХ).</summary>
public class Schedule
{
    // Первинний ключ запису робочого графіка в таблиці Schedules
    public int Id { get; set; }

    // Зовнішній ключ на користувача (User.Id), який сформував і надіслав графік
    public int SenderId { get; set; }

    // Зовнішній ключ на користувача-працівника (User.Id), якому призначено робочий графік
    public int EmployeeId { get; set; }

    // Робоча дата, на яку призначено зміну (зберігається як дата без актуального часу доби)
    public DateTime WorkDate { get; set; }

    // Час початку робочої зміни у форматі "ГГ:ХХ" (наприклад, "09:00")
    public string StartTime { get; set; } = "";

    // Час завершення робочої зміни у форматі "ГГ:ХХ" (наприклад, "18:00")
    public string EndTime { get; set; } = "";

    // Додаткова примітка або коментар до робочого графіка (може бути порожнім рядком)
    public string Note { get; set; } = "";

    // Дата та час створення запису графіка в системі
    public DateTime CreatedAt { get; set; }

    // Навігаційна властивість до сутності User — автор/відправник графіка
    public User Sender { get; set; } = null!;

    // Навігаційна властивість до сутності User — працівник, для якого створено графік
    public User Employee { get; set; } = null!;
}