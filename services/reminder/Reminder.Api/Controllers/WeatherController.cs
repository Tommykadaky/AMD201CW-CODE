using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using TreeO.Contracts.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reminder.Api.DTOs;
using Reminder.Api.Messaging;
using Reminder.Api.Services;

namespace Reminder.Api.Controllers;

// Needs a logged-in user (send the token) because this API also sends heatwave alerts to the caller.
[ApiController]
[Route("api/weather")]
[Authorize]
public class WeatherController(
    WeatherService weather,
    INotificationPublisher publisher,
    IConfiguration config,
    ILogger<WeatherController> logger) : ControllerBase
{
    // Remember heatwave alerts already sent (per user + day) so they are not resent on every app open.
    // If this is lost on restart, the Notification service still blocks duplicates with the DedupKey.
    private static readonly ConcurrentDictionary<string, byte> SentAlerts = new();

    // GET /api/weather                         -> thoi tiet o dia diem mac dinh (TP.HCM)
    // GET /api/weather?lat=21.03&lon=105.85&name=Ha%20Noi
    [HttpGet]
    public async Task<ActionResult<WeatherReportDto>> Get(
        [FromQuery] double? lat, [FromQuery] double? lon, [FromQuery] string? name, CancellationToken ct)
    {
        if (CurrentUser.Id(User) is not Guid me) return Unauthorized();

        var latitude = lat ?? config.GetValue("Weather:DefaultLatitude", 10.8231);
        var longitude = lon ?? config.GetValue("Weather:DefaultLongitude", 106.6297);
        if (double.IsNaN(latitude) || double.IsNaN(longitude) ||
            latitude is < -90 or > 90 || longitude is < -180 or > 180)
        {
            return BadRequest(new ErrorResponse("Invalid coordinates."));
        }

        var trimmed = (name ?? "").Trim();
        var locationName = trimmed.Length == 0
            ? config["Weather:DefaultName"] ?? "Ho Chi Minh City"
            : trimmed[..Math.Min(trimmed.Length, 80)];

        WeatherReportDto report;
        try
        {
            report = await weather.GetAsync(latitude, longitude, locationName, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested &&
                                   ex is HttpRequestException or TaskCanceledException or InvalidOperationException or JsonException)
        {
            logger.LogWarning("Could not get the weather: {Message}", ex.Message);
            return StatusCode(502, new ErrorResponse("Weather data is unavailable right now. Please try again in a moment."));
        }

        SendHeatwaveAlertIfNeeded(me, report);
        return Ok(report);
    }

    // Heatwave forecast for tomorrow -> send one notification through RabbitMQ (once per user per day)
    private void SendHeatwaveAlertIfNeeded(Guid userId, WeatherReportDto report)
    {
        if (!report.Heatwave.Tomorrow || report.Forecast.Count < 2) return;

        var tomorrow = report.Forecast[1];
        var dedupKey = $"heatwave:{userId}:{tomorrow.Date}";
        if (!SentAlerts.TryAdd(dedupKey, 0)) return;
        if (SentAlerts.Count > 5000) SentAlerts.Clear();   // tranh phinh bo nho khi chay lau

        var maxTemp = (report.Heatwave.TomorrowMaxC ?? tomorrow.MaxC).ToString("0.#", CultureInfo.InvariantCulture);
        var message = new NotificationRequested(
            UserId: userId,
            Type: NotificationTypes.Heatwave,
            Title: "Heatwave tomorrow",
            Body: $"Up to {maxTemp}°C expected in {report.LocationName}. Water your plants a bit more.",
            Data: new Dictionary<string, string>
            {
                ["maxTemp"] = maxTemp,
                ["date"] = tomorrow.Date,
                ["location"] = report.LocationName,
            },
            DedupKey: dedupKey,
            OccurredAtUtc: DateTime.UtcNow);

        // Do not wait for the send before returning the weather (a slow/down RabbitMQ must not slow the screen).
        // PublishAsync never throws; if sending failed, remove the key so the next app open tries again.
        _ = publisher.PublishAsync(message, CancellationToken.None).ContinueWith(
            t =>
            {
                if (t.IsFaulted || !t.Result) SentAlerts.TryRemove(dedupKey, out _);
            },
            TaskScheduler.Default);
    }
}
