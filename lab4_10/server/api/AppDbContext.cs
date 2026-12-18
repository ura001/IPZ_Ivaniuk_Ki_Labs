using lab4_10.Server.api.Models;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api;

// Контекст Entity Framework Core, який описує таблиці, індекси та зв'язки між сутностями в БД
public class AppDbContext : DbContext
{
    // Передаємо параметри підключення (наприклад, рядок підключення до SQLite) у базовий DbContext
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Таблиця користувачів/працівників
    public DbSet<User> Users => Set<User>();

    // Таблиця активних і завершених сесій із токенами
    public DbSet<Session> Sessions => Set<Session>();

    // Таблиця записів робочого часу (старт, завершення та відпрацьовані хвилини)
    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    // Таблиця сповіщень між користувачами
    public DbSet<Notification> Notifications => Set<Notification>();

    // Таблиця робочих графіків працівників
    public DbSet<Schedule> Schedules => Set<Schedule>();

    // Конфігуруємо обмеження унікальності, фільтровані індекси та поведінку зовнішніх ключів
    protected override void OnModelCreating(ModelBuilder b)
    {
        // Логін кожного користувача має бути унікальним на рівні БД
        b.Entity<User>(e => e.HasIndex(u => u.Login).IsUnique());

        // Токен кожної сесії має бути унікальним
        b.Entity<Session>(e => e.HasIndex(s => s.Token).IsUnique());

        // не більше одного запущеного таймера на працівника
        // Частковий (фільтрований) унікальний індекс: у таблиці TimeEntries може бути лише один рядок
        // для конкретного UserId, у якого EndedAt IS NULL (тобто таймер ще не зупинено)
        b.Entity<TimeEntry>(e => e.HasIndex(t => t.UserId).HasFilter("\"EndedAt\" IS NULL").IsUnique());

        // Зв'язки для Notification: два зовнішні ключі на одну таблицю Users (Sender і Recipient).
        // DeleteBehavior.Restrict забороняє випадково видалити користувача, якщо за ним є сповіщення
        b.Entity<Notification>(e =>
        {
            e.HasOne(n => n.Sender).WithMany().HasForeignKey(n => n.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(n => n.Recipient).WithMany().HasForeignKey(n => n.RecipientId).OnDelete(DeleteBehavior.Restrict);
        });

        // Зв'язки для Schedule: два зовнішні ключі на таблицю Users (Sender — хто надіслав, Employee — кому призначено).
        // DeleteBehavior.Restrict захищає історичні записи графіків від каскадного видалення
        b.Entity<Schedule>(e =>
        {
            e.HasOne(s => s.Sender).WithMany().HasForeignKey(s => s.SenderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(s => s.Employee).WithMany().HasForeignKey(s => s.EmployeeId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}