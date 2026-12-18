using lab3_10;
using lab3_10.api;
using lab3_10.api.Services;
using Microsoft.EntityFrameworkCore;

// Створюємо хост застосунку з конфігурацією, логуванням і DI-контейнером
var builder = Host.CreateApplicationBuilder(args);

// Визначаємо повний шлях до файлу SQLite (з конфігурації або за замовчуванням "app.db") та реєструємо DbContext
var dbPath = Path.GetFullPath(builder.Configuration["Database:Path"] ?? "app.db");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

// Реєструємо сервіси з потрібним часом життя:
// Singleton — спільні на весь час роботи застосунку (хешування паролів, диспетчер команд, TCP-сервер)
builder.Services.AddSingleton<PasswordHasher>();
// Scoped — створюються на окремий скоуп/запит, щоб коректно працювати зі своїм DbContext
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TimerService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<SuccessService>();
builder.Services.AddSingleton<CommandDispatcher>();
builder.Services.AddSingleton<TcpServer>();
// Реєструємо фоновий Worker як хост-сервіс
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Створення таблиць, якщо файлу БД ще немає, та перевірка доступності бази перед стартом сервера
var logger = host.Services.GetRequiredService<ILogger<Program>>();
try
{
    // Створюємо окремий scope, оскільки AppDbContext зареєстрований як Scoped
    using var scope = host.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    logger.LogInformation("База даних: {Path} (користувачів: {Users})", dbPath, db.Users.Count());
}
catch (Exception ex)
{
    // Якщо БД недоступна або пошкоджена — логуємо критичну помилку і завершуємо запуск із кодом 1
    logger.LogCritical(ex, "Не вдалося відкрити базу даних '{Path}': {Message}. Перевірте права доступу до папки.", dbPath, ex.Message);
    return 1;
}

// Запускаємо хост (разом із Worker і TcpServer) та повертаємо підсумковий код виходу
await host.RunAsync();
return Environment.ExitCode;