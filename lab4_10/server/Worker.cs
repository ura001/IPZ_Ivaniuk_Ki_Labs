using lab4_10.Server.api;

namespace lab4_10.Server;

// Фоновий сервіс хоста (.NET Generic Host), який керує життєвим циклом TCP-сервера
public class Worker : BackgroundService
{
    // Екземпляр TCP-сервера, який приймає та обробляє підключення клієнтів
    private readonly TcpServer _server;

    // Логер для запису інформаційних і критичних повідомлень у консоль/логи
    private readonly ILogger<Worker> _logger;

    // Керування життєвим циклом застосунку (дозволяє коректно зупинити хост при збої)
    private readonly IHostApplicationLifetime _lifetime;

    // Впроваджуємо залежності через конструктор (Dependency Injection)
    public Worker(TcpServer server, ILogger<Worker> logger, IHostApplicationLifetime lifetime)
    {
        _server = server;
        _logger = logger;
        _lifetime = lifetime;
    }

    // Основний асинхронний цикл фонового сервісу, який запускається хостом при старті
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Запускаємо TCP-сервер і передаємо токен скасування для коректного завершення
            await _server.StartAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Штатна зупинка сервісу за сигналом зупинки хоста (наприклад, Ctrl+C)
        }
        catch (Exception ex)
        {
            // Логуємо критичну помилку, задаємо код виходу 1 і зупиняємо весь застосунок
            _logger.LogCritical(ex, "Сервер зупинено через критичну помилку: {Message}", ex.Message);
            Environment.ExitCode = 1;
            _lifetime.StopApplication();
        }
    }
}