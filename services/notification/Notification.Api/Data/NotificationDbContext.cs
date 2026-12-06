using Microsoft.EntityFrameworkCore;
using Notification.Api.Models;

namespace Notification.Api.Data;

public class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    public DbSet<UserNotification> Notifications => Set<UserNotification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserNotification>(e =>
        {
            e.ToTable("Notifications");
            e.Property(n => n.Type).HasMaxLength(NotificationLimits.Type);
            e.Property(n => n.Title).HasMaxLength(NotificationLimits.Title);
            e.Property(n => n.Body).HasMaxLength(NotificationLimits.Body);
            e.Property(n => n.DedupKey).HasMaxLength(NotificationLimits.DedupKey);

            // Fast lookup of one user's newest notifications
            e.HasIndex(n => new { n.UserId, n.CreatedAt });

            // De-duplication. Postgres allows many rows with DedupKey = NULL and only blocks repeated real keys
            e.HasIndex(n => n.DedupKey).IsUnique();
        });
    }
}

// Maximum column lengths (shared by the DbContext and the message validator)
public static class NotificationLimits
{
    public const int Type = 40;
    public const int Title = 120;
    public const int Body = 500;
    public const int DedupKey = 120;
}
