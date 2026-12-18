using System.Diagnostics;
using System.Text.Json;
using lab4_10.Server.api.Protocol;
using lab4_10.Server.api.Services;
using Microsoft.EntityFrameworkCore;

namespace lab4_10.Server.api;

/// <summary>Розбирає JSON-запит, викликає потрібний сервіс і завжди повертає JSON-відповідь.</summary>
public class CommandDispatcher
{
    // Логер для фіксації часу виконання команд, помилок валідації та збоїв БД/сервера
    private readonly ILogger<CommandDispatcher> _logger;

    // Отримуємо логер через Dependency Injection
    public CommandDispatcher(ILogger<CommandDispatcher> logger)
    {
        _logger = logger;
    }

    // Головний метод обробки вхідного JSON-рядка: парсинг, виклик команди й перетворення винятків у відповідь
    public async Task<string> HandleAsync(string json, IServiceProvider services, CancellationToken ct)
    {
        // Засікаємо час виконання запиту для діагностики та логів
        var sw = Stopwatch.StartNew();
        string command = "?";
        try
        {
            // Перевіряємо, що рядок запиту не порожній
            if (string.IsNullOrWhiteSpace(json))
                throw new AppException("BAD_JSON", "Порожній запит: очікується JSON-об'єкт.");

            // Парсимо JSON-документ із перевіркою синтаксису
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(json);
            }
            catch (JsonException)
            {
                throw new AppException("BAD_JSON", "Некоректний запит: очікується JSON.");
            }

            // Звільняємо JsonDocument після завершення роботи з ним
            using (doc)
            {
                // Корінь JSON має бути об'єктом (наприклад, { "command": "login", ... })
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    throw new AppException("BAD_JSON", "Некоректний запит: очікується JSON-об'єкт.");

                // Обгортаємо кореневий елемент у зручний хелпер Req та дістаємо назву команди
                var req = new Req(doc.RootElement);
                command = req.Command;

                // Виконуємо команду у відповідному сервісі та логуємо успішний результат із тривалістю
                var reply = await ExecuteAsync(command, req, services, ct);
                _logger.LogInformation("{Command} → OK ({Ms} мс)", command, sw.ElapsedMilliseconds);
                return reply;
            }
        }
        catch (AppException ex)
        {
            // Контрольована помилка протоколу або бізнес-логіки — повертаємо клієнту код і пояснення
            _logger.LogWarning("{Command} → {Code}: {Message}", command, ex.Code, ex.Message);
            return Responses.Fail(ex.Code, ex.Message);
        }
        catch (OperationCanceledException)
        {
            // Скасування або таймаут прокидаємо вище у TcpServer для коректної обробки
            throw; // таймаут/зупинку обробляє TcpServer
        }
        catch (DbUpdateException ex)
        {
            // Помилка збереження змін у базі даних (обмеження, цілісність, запис)
            _logger.LogError(ex, "{Command}: помилка запису в БД", command);
            return Responses.Fail("DB_ERROR", "Не вдалося зберегти дані в базі. Спробуйте ще раз.");
        }
        catch (Exception ex)
        {
            // Будь-яка непередбачена помилка не має розривати сервер або витікати деталями стеку клієнту
            _logger.LogError(ex, "{Command}: непередбачена помилка", command);
            return Responses.Fail("INTERNAL", "Внутрішня помилка сервера. Спробуйте пізніше.");
        }
    }

    // Маршрутизує команду у потрібний сервіс і перевіряє токен сесії для захищених операцій
    private async Task<string> ExecuteAsync(string command, Req req, IServiceProvider sp, CancellationToken ct)
    {
        var auth = sp.GetRequiredService<AuthService>();
        switch (command)
        {
            // Перевірка доступності сервера та поточного часу
            case "ping":
                return Responses.Ok(new { time = DateTime.Now.ToString("s") });

            // Реєстрація нового користувача (не потребує токена)
            case "register":
                {
                    var id = await auth.RegisterAsync(req.String("login", 32),
                        req.String("password", 100, allowEmpty: true), ct);
                    return Responses.Ok(new { userId = id }, "Реєстрація успішна. Тепер увійдіть у систему.");
                }

            // Вхід у систему та створення сесії з токеном (не потребує токена)
            case "login":
                {
                    var r = await auth.LoginAsync(req.String("login", 32), req.String("password", 100, allowEmpty: true), ct);
                    return Responses.Ok(new { userId = r.UserId, login = r.Login, token = r.Token, expiresAt = r.ExpiresAt.ToString("s") });
                }

            // Завершення поточної сесії користувача за токеном
            case "logout":
                {
                    await auth.LogoutAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(null, "Ви успішно вийшли з системи.");
                }

            // Початок відліку робочого часу (потребує активної сесії)
            case "starttimer":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<TimerService>().StartAsync(s.UserId, ct), "Відлік часу розпочато.");
                }

            // Завершення відліку робочого часу та підрахунок хвилин (потребує активної сесії)
            case "stoptimer":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<TimerService>().StopAsync(s.UserId, ct), "Відлік часу завершено.");
                }

            // Надсилання сповіщення обраному працівнику від поточного користувача
            case "sendnotification":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    var id = await sp.GetRequiredService<NotificationService>()
                        .SendAsync(s.UserId, req.String("recipient", 32), req.String("text", 500), ct);
                    return Responses.Ok(new { notificationId = id }, "Сповіщення успішно відправлено.");
                }

            // Надсилання робочого графіка працівнику на вказану дату та інтервал часу
            case "sendschedule":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    var id = await sp.GetRequiredService<ScheduleService>().SendAsync(s.UserId, req.String("employee", 32),
                        req.String("date", 20), req.String("start", 10), req.String("end", 10), req.String("note", 200, allowEmpty: true), ct);
                    return Responses.Ok(new { scheduleId = id }, "Графік успішно відправлено.");
                }

            // Отримання списку сповіщень поточного користувача
            case "notifications":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<NotificationService>().ListAsync(s.UserId, ct));
                }

            // Отримання списку робочих графіків поточного користувача
            case "schedules":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<ScheduleService>().ListAsync(s.UserId, ct));
                }

            // Отримання списку працівників, які виконали норму відпрацьованого часу
            case "successful":
                {
                    await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<SuccessService>().ListAsync(ct));
                }

            // Будь-яка невідома назва команди відхиляється як помилка протоколу
            default:
                throw new AppException("UNKNOWN_COMMAND", $"Невідома команда '{command}'.");
        }
    }
}