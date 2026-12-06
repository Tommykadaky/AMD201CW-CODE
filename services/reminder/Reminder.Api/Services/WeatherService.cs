using Microsoft.Extensions.Caching.Memory;
using Reminder.Api.DTOs;

namespace Reminder.Api.Services;

// Gets the weather (cached in memory) so Open-Meteo is not called every time a user opens the app.
public class WeatherService(OpenMeteoClient client, IMemoryCache cache, IConfiguration config)
{
    public async Task<WeatherReportDto> GetAsync(
        double latitude, double longitude, string locationName, CancellationToken ct)
    {
        var key = WeatherInterpreter.CacheKey(latitude, longitude);

        if (!cache.TryGetValue(key, out WeatherReportDto? report) || report is null)
        {
            var threshold = config.GetValue("Weather:HeatwaveThresholdC", 35.0);
            var json = await client.GetForecastJsonAsync(latitude, longitude, ct);
            report = WeatherInterpreter.Parse(json, locationName, latitude, longitude, threshold, DateTime.UtcNow);

            var minutes = config.GetValue("Weather:CacheMinutes", 10);
            cache.Set(key, report, TimeSpan.FromMinutes(minutes));
        }

        // Place name follows the caller, not the cached copy
        return report with { LocationName = locationName };
    }
}
