using System.Text.Json;
using TreeO.Contracts.Events;
using Notification.Api.Data;

namespace Notification.Api.Messaging;

// Reads and validates a RabbitMQ message before saving it.
// Kept as a pure function (no database, no RabbitMQ) so it can be unit tested.
public static class NotificationMessageParser
{
    // Web = camelCase + case-insensitive, matching how the other services send
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // true: valid message, "message" is trimmed to fit the database columns
    // false: broken message -> "error" says why (the consumer drops it instead of requeueing)
    public static bool TryParse(ReadOnlySpan<byte> body, out NotificationRequested? message, out string error)
    {
        message = null;
        error = "";

        NotificationRequested? raw;
        try
        {
            raw = JsonSerializer.Deserialize<NotificationRequested>(body, JsonOptions);
        }
        catch (JsonException ex)
        {
            error = "Invalid JSON: " + ex.Message;
            return false;
        }

        if (raw is null)
        {
            error = "Empty message.";
            return false;
        }
        if (raw.UserId == Guid.Empty)
        {
            error = "Missing userId.";
            return false;
        }

        var type = (raw.Type ?? "").Trim();
        var title = (raw.Title ?? "").Trim();
        if (type.Length == 0)
        {
            error = "Missing type.";
            return false;
        }
        if (title.Length == 0)
        {
            error = "Missing title.";
            return false;
        }

        var dedupKey = string.IsNullOrWhiteSpace(raw.DedupKey)
            ? null
            : Truncate(raw.DedupKey.Trim(), NotificationLimits.DedupKey);

        // At most 10 parameters, each cut to 100 characters
        Dictionary<string, string>? data = null;
        if (raw.Data is { Count: > 0 })
        {
            data = raw.Data
                .Take(10)
                .ToDictionary(p => Truncate(p.Key, 40), p => Truncate(p.Value ?? "", 100));
        }

        message = raw with
        {
            Type = Truncate(type, NotificationLimits.Type),
            Title = Truncate(title, NotificationLimits.Title),
            Body = Truncate((raw.Body ?? "").Trim(), NotificationLimits.Body),
            Data = data,
            DedupKey = dedupKey,
        };
        return true;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}
