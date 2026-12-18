namespace lab3_10.api.Models;

/// <summary>Один робочий відрізок: натискання «Почати» і «Завершити». Поки EndedAt порожній – таймер іде.</summary>
public class TimeEntry
{
    // Первинний ключ запису робочого відрізка в таблиці TimeEntries
    public int Id { get; set; }

    // Зовнішній ключ — ідентифікатор користувача/працівника, якому належить таймер
    public int UserId { get; set; }

    // Час початку робочого відрізка (натискання «Почати»)
    public DateTime StartedAt { get; set; }

    // Час завершення відрізка (null означає, що таймер ще активний)
    public DateTime? EndedAt { get; set; }

    // Підрахована тривалість відрізка у хвилинах після зупинки таймера (null, поки відлік триває)
    public int? WorkedMinutes { get; set; }

    // Навігаційна властивість до сутності User (зв'язок «багато до одного»)
    public User User { get; set; } = null!;
}