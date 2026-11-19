using Forum.Api.Data;
using Forum.Api.DTOs;
using Forum.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forum.Api.Controllers;

// User profiles: who someone is, how many people follow them, how many posts they wrote.
// The user's posts come from GET /api/forum/posts?authorId={id}.
[ApiController]
[Route("api/forum/users")]
[Authorize]
public class ProfilesController(ForumDbContext db, UserDirectory users) : ControllerBase
{
    // GET /api/forum/users/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProfileDto>> GetProfile(Guid id)
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();

        // Opening your own profile also saves your current name, so it shows even before you post
        if (id == me)
        {
            await users.TouchAsync(User);
            await db.SaveChangesAsync();
        }

        var info = await users.FindAsync(id);
        if (info is null) return NotFound(new ErrorResponse("User not found."));

        var profile = new ProfileDto(
            UserId: id,
            DisplayName: info.DisplayName,
            IsExpert: info.IsExpert,
            IsMe: id == me,
            FollowedByMe: await db.Follows.AnyAsync(f => f.FollowerId == me && f.FolloweeId == id),
            FollowerCount: await db.Follows.CountAsync(f => f.FolloweeId == id),
            FollowingCount: await db.Follows.CountAsync(f => f.FollowerId == id),
            PostCount: await db.Posts.CountAsync(p => p.AuthorId == id),
            LikesReceived: await db.PostLikes.CountAsync(l => l.Post.AuthorId == id));

        return Ok(profile);
    }
}
