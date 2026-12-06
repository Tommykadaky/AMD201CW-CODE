namespace Garden.Api.DTOs;

// One dot in the 7-day row (Duolingo style): Watered = true on days with watering
public record StreakDayDto(string Date, bool Watered);

// Watering streak data sent to the app
//   Current         days in a row so far (if not watered today but watered yesterday, the streak still holds)
//   Longest         longest streak ever
//   WateredToday    whether watered today
//   AtRisk          streak exists but not watered today -> it is lost at midnight
//   TotalDays       total days watered
//   LastWateredDate last watering day (yyyy-MM-dd) or null
//   Week            last 7 days, the last one is today
public record StreakDto(
    int Current,
    int Longest,
    bool WateredToday,
    bool AtRisk,
    int TotalDays,
    string? LastWateredDate,
    DateTime? LastWateredAtUtc,
    List<StreakDayDto> Week);

// Result after tapping "Water now"
//   FirstTimeToday    first watering of the day (a new day joins the streak)
//   MilestoneReached  just reached a milestone (3, 7, 14, 30... days) -> notification sent through RabbitMQ
public record WateringResultDto(StreakDto Streak, bool FirstTimeToday, bool MilestoneReached);

// App doc loi tu truong "message" (giong Identity va Forum)
public record ErrorResponse(string Message);
