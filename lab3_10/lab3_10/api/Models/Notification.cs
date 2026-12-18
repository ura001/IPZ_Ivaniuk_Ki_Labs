namespace lab3_10.api.Models;

// Сутність сповіщення в базі даних (таблиця Notifications)
public class Notification
{
    // Первинний ключ запису сповіщення
    public int Id { get; set; }

    // Зовнішній ключ — ідентифікатор користувача, який надіслав сповіщення
    public int SenderId { get; set; }

    // Зовнішній ключ — ідентифікатор користувача, якому адресовано сповіщення
    public int RecipientId { get; set; }

    // Текст повідомлення/сповіщення
    public string Text { get; set; } = "";

    // Дата й час створення сповіщення
    public DateTime CreatedAt { get; set; }

    // Навігаційна властивість до відправника (зв'язок налаштовано через SenderId у AppDbContext)
    public User Sender { get; set; } = null!;

    // Навігаційна властивість до одержувача (зв'язок налаштовано через RecipientId у AppDbContext)
    public User Recipient { get; set; } = null!;
}