namespace Reminder.Api.DTOs;

// Current weather
//   Condition: ma ngan gon (clear, partly_cloudy, rain...) de app tu dich va chon icon
public record CurrentWeatherDto(
    double TemperatureC,
    double FeelsLikeC,
    int HumidityPercent,
    double WindKmh,
    string Condition,
    bool IsDay);

// One day's forecast
public record DailyWeatherDto(
    string Date,
    double MinC,
    double MaxC,
    int RainChancePercent,
    string Condition);

// Heatwave alert (days >= ThresholdC degrees C, from Weather:HeatwaveThresholdC)
public record HeatwaveDto(
    bool Today,
    bool Tomorrow,
    double ThresholdC,
    double? TomorrowMaxC);

// Data returned to the app
public record WeatherReportDto(
    string LocationName,
    double Latitude,
    double Longitude,
    DateTime FetchedAtUtc,
    CurrentWeatherDto Current,
    List<DailyWeatherDto> Forecast,   // day 0 = today, day 1 = tomorrow...
    HeatwaveDto Heatwave);

// App doc loi tu truong "message" (giong Identity va Forum)
public record ErrorResponse(string Message);
