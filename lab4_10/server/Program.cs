using lab4_10.Server;
using lab4_10.Server.api;
using lab4_10.Server.api.Services;
using Microsoft.EntityFrameworkCore;

// Створюємо хост застосунку з конфігурацією, логуванням та DI-контейнером
var builder = Host.CreateApplicationBuilder(args);

// Визначаємо повний шлях до SQLite-файлу БД (з конфігурації або "app.db" за замовчуванням)
var dbPath = Path.GetFullPath(builder.Configuration["Database:Path"] ?? "app.db");

// Реєструємо контекст EF Core з підключенням до SQLite
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

// Реєструємо сервіси в DI-контейнері (Scoped — на один запит/область, Singleton — на весь час життя хоста)
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<TimerService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<ScheduleService>();
builder.Services.AddScoped<SuccessService>();
builder.Services.AddSingleton<CommandDispatcher>();
builder.Services.AddSingleton<TcpServer>();
builder.Services.AddHostedService<Worker>();

// Будуємо хост із усіма зареєстрованими сервісами
var host = builder.Build();

// Створення таблиць, якщо файлу БД ще немає
var logger = host.Services.GetRequiredService<ILogger<Program>>();
try
{
    // Створюємо тимчасову DI-область (scope), щоб коректно отримати Scoped-сервіс AppDbContext
    using var scope = host.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    // Створює схему БД за моделями, якщо база ще не існує
    db.Database.EnsureCreated();

    // Логуємо шлях до БД та кількість користувачів у таблиці Users
    logger.LogInformation("База даних: {Path} (користувачів: {Users})", dbPath, db.Users.Count());
}
catch (Exception ex)
{
    // При помилці відкриття БД логуємо критичну проблему та завершуємо запуск із кодом 1
    logger.LogCritical(ex, "Не вдалося відкрити базу даних '{Path}': {Message}. Перевірте права доступу до папки.", dbPath, ex.Message);
    return 1;
}

// Запускаємо хост та фоновий Worker (TCP-сервер) до сигналу зупинки
await host.RunAsync();
return Environment.ExitCode;