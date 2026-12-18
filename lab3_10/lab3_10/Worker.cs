using lab3_10.api;

namespace lab3_10;

/// <summary>
/// Фоновій сервіс (BackgroundService) .NET Worker, який керує життєвим циклом TCP-сервера.
/// </summary>
public class Worker : BackgroundService
{
    private readonly TcpServer _server;
    private readonly ILogger<Worker> _logger;
    private readonly IHostApplicationLifetime _lifetime;

    // Залежності (TCP-сервер, логер і керування життєвим циклом хосту) підставляються через DI-контейнер
    public Worker(TcpServer server, ILogger<Worker> logger, IHostApplicationLifetime lifetime)
    {
        _server = server;
        _logger = logger;
        _lifetime = lifetime;
    }

    // Основний цикл фонового сервісу: запускає TCP-сервер і обробляє зупинку або критичні збої
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Запускаємо прослуховування TCP-підключень до моменту запиту на зупинку (stoppingToken)
            await _server.StartAsync(stoppingToken);
        }
        catch (OperationCanceledException)
        {
            // Штатна зупинка сервісу при завершенні роботи застосунку (наприклад, Ctrl+C або зупинці хосту)
        }
        catch (Exception ex)
        {
            // Логуємо необроблену критичну помилку, виставляємо код виходу 1 і зупиняємо весь застосунок
            _logger.LogCritical(ex, "Сервер зупинено через критичну помилку: {Message}", ex.Message);
            Environment.ExitCode = 1;
            _lifetime.StopApplication();
        }
    }
}