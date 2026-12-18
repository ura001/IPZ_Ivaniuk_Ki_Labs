using System.Net;
using System.Net.Sockets;
using System.Text;
using lab3_10.api.Protocol;

namespace lab3_10.api;

/// <summary>
/// TCP-сервер: одне з'єднання = один JSON-запит (до '\n' або до закриття запису клієнтом) і одна JSON-відповідь.
/// Захист від зависань: таймаут читання, ліміт розміру запиту, ліміт одночасних з'єднань,
/// окремий DI-scope (і DbContext) на кожен запит, жодних необроблених винятків у фонових задачах.
/// </summary>
public class TcpServer
{
    // Максимальний розмір одного запиту (64 КБ) — захист від надсилання гігантських пакетів у пам'ять
    private const int MaxRequestBytes = 64 * 1024;
    // Ліміт одночасно активних клієнтських з'єднань
    private const int MaxConnections = 100;
    // Таймаут на читання та обробку одного запиту (10 секунд)
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly CommandDispatcher _dispatcher;
    private readonly ILogger<TcpServer> _logger;
    private readonly int _port;

    // Отримуємо фабрику скоупів, диспетчер команд, логер і номер порту з конфігурації (за замовчуванням 5055)
    public TcpServer(IServiceScopeFactory scopeFactory, CommandDispatcher dispatcher, IConfiguration config, ILogger<TcpServer> logger)
    {
        _scopeFactory = scopeFactory;
        _dispatcher = dispatcher;
        _logger = logger;
        _port = config.GetValue("Server:Port", 5055);
    }

    public async Task StartAsync(CancellationToken ct)
    {
        // Перевіряємо валідність TCP-порту ще до створення сокета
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
        // Семафор обмежує кількість одночасних клієнтських запитів у роботі
        using var limiter = new SemaphoreSlim(MaxConnections);
        // При спрацюванні CancellationToken зупиняємо listener, щоб розблокувати очікування підключень
        await using var registration = ct.Register(listener.Stop);

        while (!ct.IsCancellationRequested)
        {
            TcpClient client;
            try
            {
                // Асинхронно приймаємо нове TCP-підключення
                client = await listener.AcceptTcpClientAsync(ct);
            }
            catch (OperationCanceledException)
            {
                // Сервер зупиняється — виходимо з циклу
                break;
            }
            catch (Exception ex) when (ct.IsCancellationRequested)
            {
                // Виняток під час зупинки сервера не є критичною помилкою
                _logger.LogDebug(ex, "Зупинка прийому з'єднань");
                break;
            }
            catch (Exception ex)
            {
                // Тимчасова помилка прийому з'єднання не повинна зупиняти весь сервер
                _logger.LogWarning(ex, "Помилка прийому з'єднання – продовжую роботу");
                await Task.Delay(100, CancellationToken.None);
                continue;
            }

            // Обробляємо кожного клієнта у фоновій задачі; HandleSafeAsync гарантує відсутність необроблених винятків
            _ = Task.Run(() => HandleSafeAsync(client, limiter, ct));
        }

        listener.Stop();
        _logger.LogInformation("TCP-сервер зупинено.");
    }

    // Безпечна обгортка навколо обробки клієнта: звільняє ресурси та не дає виняткам «впасти» у фоновому потоці
    private async Task HandleSafeAsync(TcpClient client, SemaphoreSlim limiter, CancellationToken serverCt)
    {
        using (client)
        {
            try
            {
                using var stream = client.GetStream();
                // Миттєво перевіряємо, чи є вільний слот; якщо сервер перевантажений — віддаємо BUSY
                if (!await limiter.WaitAsync(0, serverCt))
                {
                    await WriteAsync(stream, Responses.Fail("BUSY", "Сервер перевантажено, спробуйте пізніше."), CancellationToken.None);
                    return;
                }

                try
                {
                    await ProcessAsync(client, stream, serverCt);
                }
                finally
                {
                    // Обов'язково звільняємо семафор навіть при помилці
                    limiter.Release();
                }
            }
            catch (OperationCanceledException)
            {
                // Штатне переривання при зупинці сервера
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Необроблена помилка під час обслуговування клієнта");
            }
        }
    }

    // Повний цикл обробки одного запиту: читання JSON -> диспетчеризація -> формування відповіді -> відправка
    private async Task ProcessAsync(TcpClient client, NetworkStream stream, CancellationToken serverCt)
    {
        // Пов'язуємо токен зупинки сервера з таймаутом запиту (10 с)
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
        cts.CancelAfter(RequestTimeout);
        string reply;
        bool drain = false;
        try
        {
            var json = await ReadRequestAsync(stream, cts.Token);
            // Створюємо окремий DI-scope на кожен запит, щоб сервіси та DbContext були ізольованими
            using var scope = _scopeFactory.CreateScope();
            reply = await _dispatcher.HandleAsync(json, scope.ServiceProvider, cts.Token);
        }
        catch (AppException ex)
        {
            // Очікувана бізнес-/протокольна помилка перетворюється на стандартну JSON-відповідь Fail
            reply = Responses.Fail(ex.Code, ex.Message);
            // Для завеликого запиту треба «дренувати» залишок потоку перед закриттям сокета
            drain = ex.Code == "TOO_LARGE";
        }
        catch (OperationCanceledException) when (!serverCt.IsCancellationRequested)
        {
            // Спрацював саме наш таймаут читання/обробки запиту, а не зупинка всього сервера
            _logger.LogWarning("Клієнт {Remote} не надіслав повний запит за {Sec} с", client.Client.RemoteEndPoint, RequestTimeout.TotalSeconds);
            reply = Responses.Fail("TIMEOUT", "Час очікування запиту вичерпано.");
        }

        // Окремий короткий таймаут (5 с) на відправку відповіді клієнту
        using var writeCts = CancellationTokenSource.CreateLinkedTokenSource(serverCt);
        writeCts.CancelAfter(TimeSpan.FromSeconds(5));
        await WriteAsync(stream, reply, writeCts.Token);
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
            // n == 0 означає, що клієнт закрив потік запису (EOF)
            if (n == 0) break;
            // Шукаємо символ кінця рядка '\n' як межу повідомлення
            var nl = Array.IndexOf(buffer, (byte)'\n', 0, n);
            var take = nl >= 0 ? nl : n;
            ms.Write(buffer, 0, take);
            // Перевіряємо ліміт розміру запиту
            if (ms.Length > MaxRequestBytes)
                throw new AppException("TOO_LARGE", "Запит завеликий (максимум 64 КБ).");
            if (nl >= 0) break;
        }

        // Декодуємо накопичені байти як рядок UTF-8
        return Encoding.UTF8.GetString(ms.GetBuffer(), 0, (int)ms.Length);
    }

    // Відправляє JSON-відповідь клієнту та робить Flush; ігнорує розрив з'єднання з боку клієнта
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
            // Закриваємо напрямок відправки (FIN), але залишаємо читання на короткий час
            client.Client.Shutdown(SocketShutdown.Send);
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var buffer = new byte[8192];
            long total = 0;
            // Вичитуємо до 4 МБ залишкових даних або до таймауту в 2 секунди
            while (total < 4 * 1024 * 1024 && await stream.ReadAsync(buffer, cts.Token) > 0) total += buffer.Length;
        }
        catch (Exception)
        {
            // Не критично — з'єднання все одно буде закрито у блоці using
        }
    }
}