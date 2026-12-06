using Identity.Api.Data;
using Identity.Api.DTOs;
using Identity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Services;

// Business error with a friendly message for the app
public class AuthException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public class AuthService(IdentityDbContext db, JwtTokenService jwt)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new AuthException("This email is already registered. Log in or use another email.", 409);

        var user = new User
        {
            Email = email,
            DisplayName = req.DisplayName.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.Password),
            Role = Roles.User,   // Public sign-up is always User; Admins are only created by the system
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        return await IssueTokensAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        // Same message in both cases so it does not reveal which emails exist
        if (user is null || !BCrypt.Net.BCrypt.Verify(req.Password, user.PasswordHash))
            throw new AuthException("Incorrect email or password.", 401);

        return await IssueTokensAsync(user);
    }

    // Use the old refresh token to get a new pair of tokens (the old one is revoked)
    public async Task<AuthResponse> RefreshAsync(string refreshToken)
    {
        var stored = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.Token == refreshToken);

        if (stored is null || stored.RevokedAt != null || stored.ExpiresAt <= DateTime.UtcNow)
            throw new AuthException("Your session has expired. Please log in again.", 401);

        stored.RevokedAt = DateTime.UtcNow;
        return await IssueTokensAsync(stored.User);
    }

    // Logout: revoke the refresh token so it can no longer be used
    public async Task LogoutAsync(string refreshToken)
    {
        var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.Token == refreshToken);
        if (stored is not null && stored.RevokedAt == null)
        {
            stored.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }
    }

    // Change password: the old password must be correct. Afterwards ALL refresh tokens are revoked
    // (other logged-in devices are logged out), then new tokens are issued for this device.
    public async Task<AuthResponse> ChangePasswordAsync(Guid userId, ChangePasswordRequest req)
    {
        var user = await db.Users.Include(u => u.RefreshTokens).FirstOrDefaultAsync(u => u.Id == userId)
            ?? throw new AuthException("Account not found.", 404);

        if (!BCrypt.Net.BCrypt.Verify(req.CurrentPassword, user.PasswordHash))
            throw new AuthException("Your current password is incorrect.", 400);

        if (req.CurrentPassword == req.NewPassword)
            throw new AuthException("Your new password must be different from the current one.", 400);

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);

        var now = DateTime.UtcNow;
        foreach (var token in user.RefreshTokens.Where(t => t.RevokedAt == null))
            token.RevokedAt = now;

        await db.SaveChangesAsync();
        return await IssueTokensAsync(user);
    }

    // Issue a new access token + refresh token (shared by login, register, change/reset password)
    public async Task<AuthResponse> IssueTokensAsync(User user)
    {
        var (accessToken, expiresAt) = jwt.CreateAccessToken(user);
        var refresh = jwt.CreateRefreshToken(user.Id);

        db.RefreshTokens.Add(refresh);
        await db.SaveChangesAsync();

        return new AuthResponse(accessToken, refresh.Token, expiresAt, ToDto(user));
    }

    public static UserDto ToDto(User u) => new(u.Id, u.Email, u.DisplayName, u.Role);
}
