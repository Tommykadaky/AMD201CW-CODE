namespace Notification.Api.Models;

// One notification for one user (shown under the bell in the app).
// Named UserNotification (not "Notification") to avoid clashing with the Notification.Api namespace.
public class UserNotification
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }                 // recipient ("sub" claim in the token)
    public string Type { get; set; } = "";           // heatwave | streak | pump | ...
    public string Title { get; set; } = "";          // English fallback text
    public string Body { get; set; } = "";
    public string? DataJson { get; set; }            // values for the translation, stored as JSON {"maxTemp":"36"}

    // De-duplication: the same DedupKey is stored only once (e.g. "heatwave:<userId>:2026-11-08")
    public string? DedupKey { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }            // null = chua doc
}
