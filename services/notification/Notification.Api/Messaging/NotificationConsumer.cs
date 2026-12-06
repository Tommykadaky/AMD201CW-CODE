using TreeO.Contracts.Events;
using Notification.Api.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Api.Messaging;

// Runs in the background with the service: listens to the RabbitMQ queue "notification.requests"
// and stores each message as one notification in notification_db.
public sealed class NotificationConsumer(
    IServiceScopeFactory scopeFactory,
    RabbitMqSettings settings,
    ILogger<NotificationConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // If RabbitMQ is down (or not ready yet), retry every 5 seconds without crashing the service.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);   // runs until the service stops
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning("Could not connect to RabbitMQ ({Message}). Retrying in 5 seconds.", ex.Message);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = settings.Host,
            Port = settings.Port,
            UserName = settings.User,
            Password = settings.Password,
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken: ct);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);

        // Declare the exchange + queue and bind them. Declaring again is safe.
        await channel.ExchangeDeclareAsync(
            exchange: MessagingNames.Exchange, type: ExchangeType.Topic, durable: true, autoDelete: false,
            cancellationToken: ct);
        await channel.QueueDeclareAsync(
            queue: MessagingNames.NotificationQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: null, cancellationToken: ct);
        await channel.QueueBindAsync(
            queue: MessagingNames.NotificationQueue, exchange: MessagingNames.Exchange,
            routingKey: MessagingNames.NotificationBinding, arguments: null, cancellationToken: ct);

        // At most 10 unacknowledged messages at a time
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 10, global: false, cancellationToken: ct);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) => await HandleAsync(channel, ea, ct);

        // autoAck = false: acknowledge only after saving to the database, so a crash halfway loses nothing
        await channel.BasicConsumeAsync(
            queue: MessagingNames.NotificationQueue, autoAck: false, consumer: consumer, cancellationToken: ct);

        logger.LogInformation("Dang lang nghe RabbitMQ queue {Queue}", MessagingNames.NotificationQueue);

        // Keep the connection open until the service stops (Delay then throws OperationCanceledException)
        await Task.Delay(Timeout.Infinite, ct);
    }

    private async Task HandleAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken ct)
    {
        // Broken message (bad JSON, missing fields): drop it, retrying would not help
        if (!NotificationMessageParser.TryParse(ea.Body.Span, out var message, out var error) || message is null)
        {
            logger.LogWarning("Dropped an invalid message: {Error}", error);
            await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false, cancellationToken: ct);
            return;
        }

        try
        {
            using var scope = scopeFactory.CreateScope();
            var ingestor = scope.ServiceProvider.GetRequiredService<NotificationIngestor>();
            var saved = await ingestor.SaveAsync(message, ct);

            logger.LogInformation(
                saved ? "Saved a {Type} notification for user {UserId}" : "Skipped a duplicate {Type} notification for user {UserId}",
                message.Type, message.UserId);

            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: ct);
        }
        catch (Exception ex)
        {
            // Temporary error (e.g. database not ready): wait 2 seconds and put the message back in the queue
            logger.LogError(ex, "Saving the notification failed, will retry.");
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true, cancellationToken: ct);
            }
            catch (Exception)
            {
                // Service stopping or connection lost: RabbitMQ will deliver this message again later
            }
        }
    }
}
