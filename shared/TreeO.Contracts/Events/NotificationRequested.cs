namespace TreeO.Contracts.Events;

// ============================================================================
// RabbitMQ message contract for notifications (Than's part).
//
// A service that wants to notify a user publishes one
// NotificationRequested message to the "treeo.events" exchange.
// The Notification service receives it, stores it in notification_db, and the app shows it under the bell.
//
// Senders:  Garden (watering streak milestones), Reminder (heatwave alerts),
//           Sensor / pump (Nguyen Le) and Forum (private messages) send the same kind of message.
// Receiver: Notification service (queue "notification.requests").
// ============================================================================

// Shared exchange, queue and routing key names so services cannot misspell them
public static class MessagingNames
{
    public const string Exchange = "treeo.events";                 // exchange kieu topic
    public const string NotificationQueue = "notification.requests"; // the Notification service's queue
    public const string NotificationBinding = "notification.#";      // receives every routing key that starts with "notification."

    // Routing key khi gui: "notification." + Type  (vd: notification.heatwave)
    public static string RoutingKeyFor(string type) => $"notification.{type}";
}

// Notification types the app knows how to translate to EN/VI.
// Unknown types still show: the app displays the Title/Body set by the sender.
public static class NotificationTypes
{
    public const string Heatwave = "heatwave";   // heatwave alert for tomorrow
    public const string Streak = "streak";       // watering streak milestone
    public const string Pump = "pump";           // water pump (Nguyen Le's part)
    public const string SoilDry = "soil_dry";      // soil below the dry threshold and auto-watering is off (Sensor)
    public const string WaterTank = "water_tank";  // pump ran but moisture did not rise: tank empty? (Sensor)
    public const string Message = "message";       // someone sent you a private message in Community (Forum)
}

// One request to notify one user.
//   UserId        recipient (from the "sub" claim in the token)
//   Type          notification type (see NotificationTypes)
//   Title, Body   English fallback text (the app translates by Type when it knows the Type)
//   Data          values for the translation, e.g. { "maxTemp": "36" }
//   DedupKey      de-duplication key: the same key sent twice is stored once (can be null)
//   OccurredAtUtc when the event happened (UTC)
public record NotificationRequested(
    Guid UserId,
    string Type,
    string Title,
    string Body,
    Dictionary<string, string>? Data,
    string? DedupKey,
    DateTime OccurredAtUtc);
