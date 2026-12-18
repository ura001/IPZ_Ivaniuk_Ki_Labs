# Система обліку робочого часу працівників підприємства (Лабораторні роботи №1–4)

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/) [![WPF](https://img.shields.io/badge/UI-WPF%20%2F%20XAML-0078D4)](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/) [![SQLite](https://img.shields.io/badge/Database-SQLite%20%2B%20EF%20Core-003B57?logo=sqlite)](https://www.sqlite.org/)

Репозиторій містить повний цикл розробки клієнт-серверної системи обліку робочого часу працівників підприємства в межах дисципліни **«Інженерія програмного забезпечення»**.

* **ВНЗ:** Національний університет «Львівська політехніка» (ІКТА, кафедра ЕОМ)
* **Виконав:** студент групи КІ-302, Іванюк Юрій
* **Прийняв:** Іванов Юрій
* **Варіант:** 10 (Львів – 2026)

---

## 📚 Зміст лабораторних робіт

| № | Тема | Ключовий результат |
| :---: | :--- | :--- |
| **1** | UML діаграми варіантів використання та UML діаграми активності | Розроблено 12 UML-діаграм (Use Case та Activity) для клієнтської й серверної частин: авторизація, реєстрація, контроль часу, сповіщення, графіки, перегляд та рейтинг успішних працівників. |
| **2** | Створення Windows Forms на C# за технологією XAML (WPF) | Створено GUI-оболонку клієнта на 7 вікон із Data Binding (`INotifyPropertyChanged`), єдиним словником стилів `styles.xaml`, валідацією, `try/catch` та імітацією сервера (`MockServer`). |
| **3** | Розробка серверної частини, TCP-комунікації та підключення до БД | Реалізовано консольний TCP-сервер (порт `5055`) на .NET 8 Generic Host із JSON-протоколом, EF Core + SQLite (`app.db`), PBKDF2-SHA256 хешуванням паролів і сесіями з токенами. |
| **4** | Формування комплексної системи, наповнення БД та тестування | Об'єднано клієнт і сервер у рішенні `lab4_10.sln` через `NetworkClient`, наповнено БД демонстраційними даними та виконано **16 тестових сценаріїв** зі скріншотами. |

---

## 🏗️ Архітектура та технології (`lab4_10`)

* **Платформа:** .NET 8
* **Клієнт (`lab4_10`):**
  * WPF / XAML (7 вікон: `Login`, `Register`, `MainWindow`, `ViewerWindow`, `SendNotificationWindow`, `SendScheduleWindow`, `SuccessfulWindow`)
  * Розділення на `Entity` (ViewModels + DTO), `Infrastructure` (`ApiException`, `ErrorHelper`, `WindowNavigator`), `Pages`, `Request` (`NetworkClient`, `AppConfig`)
  * Єдиний файл стилів `styles.xaml` (темна палітра з бурштиновим акцентом)
* **Сервер (`lab4_10.Server`):**
  * `.NET Generic Host` (`Program.cs`, `Worker.cs`)
  * `TcpServer.cs` — порт `5055`, одне з'єднання — один JSON-запит (ліміт 64 КБ, таймаути, `SemaphoreSlim`)
  * `CommandDispatcher.cs`, `Req.cs`, `Responses.cs`, `AppException.cs`
  * Сервіси: `AuthService`, `TimerService`, `NotificationService`, `ScheduleService`, `SuccessService`, `PasswordHasher`
* **База даних (SQLite + Entity Framework Core):**
  * `Users` (19 записів) — логіни та PBKDF2-SHA256 хеші паролів (`100 000` ітерацій із сіллю)
  * `Sessions` (19 записів) — токени доступу з часом життя 8 годин
  * `TimeEntries` (561 запис) — робочі відрізки таймера (`StartedAt`, `EndedAt`, `WorkedMinutes`)
  * `Notifications` (24 записи) — внутрішні сповіщення між працівниками
  * `Schedules` (36 записів) — денні робочі графіки (`WorkDate`, `StartTime`, `EndTime`, `Note`)

---

## 🔌 Протокол обміну (TCP + JSON)

Усі запити надсилаються як JSON-рядок із полем `"command"`, завершений символом нового рядка `\n`. Відповідь має єдиний формат:

```json
{
  "success": true,
  "code": "OK",
  "message": "...",
  "data": { }
}
```

### Доступні команди

* **Публічні:** `register`, `login`
* **Захищені (потрібен `token` сесії):** `logout`, `starttimer`, `stoptimer`, `sendnotification`, `notifications`, `sendschedule`, `schedules`, `successful`

> **Формула рейтингу (`successful`):** до списку потрапляють працівники, які за останні 30 днів відпрацювали не менше **160 годин** (`9600` хв). Відсоток виконання норми = `(сума хвилин / 9600) * 100%`.

---

## ⚙️ Запуск проєкту

### Вимоги

* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* Windows (для запуску WPF-клієнта)
* Visual Studio 2022 / JetBrains Rider (або `dotnet CLI`)

### Покроковий запуск

1. **Клонуйте репозиторій:**

   ```bash
   git clone https://github.com/<your-username>/<your-repo-name>.git
   cd <your-repo-name>/lab4_10
   ```
2. **Запустіть сервер (`lab4_10.Server`):**

   ```bash
   dotnet run --project lab4_10.Server
   ```

   *(У Visual Studio: ПКМ по `lab4_10.Server` → Set as Startup Project → `Ctrl+F5`.)* Сервер почне слухати TCP-порт `5055` та автоматично працюватиме з базою `app.db`.
3. **Запустіть WPF-клієнт (`lab4_10`):** В іншому терміналі:

   ```bash
   dotnet run --project lab4_10
   ```

   *(У Visual Studio: ПКМ по `lab4_10` → Debug → Start New Instance.)*

---

## 🔑 Демонстраційний доступ і БД

Для швидкого входу під демонстраційними акаунтами з бази `app.db` (наприклад, `iryna_bondar`, `andrii_melnyk`, `volodymyr_kovalenko`, `olha_savchenko`):

* **Спільний пароль для тестових акаунтів:** `Worktime_2025!`

Для перегляду таблиць у `lab4_10.Server/app.db` можна скористатися **DB Browser for SQLite** або розширенням **SQLite Viewer** для VS Code.

---

## 🧪 Тестування

У звіті до лабораторної роботи №4 задокументовано **16 тестових процедур** зі скріншотами, які охоплюють:

* вхід із коректними та некоректними даними, неіснуючий користувач;
* реєстрацію нового та дубльованого логіна;
* старт/зупинку таймера, завершення без старту та повторний старт;
* надсилання і перегляд сповіщень (включно з порожнім списком та неіснуючим одержувачем);
* надсилання і перегляд робочих графіків;
* формування списку успішних працівників та вихід із системи (`logout`).