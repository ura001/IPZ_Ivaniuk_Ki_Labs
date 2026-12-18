using System.Net;
using System.Net.Sockets;
using System.Text;
using lab4_10.Server.api.Protocol;

namespace lab4_10.Server.api;

/// <summary>
/// TCP-сервер: одне з'єднання = один JSON-запит (до '\n' або до закриття запису клієнтом) і одна JSON-відповідь.
/// Захист від зависань: таймаут читання, ліміт розміру запиту, ліміт одночасних з'єднань,
/// окремий DI-scope (і DbContext) на кожен запит, жодних необроблених винятків у фонових задачах.
/// </summary>
public class TcpServer
{
    // Максимальний розмір вхідного JSON-запиту (64 КБ) — захист від переповнення пам'яті
    private const int MaxRequestBytes = 64 * 1024;

    // Ліміт одночасно обслуговуваних клієнтських з'єднань
    private const int MaxConnections = 100;

    // Таймаут на читання та обробку одного запиту (10 секунд)
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    // Фабрика областей DI для створення ізольованого scope і DbContext під кожен запит
    private readonly IServiceScopeFactory _scopeFactory;

    // Диспетчер команд, який маршрутизує запит у потрібний сервіс
    private readonly CommandDispatcher _dispatcher;

    // Логер подій TCP-сервера
    private readonly ILogger<TcpServer> _logger;

    // TCP-порт, який прослуховує сервер (за замовчуванням 5055)
    private readonly int _port;

    // Отримуємо залежності та зчитуємо порт із конфігурації (Server:Port або 5055)
    public TcpServer(IServiceScopeFactory scopeFactory, CommandDispatcher dispatcher, IConfiguration config, ILogger<TcpServer> logger)
    {
        _scopeFactory = scopeFactory;
        _dispatcher = dispatcher;
        _logger = logger;
        _port = config.GetValue("Server:Port", 5055);
    }

    // Запускає прослуховування TCP-порту та приймає вхідні з'єднання до скасування токена ct
    public async Task StartAsync(CancellationToken ct)
    {
        // Перевіряємо валідність номера TCP-порту
        if (_port is < 1 or > 65535)
            throw new InvalidOperationException($"Некоректний порт {_port} у налаштуванні Server:Port (дозволено 1–65535).");

        // Слухаємо всі мережеві інтерфейси на заданому порту
        var listener = new TcpListener(IPAddress.Any, _port);
        try
        {
            listener.Start();
        }
        catch (SocketException ex)
        {
            // Найчастіша причина — порт уже зайнятий іншим процесом
            _logger.LogCritical("Не вдалося запустити сервер на порту {Port}: {Reason}. Імовірно, порт зайнятий іншою програмою " +
                                "(на macOS порт 5000 займає AirPlay). Змініть Server:Port у appsettings.json.", _port, ex.Message);
            throw;
        }

        _logger.LogInformation("TCP-сервер запущено на порту {Port}. Зупинка – Ctrl+C.", _port);

        // Семафор обмежує кількість одночасних активних клієнтів
        using var limiter = new SemaphoreSlim(MaxConnections);

        // При зупинці сервера через CancellationToken зупиняємо TcpListener, щоб розблокувати AcceptTcpClientAsync
        await using var registration = ct.Register(listener.Stop);

        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                // Асинхронно очікуємо нове TCP-підключення
                client = await listener.AcceptTcpClientAsync(ct);
            }
            catch (OperationCanceledException)
            {
                // Штатне завершення циклу прийому з'єднань
                break;
            }
            catch (Exception ex) when (ct.IsCancellationRequested)
            {
                // Помилка під час зупинки listener — завершуємо роботу тихо
                _logger.LogDebug(ex, "Зупинка прийому з'єднань");
                break;
            }
            catch (Exception ex)
            {
                // Тимчасова мережева помилка прийняття клієнта не має класти весь сервер
                _logger.LogWarning(ex, "Помилка прийому з'єднання – продовжую роботу");
                await Task.Delay(100, CancellationToken.None);
                continue;
            }

