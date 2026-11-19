namespace Forum.Api.Models;

// One private message from one user to another (e.g. asking an expert for plant care tips)
public class DirectMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid SenderId { get; set; }
    public Guid RecipientId { get; set; }
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }              // null = the recipient has not opened the chat yet
}
