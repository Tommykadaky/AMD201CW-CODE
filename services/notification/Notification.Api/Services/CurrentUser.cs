using System.Security.Claims;

namespace Notification.Api.Services;

// Reads the caller's id from the token (issued by the Identity service).
// Same as Forum: no call to Identity, the token's signature proves it is genuine.
public static class CurrentUser
{
    public static Guid? Id(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(id, out var guid) ? guid : null;
    }
}
