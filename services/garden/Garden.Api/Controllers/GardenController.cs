using System.Globalization;
using Garden.Api.Data;
using Garden.Api.DTOs;
using Garden.Api.Messaging;
using Garden.Api.Models;
using Garden.Api.Services;
using TreeO.Contracts.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Garden.Api.Controllers;

// Every API here needs a logged-in user (send the token). Each user only sees their own streak.
[ApiController]
[Route("api/garden")]
[Authorize]
public class GardenController(
    GardenDbContext db,
    INotificationPublisher publisher,
    IConfiguration config) : ControllerBase
{
    // The day changes at 00:00 Vietnam time (UTC+7). Set in appsettings.json: Streak:UtcOffsetHours
    private int UtcOffsetHours => config.GetValue("Streak:UtcOffsetHours", 7);

    // GET /api/garden/streak   -> current watering streak
    [HttpGet("streak")]
    public async Task<ActionResult<StreakDto>> GetStreak()
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();

        var today = StreakCalculator.TodayAt(DateTime.UtcNow, UtcOffsetHours);
        return Ok(await BuildStreakAsync(me, today));
    }

    // POST /api/garden/watering   -> record "watered today"
    // Watering several times a day still counts as one day. Reaching 3/7/14/30... days sends a notification.
    [HttpPost("watering")]
    public async Task<ActionResult<WateringResultDto>> RecordWatering()
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();

        var now = DateTime.UtcNow;
        var today = StreakCalculator.TodayAt(now, UtcOffsetHours);

        var row = await db.WateringDays.FindAsync(me, today);
        var firstTimeToday = row is null;
        if (row is null)
        {
            db.WateringDays.Add(new WateringDay { UserId = me, Date = today, Count = 1, LastWateredAtUtc = now });
        }
        else
        {
            row.Count++;
            row.LastWateredAtUtc = now;
        }

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException) when (firstTimeToday)
        {
            // Two requests at once both saw "no row for today": the other one saved first -> this is just an extra watering
            db.ChangeTracker.Clear();
            var existing = await db.WateringDays.FindAsync(me, today);
            if (existing is null) throw;
            existing.Count++;
            existing.LastWateredAtUtc = now;
            await db.SaveChangesAsync();
            firstTimeToday = false;
        }

        var streak = await BuildStreakAsync(me, today);

        // Notify only on the first watering of the day and only at a milestone
        var milestone = firstTimeToday && StreakCalculator.IsMilestone(streak.Current);
        if (milestone)
        {
            await publisher.PublishAsync(new NotificationRequested(
                UserId: me,
                Type: NotificationTypes.Streak,
                Title: $"{streak.Current}-day care streak!",
                Body: $"You've watered your plant {streak.Current} days in a row. Keep it up!",
                Data: new Dictionary<string, string> { ["days"] = streak.Current.ToString(CultureInfo.InvariantCulture) },
                DedupKey: $"streak:{me}:{Iso(today)}",
                OccurredAtUtc: now));
        }

        return Ok(new WateringResultDto(streak, firstTimeToday, milestone));
    }

    private async Task<StreakDto> BuildStreakAsync(Guid userId, DateOnly today)
    {
        var rows = await db.WateringDays.AsNoTracking().Where(w => w.UserId == userId).ToListAsync();
        var summary = StreakCalculator.Compute(rows.Select(r => r.Date), today);

        // Last 7 days, the last one is today
        var wateredSet = rows.Select(r => r.Date).ToHashSet();
        var week = Enumerable.Range(0, 7)
            .Select(i => today.AddDays(i - 6))
            .Select(d => new StreakDayDto(Iso(d), wateredSet.Contains(d)))
            .ToList();

        DateTime? lastAt = rows.Count > 0 ? rows.Max(r => r.LastWateredAtUtc) : null;

        return new StreakDto(
            summary.Current,
            summary.Longest,
            summary.WateredToday,
            summary.AtRisk,
            summary.TotalDays,
            summary.LastWateredDate is DateOnly last ? Iso(last) : null,
            lastAt,
            week);
    }

    // Always yyyy-MM-dd, independent of the server's language/calendar
    private static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
