namespace Garden.Api.Models;

// One row = one day the user watered (several waterings a day are still one row).
// The watering streak = number of consecutive days with a row in this table.
public class WateringDay
{
    public Guid UserId { get; set; }                 // claim "sub" trong token
    public DateOnly Date { get; set; }               // date in Vietnam time (UTC+7), see Streak:UtcOffsetHours
    public int Count { get; set; } = 1;              // number of waterings that day
    public DateTime LastWateredAtUtc { get; set; } = DateTime.UtcNow;
}
