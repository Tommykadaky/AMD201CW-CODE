using System.Text.Json;
using TreeO.Contracts.Events;
using Microsoft.EntityFrameworkCore;
using Notification.Api.Data;
using Notification.Api.Models;

namespace Notification.Api.Services;

// Stores one RabbitMQ message as a notification in the database.
public class NotificationIngestor(NotificationDbContext db)
{
    // true = saved, false = duplicate (this DedupKey already exists) so skipped
    public async Task<bool> SaveAsync(NotificationRequested msg, CancellationToken ct = default)
    {
        if (msg.DedupKey is not null && await db.Notifications.AnyAsync(n => n.DedupKey == msg.DedupKey, ct))
            return false;

        db.Notifications.Add(new UserNotification
        {
            UserId = msg.UserId,
            Type = msg.Type,
            Title = msg.Title,
            Body = msg.Body,
            DataJson = msg.Data is { Count: > 0 } ? JsonSerializer.Serialize(msg.Data) : null,
            DedupKey = msg.DedupKey,
        });

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException) when (msg.DedupKey is not null)
        {
            // Two messages with the same key at once: the other one saved first -> treat as duplicate
            db.ChangeTracker.Clear();
            if (await db.Notifications.AnyAsync(n => n.DedupKey == msg.DedupKey, ct)) return false;
            throw;
        }
    }
}
