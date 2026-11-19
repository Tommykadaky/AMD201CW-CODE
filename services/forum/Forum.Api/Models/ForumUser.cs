namespace Forum.Api.Models;

// Forum's own copy of a user's public info (name + role), so profiles and chats can show names.
// Forum never reads Identity's database: this row is filled from the login token
// every time the user posts, follows or sends a message (see UserDirectory.TouchAsync).
public class ForumUser
{
    public Guid Id { get; set; }                       // same id as in Identity (the "sub" claim)
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "User";         // "Expert" -> Verified Expert badge
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
