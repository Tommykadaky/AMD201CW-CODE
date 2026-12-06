namespace Garden.Api.Services;

// Works out the watering streak from the list of watering days.
// Pure functions (no database, no system clock) so they can be unit tested.
public record StreakSummary(
    int Current,
    int Longest,
    bool WateredToday,
    bool AtRisk,
    int TotalDays,
    DateOnly? LastWateredDate);

public static class StreakCalculator
{
    // Milestones that send a congratulation notification
    private static readonly int[] Milestones = [3, 7, 14, 30, 60, 100, 200, 365];

    public static bool IsMilestone(int streakDays) => Array.IndexOf(Milestones, streakDays) >= 0;

    // "Today" in local time = UTC plus utcOffsetHours (Vietnam = 7)
    public static DateOnly TodayAt(DateTime utcNow, int utcOffsetHours) =>
        DateOnly.FromDateTime(utcNow.AddHours(utcOffsetHours));

    public static StreakSummary Compute(IEnumerable<DateOnly> wateredDays, DateOnly today)
    {
        // Drop duplicate days and future days (wrong clock)
        var days = wateredDays.Where(d => d <= today).Distinct().OrderBy(d => d).ToList();
        var set = days.ToHashSet();
        var wateredToday = set.Contains(today);

        // Current streak: count back from today (if watered today) or from yesterday.
        // Not watered today: the streak STILL holds until the day ends, like Duolingo.
        var cursor = wateredToday ? today : today.AddDays(-1);
        var current = 0;
        while (set.Contains(cursor))
        {
            current++;
            cursor = cursor.AddDays(-1);
        }

        // Longest streak: walk the days in order and keep adding while each day follows the previous one
        var longest = 0;
        var run = 0;
        DateOnly? previous = null;
        foreach (var day in days)
        {
            run = previous is DateOnly p && day == p.AddDays(1) ? run + 1 : 1;
            longest = Math.Max(longest, run);
            previous = day;
        }

        return new StreakSummary(
            Current: current,
            Longest: longest,
            WateredToday: wateredToday,
            AtRisk: !wateredToday && current > 0,
            TotalDays: days.Count,
            LastWateredDate: days.Count > 0 ? days[^1] : (DateOnly?)null);
    }
}
