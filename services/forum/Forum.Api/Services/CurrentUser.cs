using System.Security.Claims;

namespace Forum.Api.Services;

// Reads the caller's details from the token (issued by the Identity service).
// Forum does not need to ask Identity: the token's signature proves it is genuine.
public static class CurrentUser
{
    public static Guid? Id(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(id, out var guid) ? guid : null;
    }

    public static string Name(ClaimsPrincipal user) =>
        user.FindFirstValue("name") ?? user.FindFirstValue(ClaimTypes.Name) ?? "TreeO user";

    public static string Role(ClaimsPrincipal user) =>
        user.IsInRole("Admin") ? "Admin" : user.IsInRole("Expert") ? "Expert" : "User";
}
