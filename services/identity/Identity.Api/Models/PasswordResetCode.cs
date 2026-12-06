namespace Identity.Api.Models;

// 6-digit code to reset a forgotten password.
// Only the hash is stored (like a password), valid for 15 minutes, at most 5 wrong tries.
public class PasswordResetCode
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public string CodeHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public int FailedAttempts { get; set; }
    public DateTime? UsedAt { get; set; }      // Used, or cancelled because a newer code exists
}
