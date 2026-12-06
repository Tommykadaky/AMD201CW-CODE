namespace Notification.Api.Messaging;

// Read from the "RabbitMq" section of appsettings.json. The password is set with dotnet user-secrets (never in code).
public class RabbitMqSettings
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;          // cong AMQP cua RabbitMQ trong docker-compose
    public string User { get; set; } = "treeo";
    public string Password { get; set; } = "";
}
