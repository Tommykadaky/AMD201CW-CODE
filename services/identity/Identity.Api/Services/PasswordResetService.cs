using System.Security.Cryptography;
using Identity.Api.Data;
using Identity.Api.DTOs;
using Identity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Services;

// Forgot password:
// 1. RequestAsync: the user enters an email -> create a 6-digit code and email it
// 2. ResetAsync: the user enters email + code + new password -> change the password and log in
public class PasswordResetService(
    IdentityDbContext db,
    AuthService auth,
    IEmailSender email,
    ILogger<PasswordResetService> logger)
{
    private static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const int MaxAttempts = 5;
    private const string InvalidCode = "The code is wrong or has expired.";

    public async Task RequestAsync(string rawEmail)
    {
        var emailAddress = rawEmail.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == emailAddress);

        // Unknown email: still quietly report success,
        // so strangers cannot use this to find out which emails are registered
        if (user is null) return;

        var now = DateTime.UtcNow;
        var active = await db.PasswordResetCodes
            .Where(c => c.UserId == user.Id && c.UsedAt == null && c.ExpiresAt > now)
            .ToListAsync();

        // Anti-spam: at most one new code every 60 seconds
        if (active.Any(c => now - c.CreatedAt < ResendCooldown)) return;

        // Older codes are cancelled; only the newest one works
        foreach (var old in active) old.UsedAt = now;

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        db.PasswordResetCodes.Add(new PasswordResetCode
        {
            UserId = user.Id,
            CodeHash = BCrypt.Net.BCrypt.HashPassword(code),
            ExpiresAt = now.Add(CodeLifetime),
        });
        await db.SaveChangesAsync();

        try
        {
            await email.SendAsync(
                user.Email,
                "TreeO - Mã đặt lại mật khẩu / Password reset code",
                $"Xin chào {user.DisplayName},\n\n" +
                $"Mã đặt lại mật khẩu TreeO của bạn là: {code}\n" +
                "Mã có hiệu lực trong 15 phút. Nếu bạn không yêu cầu, hãy bỏ qua email này.\n\n" +
                $"Your TreeO password reset code is: {code}\n" +
                "It expires in 15 minutes. If you didn't ask for it, ignore this email.");
        }
        catch (Exception ex)
        {
            // Sending failed (wrong Smtp settings...): log it, do not show details to the user
            logger.LogError(ex, "Could not send the password reset email to {Email}", user.Email);
        }
    }

    public async Task<AuthResponse> ResetAsync(ResetPasswordRequest req)
    {
        var emailAddress = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Email == emailAddress)
            ?? throw new AuthException(InvalidCode, 400);

        var now = DateTime.UtcNow;
        var reset = await db.PasswordResetCodes
            .Where(c => c.UserId == user.Id && c.UsedAt == null && c.ExpiresAt > now)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefaultAsync()
            ?? throw new AuthException(InvalidCode, 400);

        if (!BCrypt.Net.BCrypt.Verify(req.Code.Trim(), reset.CodeHash))
        {
            reset.FailedAttempts++;
            // More than 5 wrong tries -> cancel the code, a new one is needed (stops guessing 000000-999999)
            if (reset.FailedAttempts >= MaxAttempts)
            {
                reset.UsedAt = now;
                await db.SaveChangesAsync();
                throw new AuthException("Too many wrong attempts. Please request a new code.", 400);
            }
            await db.SaveChangesAsync();
            throw new AuthException(InvalidCode, 400);
        }

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
        reset.UsedAt = now;

        // Log out every device that used the old password
        foreach (var token in user.RefreshTokens.Where(t => t.RevokedAt == null))
            token.RevokedAt = now;

        await db.SaveChangesAsync();
        return await auth.IssueTokensAsync(user);
    }
}
