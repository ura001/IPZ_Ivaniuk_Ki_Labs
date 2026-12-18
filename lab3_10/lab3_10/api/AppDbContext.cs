using lab3_10.api.Models;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api;

/// <summary>
/// Контекст бази даних Entity Framework Core для роботи з таблицями системи обліку робочого часу (SQLite).
/// </summary>
public class AppDbContext : DbContext
{
    // Приймає параметри підключення (зокрема рядок підключення до SQLite), налаштовані в Program.cs
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Таблиці бази даних (DbSet відповідають сутностям у папці Models)
    public DbSet<User> Users => Set<User>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Schedule> Schedules => Set<Schedule>();

    // Налаштовуємо індекси, обмеження унікальності та зв'язки між таблицями
    protected override void OnModelCreating(ModelBuilder b)
    {
        // Логін користувача та токен сесії мають бути унікальними в межах таблиць
        b.Entity<User>(e => e.HasIndex(u => u.Login).IsUnique());
        b.Entity<Session>(e => e.HasIndex(s => s.Token).IsUnique());

        // Частковий унікальний індекс: не більше одного запущеного таймера (де EndedAt ще не заповнений) на одного працівника
        b.Entity<TimeEntry>(e => e.HasIndex(t => t.UserId).HasFilter("\"EndedAt\" IS NULL").IsUnique());

        // Зовнішні ключі для сповіщень: Restrict забороняє каскадне видалення користувача, якщо на нього посилаються сповіщення
        b.Entity<Notification>(e =>
        {
            e.HasOne(n => n.Sender).WithMany().HasForeignKey(n => n.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(n => n.Recipient).WithMany().HasForeignKey(n => n.RecipientId).OnDelete(DeleteBehavior.Restrict);
        });

        // Зовнішні ключі для графіків: окремі посилання на відправника (Sender) і працівника (Employee) з Restrict
        b.Entity<Schedule>(e =>
        {
            e.HasOne(s => s.Sender).WithMany().HasForeignKey(s => s.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.Employee).WithMany().HasForeignKey(s => s.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}