using System.Globalization;

namespace Reminder.Api.Services;

// Calls Open-Meteo (free, no API key needed): https://open-meteo.com
// The HttpClient (base address, timeout) is configured in Program.cs.
public class OpenMeteoClient(HttpClient http)
{
    // Returns the raw JSON. WeatherInterpreter.Parse reads it.
    public async Task<string> GetForecastJsonAsync(double latitude, double longitude, CancellationToken ct)
    {
        var lat = latitude.ToString("0.####", CultureInfo.InvariantCulture);
        var lon = longitude.ToString("0.####", CultureInfo.InvariantCulture);

        // current: weather now | daily: daily forecast | timezone=auto: days follow the local time of that place
        // Open-Meteo default units: degrees C, km/h
        var url =
            $"v1/forecast?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,relative_humidity_2m,apparent_temperature,is_day,weather_code,wind_speed_10m" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
            "&timezone=auto&forecast_days=3";

        using var response = await http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }
}
