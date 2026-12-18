namespace lab4_10.Server.api.Models;

// Сутність сповіщення, яке один користувач надсилає іншому
public class Notification
{
    // Первинний ключ запису сповіщення в таблиці Notifications
    public int Id { get; set; }

    // Зовнішній ключ на користувача (User.Id), який надіслав сповіщення
    public int SenderId { get; set; }

    // Зовнішній ключ на користувача (User.Id), якому адресовано сповіщення
    public int RecipientId { get; set; }

    // Текст повідомлення/сповіщення
    public string Text { get; set; } = "";

    // Дата та час створення/відправлення сповіщення
    public DateTime CreatedAt { get; set; }

    // Навігаційна властивість до сутності User — відправник сповіщення
    public User Sender { get; set; } = null!;

    // Навігаційна властивість до сутності User — одержувач сповіщення
    public User Recipient { get; set; } = null!;
}