using System.Diagnostics;
using System.Text.Json;
using lab3_10.api.Protocol;
using lab3_10.api.Services;
using Microsoft.EntityFrameworkCore;

namespace lab3_10.api;

/// <summary>Розбирає JSON-запит, викликає потрібний сервіс і завжди повертає JSON-відповідь.</summary>
public class CommandDispatcher
{
    private readonly ILogger<CommandDispatcher> _logger;

    public CommandDispatcher(ILogger<CommandDispatcher> logger)
    {
        _logger = logger;
    }

    // Головна точка входу для обробки JSON-рядка: парсинг, виклик команди, замір часу та перехоплення помилок
    public async Task<string> HandleAsync(string json, IServiceProvider services, CancellationToken ct)
    {
        // Запускаємо таймер для логування тривалості виконання запиту
        var sw = Stopwatch.StartNew();
        string command = "?";
        try
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new AppException("BAD_JSON", "Порожній запит: очікується JSON-об'єкт.");

            // Парсимо вхідний рядок у DOM-дерево JSON; помилку синтаксису перетворюємо на BAD_JSON
            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(json);
            }
            catch (JsonException)
            {
                throw new AppException("BAD_JSON", "Некоректний запит: очікується JSON.");
            }

            using (doc)
            {
                // Переконуємося, що кореневий елемент саме JSON-об'єкт (а не масив, число чи рядок)
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    throw new AppException("BAD_JSON", "Некоректний запит: очікується JSON-об'єкт.");

                // Обгортаємо JSON-елемент у helper Req для безпечного читання полів і команди
                var req = new Req(doc.RootElement);
                command = req.Command;
                var reply = await ExecuteAsync(command, req, services, ct);
                _logger.LogInformation("{Command} → OK ({Ms} мс)", command, sw.ElapsedMilliseconds);
                return reply;
            }
        }
        catch (AppException ex)
        {
            // Очікувані помилки валідації, авторизації або бізнес-логіки повертаємо клієнту з їхнім кодом і текстом
            _logger.LogWarning("{Command} → {Code}: {Message}", command, ex.Code, ex.Message);
            return Responses.Fail(ex.Code, ex.Message);
        }
        catch (OperationCanceledException)
        {
            // Таймаут запиту або зупинку сервера обробляє вище TcpServer
            throw;
        }
        catch (DbUpdateException ex)
        {
            // Помилки збереження/оновлення у SQLite не «валять» сервер, а повертають DB_ERROR
            _logger.LogError(ex, "{Command}: помилка запису в БД", command);
            return Responses.Fail("DB_ERROR", "Не вдалося зберегти дані в базі. Спробуйте ще раз.");
        }
        catch (Exception ex)
        {
            // Будь-яка інша непередбачена помилка маскується під INTERNAL без витоку технічних деталей
            _logger.LogError(ex, "{Command}: непередбачена помилка", command);
            return Responses.Fail("INTERNAL", "Внутрішня помилка сервера. Спробуйте пізніше.");
        }
    }

    // Маршрутизує команду до відповідного сервісу (зі скоупу поточного запиту) і перевіряє токен сесії де потрібно
    private async Task<string> ExecuteAsync(string command, Req req, IServiceProvider sp, CancellationToken ct)
    {
        var auth = sp.GetRequiredService<AuthService>();
        switch (command)
        {
            // Технічна команда перевірки доступності сервера та поточного часу
            case "ping":
                return Responses.Ok(new { time = DateTime.Now.ToString("s") });

            // Реєстрація нового користувача (токен сесії не потрібен; пароль може бути порожнім на етапі читання, далі перевірить сервіс)
            case "register":
                {
                    var id = await auth.RegisterAsync(req.String("login", 32),
                        req.String("password", 100, allowEmpty: true), ct);
                    return Responses.Ok(new { userId = id }, "Реєстрація успішна. Тепер увійдіть у систему.");
                }
            // Вхід у систему: повертає дані користувача, токен сесії та час його дії
            case "login":
                {
                    var r = await auth.LoginAsync(req.String("login", 32), req.String("password", 100, allowEmpty: true), ct);
                    return Responses.Ok(new { userId = r.UserId, login = r.Login, token = r.Token, expiresAt = r.ExpiresAt.ToString("s") });
                }
            // Вихід із системи та закриття активної сесії за токеном
            case "logout":
                {
                    await auth.LogoutAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(null, "Ви успішно вийшли з системи.");
                }

            // Початок відліку робочого часу (обов'язкова перевірка активного токена через RequireSessionAsync)
            case "starttimer":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<TimerService>().StartAsync(s.UserId, ct), "Відлік часу розпочато.");
                }
            // Завершення відліку робочого часу та підрахунок відпрацьованих хвилин
            case "stoptimer":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<TimerService>().StopAsync(s.UserId, ct), "Відлік часу завершено.");
                }
            // Надсилання сповіщення іншому працівнику (текст до 500 символів)
            case "sendnotification":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    var id = await sp.GetRequiredService<NotificationService>()
                        .SendAsync(s.UserId, req.String("recipient", 32), req.String("text", 500), ct);
                    return Responses.Ok(new { notificationId = id }, "Сповіщення успішно відправлено.");
                }
            // Створення й надсилання робочого графіка працівнику (примітка до 200 символів, може бути порожньою)
            case "sendschedule":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    var id = await sp.GetRequiredService<ScheduleService>().SendAsync(s.UserId, req.String("employee", 32),
                        req.String("date", 20), req.String("start", 10), req.String("end", 10), req.String("note", 200, allowEmpty: true), ct);
                    return Responses.Ok(new { scheduleId = id }, "Графік успішно відправлено.");
                }
            // Отримання списку вхідних сповіщень поточного авторизованого користувача
            case "notifications":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<NotificationService>().ListAsync(s.UserId, ct));
                }
            // Отримання списку робочих графіків поточного авторизованого користувача
            case "schedules":
                {
                    var s = await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<ScheduleService>().ListAsync(s.UserId, ct));
                }
            // Отримання рейтингу успішних працівників (користувач з токена тут не фільтрується, лише перевіряється сесія)
            case "successful":
                {
                    await auth.RequireSessionAsync(req.String("token", 100, allowEmpty: true), ct);
                    return Responses.Ok(await sp.GetRequiredService<SuccessService>().ListAsync(ct));
                }

            // Невідома команда — кидаємо AppException, щоб повернути клієнту зрозумілий код помилки
            default:
                throw new AppException("UNKNOWN_COMMAND", $"Невідома команда '{command}'.");
        }
    }
}