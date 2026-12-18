namespace lab4_10.Server.api.Models;

/// <summary>Один робочий відрізок: натискання «Почати» і «Завершити». Поки EndedAt порожній – таймер іде.</summary>
public class TimeEntry
{
    // Первинний ключ запису робочого інтервалу в таблиці TimeEntries
    public int Id { get; set; }

    // Зовнішній ключ на користувача (User.Id), якому належить цей робочий відрізок
    public int UserId { get; set; }

    // Дата та час натискання кнопки «Почати» (старт відліку)
    public DateTime StartedAt { get; set; }

    // Дата та час натискання «Завершити» (null означає, що таймер зараз активний)
    public DateTime? EndedAt { get; set; }

    // Підрахована тривалість зміни в хвилинах після зупинки таймера (null, поки відлік не завершено)
    public int? WorkedMinutes { get; set; }

    // Навігаційна властивість до сутності User для доступу до даних працівника (наприклад, Login)
    public User User { get; set; } = null!;
}