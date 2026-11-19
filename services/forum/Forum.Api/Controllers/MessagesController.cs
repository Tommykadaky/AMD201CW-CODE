using Forum.Api.Data;
using Forum.Api.DTOs;
using Forum.Api.Messaging;
using Forum.Api.Models;
using Forum.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TreeO.Contracts.Events;

namespace Forum.Api.Controllers;

// Private messages between two users (e.g. asking an expert how to care for a plant).
// The app refreshes an open chat every few seconds (polling), no WebSocket needed.
[ApiController]
[Route("api/forum/messages")]
[Authorize]
public class MessagesController(
    ForumDbContext db,
    UserDirectory users,
    INotificationPublisher notifications) : ControllerBase
{
    private const int ThreadLimit = 200;

    // GET /api/forum/messages   -> inbox: one row per person you talked to, newest first
    [HttpGet]
    public async Task<ActionResult<List<ConversationDto>>> GetConversations()
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();

        var mine = await db.DirectMessages
            .Where(m => m.SenderId == me || m.RecipientId == me)
            .OrderByDescending(m => m.CreatedAt)
            .Take(1000)
            .Select(m => new { m.SenderId, m.RecipientId, m.Content, m.CreatedAt, m.ReadAt })
            .ToListAsync();

        var threads = mine
            .GroupBy(m => m.SenderId == me ? m.RecipientId : m.SenderId)
            .Select(g => new
            {
                OtherId = g.Key,
                Last = g.First(),   // already sorted newest first
                Unread = g.Count(m => m.RecipientId == me && m.ReadAt == null),
            })
            .ToList();

        var names = await users.LookupAsync(threads.Select(t => t.OtherId));

        return Ok(threads.Select(t =>
        {
            var info = names.GetValueOrDefault(t.OtherId) ?? new UserInfo("TreeO user", false);
            return new ConversationDto(t.OtherId, info.DisplayName, info.IsExpert,
                t.Last.Content, t.Last.CreatedAt, t.Last.SenderId == me, t.Unread);
        }).ToList());
    }

    // GET /api/forum/messages/unread-count   -> number for the badge on the chat icon
    [HttpGet("unread-count")]
    public async Task<ActionResult<UnreadCountDto>> GetUnreadCount()
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();
        return Ok(new UnreadCountDto(await db.DirectMessages.CountAsync(m => m.RecipientId == me && m.ReadAt == null)));
    }

    // GET /api/forum/messages/{otherId}   -> the conversation with one person (oldest first).
    // Opening it marks their messages to you as read.
    [HttpGet("{otherId:guid}")]
    public async Task<ActionResult<List<MessageDto>>> GetThread(Guid otherId)
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();

        var thread = await db.DirectMessages
            .Where(m => (m.SenderId == me && m.RecipientId == otherId) || (m.SenderId == otherId && m.RecipientId == me))
            .OrderByDescending(m => m.CreatedAt)
            .Take(ThreadLimit)
            .ToListAsync();

        var now = DateTime.UtcNow;
        var unread = thread.Where(m => m.RecipientId == me && m.ReadAt == null).ToList();
        if (unread.Count > 0)
        {
            foreach (var m in unread) m.ReadAt = now;
            await db.SaveChangesAsync();
        }

        return Ok(thread
            .OrderBy(m => m.CreatedAt)
            .Select(m => new MessageDto(m.Id, m.SenderId == me, m.Content, m.CreatedAt))
            .ToList());
    }

    // POST /api/forum/messages/{otherId}   { "content": "..." }
    [HttpPost("{otherId:guid}")]
    public async Task<ActionResult<MessageDto>> Send(Guid otherId, SendMessageRequest req)
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();
        if (otherId == me) return BadRequest(new ErrorResponse("You can't message yourself."));

        var content = req.Content.Trim();
        if (content.Length == 0) return BadRequest(new ErrorResponse("Your message can't be empty."));

        // Only people Forum knows (they posted, followed or messaged before) can receive messages
        if (await users.FindAsync(otherId) is null) return NotFound(new ErrorResponse("User not found."));

        // Only notify for the first unread message, so a burst of messages doesn't flood the bell
        var alreadyUnread = await db.DirectMessages.AnyAsync(m => m.SenderId == me && m.RecipientId == otherId && m.ReadAt == null);

        await users.TouchAsync(User);
        var message = new DirectMessage { SenderId = me, RecipientId = otherId, Content = content };
        db.DirectMessages.Add(message);
        await db.SaveChangesAsync();

        if (alreadyUnread) return Ok(new MessageDto(message.Id, true, message.Content, message.CreatedAt));

        // Tell the recipient through the Notification service (bell icon). Failing here never blocks the chat.
        var senderName = CurrentUser.Name(User);
        var preview = content.Length > 80 ? content[..80] + "…" : content;
        await notifications.PublishAsync(new NotificationRequested(
            UserId: otherId,
            Type: NotificationTypes.Message,
            Title: $"New message from {senderName}",
            Body: preview,
            Data: new Dictionary<string, string> { ["sender"] = senderName, ["senderId"] = me.ToString(), ["preview"] = preview },
            DedupKey: $"message:{message.Id}",
            OccurredAtUtc: message.CreatedAt));

        return Ok(new MessageDto(message.Id, true, message.Content, message.CreatedAt));
    }
}
