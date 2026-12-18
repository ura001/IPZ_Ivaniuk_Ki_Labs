namespace lab3_10.api.Models;

/// <summary>Робочий графік працівника на день (час початку й кінця у форматі ГГ:ХХ).</summary>
public class Schedule
{
    // Первинний ключ запису робочого графіка в таблиці Schedules
    public int Id { get; set; }

    // Зовнішній ключ — ідентифікатор користувача, який сформував і надіслав графік
    public int SenderId { get; set; }

    // Зовнішній ключ — ідентифікатор працівника, якому призначено цей робочий графік
    public int EmployeeId { get; set; }

    // Дата робочого дня, на який призначається графік
    public DateTime WorkDate { get; set; }

    // Час початку робочої зміни у форматі "ГГ:ХХ" (наприклад, "09:00")
    public string StartTime { get; set; } = "";

    // Час завершення робочої зміни у форматі "ГГ:ХХ" (наприклад, "17:00")
    public string EndTime { get; set; } = "";

    // Додаткова примітка або коментар до робочого дня
    public string Note { get; set; } = "";

    // Дата й час створення запису графіка в системі
    public DateTime CreatedAt { get; set; }

    // Навігаційна властивість до відправника графіка (зв'язок налаштовано через SenderId у AppDbContext)
    public User Sender { get; set; } = null!;

    // Навігаційна властивість до працівника (зв'язок налаштовано через EmployeeId у AppDbContext)
    public User Employee { get; set; } = null!;
}