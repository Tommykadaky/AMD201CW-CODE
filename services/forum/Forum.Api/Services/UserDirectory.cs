using System.Security.Claims;
using Forum.Api.Data;
using Forum.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Forum.Api.Services;

public record UserInfo(string DisplayName, bool IsExpert);

// Keeps Forum's copy of user names/roles up to date and looks them up.
// Database-per-service: Forum does not read Identity's Users table, it learns names from tokens.
public class UserDirectory(ForumDbContext db)
{
    // Save or refresh the caller's name and role from their token. Call before SaveChangesAsync.
    public async Task TouchAsync(ClaimsPrincipal principal)
    {
        if (CurrentUser.Id(principal) is not Guid id) return;

        var name = CurrentUser.Name(principal);
        var role = CurrentUser.Role(principal);
        var user = await db.ForumUsers.FindAsync(id);

        if (user is null)
        {
            db.ForumUsers.Add(new ForumUser { Id = id, DisplayName = name, Role = role });
        }
        else if (user.DisplayName != name || user.Role != role)
        {
            user.DisplayName = name;
            user.Role = role;
            user.UpdatedAt = DateTime.UtcNow;
        }
    }

    // Names for a set of users. Falls back to the name on the user's latest post
    // (covers sample authors and anyone who posted before profiles existed).
    public async Task<Dictionary<Guid, UserInfo>> LookupAsync(IEnumerable<Guid> ids)
    {
        var wanted = ids.Distinct().ToList();
        var result = await db.ForumUsers
            .Where(u => wanted.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new UserInfo(u.DisplayName, u.Role == "Expert"));

        var missing = wanted.Where(id => !result.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            // Newest first, so the first row seen for each author is their latest name
            var fromPosts = await db.Posts
                .Where(p => missing.Contains(p.AuthorId))
                .OrderByDescending(p => p.CreatedAt)
                .Select(p => new { p.AuthorId, p.AuthorName, p.AuthorRole })
                .ToListAsync();

            foreach (var p in fromPosts)
                result.TryAdd(p.AuthorId, new UserInfo(p.AuthorName, p.AuthorRole == "Expert"));
        }

        return result;
    }

    public async Task<UserInfo?> FindAsync(Guid id) =>
        (await LookupAsync([id])).GetValueOrDefault(id);
}