            // Обслуговуємо кожного клієнта у фоновій задачі без блокування циклу Accept
            _ = Task.Run(() => HandleSafeAsync(client, limiter, ct));
        }

        listener.Stop();
        _logger.LogInformation("TCP-сервер зупинено.");
    }

    // Безпечна обгортка навколо обробки клієнта: контролює ліміт з'єднань і звільняє ресурси
    private async Task HandleSafeAsync(TcpClient client, SemaphoreSlim limiter, CancellationToken serverCt)
    {
        using (client)
        {
            try
            {
                using var stream = client.GetStream();

                // Неблокуюча перевірка ліміту одночасних з'єднань (очікування 0 мс)
                if (!await limiter.WaitAsync(0, serverCt))
                {
                    await WriteAsync(stream, Responses.Fail("BUSY", "Сервер перевантажено, спробуйте пізніше."), CancellationToken.None);
                    return;
                }

                try
                {
                    // Основна логіка читання запиту, виклику диспетчера та відправки відповіді
                    await ProcessAsync(client, stream, serverCt);
                }
                finally
                {
                    // Обов'язково звільняємо слот семафора навіть при винятках
                    limiter.Release();
                }
            }
            catch (OperationCanceledException)
            {
                // Зупинка сервера
            }
            catch (Exception ex)
            {
                // Логуємо необроблену помилку, щоб не втратити її у фоновій задачі
                _logger.LogError(ex, "Необроблена помилка під час обслуговування клієнта");
            }
        }
    }

    // Читає один JSON-запит, виконує команду в окремому DI-scope і відправляє JSON-відповідь
    private async Task ProcessAsync(TcpClient client, NetworkStream stream, CancellationToken serverCt)
    {
        // Об'єднуємо токен зупинки сервера і власний таймаут на запит (10 с)
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
        cts.CancelAfter(RequestTimeout);
        string reply;
        bool drain = false;
        try
        {
            // Зчитуємо JSON-рядок із потоку
            var json = await ReadRequestAsync(stream, cts.Token);

            // Створюємо окремий scope для кожного запиту, щоб Scoped-сервіси та DbContext не перетиналися між потоками
            using var scope = _scopeFactory.CreateScope();
            reply = await _dispatcher.HandleAsync(json, scope.ServiceProvider, cts.Token);
        }
        catch (AppException ex)
        {
            // Очікувана бізнес- або протокольна помилка повертається клієнту у стандартному форматі Fail
            reply = Responses.Fail(ex.Code, ex.Message);
            drain = ex.Code == "TOO_LARGE";
        }
        catch (OperationCanceledException) when (!serverCt.IsCancellationRequested)
        {
            // Спрацював власний таймаут запиту, а не зупинка сервера
            _logger.LogWarning("Клієнт {Remote} не надіслав повний запит за {Sec} с", client.Client.RemoteEndPoint, RequestTimeout.TotalSeconds);
            reply = Responses.Fail("TIMEOUT", "Час очікування запиту вичерпано.");
        }

        // Даємо 5 секунд на запис відповіді клієнту
        using var writeCts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
        writeCts.CancelAfter(TimeSpan.FromSeconds(5));
        await WriteAsync(stream, reply, writeCts.Token);

        // Якщо запит перевищив ліміт — дочитуємо залишок перед закриттям
        if (drain) await DrainAsync(client, stream);
    }

    /// <summary>Читає запит до '\n' або до закриття запису клієнтом, не більше 64 КБ.</summary>
    private static async Task<string> ReadRequestAsync(NetworkStream stream, CancellationToken ct)
    {
        var buffer = new byte[4096];
        using var ms = new MemoryStream();
        while (true)
        {
            var n = await stream.ReadAsync(buffer, ct);
            if (n == 0) break; // Клієнт закрив потік на запис (EOF)

            // Шукаємо символ нового рядка '\n' як межу повідомлення
            var nl = Array.IndexOf(buffer, (byte)'\n', 0, n);
            var take = nl >= 0 ? nl : n;
            ms.Write(buffer, 0, take);

            // Перевіряємо ліміт розміру (64 КБ)
            if (ms.Length > MaxRequestBytes)
                throw new AppException("TOO_LARGE", "Запит завеликий (максимум 64 КБ).");

            if (nl >= 0) break; // Зустріли кінець запиту
        }

        // Декодуємо накопичені байти в UTF-8 рядок
        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }

    // Записує JSON-відповідь у мережевий потік та виконує Flush
    private static async Task WriteAsync(NetworkStream stream, string json, CancellationToken ct)
    {
        try
        {
            await stream.WriteAsync(Encoding.UTF8.GetBytes(json), ct);
            await stream.FlushAsync(ct);
        }
        catch (IOException)
        {
            // Клієнт уже відключився – відповідати нікому
        }
    }

    /// <summary>Після відповіді на завеликий запит вичитуємо залишок, щоб закриття не скинуло з'єднання (RST) раніше, ніж клієнт прочитає відповідь.</summary>
    private static async Task DrainAsync(TcpClient client, NetworkStream stream)
    {
        try
        {
            // Забороняємо подальшу відправку зі сторони сервера, залишаючи можливість дочитати вхідний потік
            client.Client.Shutdown(SocketShutdown.Send);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var buffer = new byte[8192];
            long total = 0;

            // Вичитуємо до 4 МБ залишку або до 2 сек, щоб уникнути TCP RST до отримання відповіді клієнтом
            while (total < 4 * 1024 * 1024 && await stream.ReadAsync(buffer, cts.Token) > 0) total += buffer.Length;
        }
        catch (Exception)
        {
            // Не критично, якщо з'єднання вже закрите
        }
    }
}