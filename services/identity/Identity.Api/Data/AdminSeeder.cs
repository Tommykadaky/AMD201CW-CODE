using Identity.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api.Data;

// Creates one Admin account when the service starts (if there is none yet).
// Email and password come from the "SeedAdmin" section in appsettings.
public static class AdminSeeder
{
    public static async Task SeedAsync(IdentityDbContext db, IConfiguration config, ILogger logger)
    {
        var email = config["SeedAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = config["SeedAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SeedAdmin is not configured, skipping the Admin account.");
            return;
        }

        if (await db.Users.AnyAsync(u => u.Email == email)) return;

        db.Users.Add(new User
        {
            Email = email,
            DisplayName = "Admin",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = Roles.Admin,
        });
        await db.SaveChangesAsync();
        logger.LogInformation("Admin {Email} created.", email);
    }
}
