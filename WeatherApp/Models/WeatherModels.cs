namespace WeatherApp.Models;

/// <summary>A place returned by the geocoding search.</summary>
public sealed record GeoLocation(
    string Name,
    string? Region,
    string? Country,
    double Latitude,
    double Longitude)
{
    /// <summary>e.g. "Springfield, Illinois, United States".</summary>
    public string DisplayName =>
        string.Join(", ", new[] { Name, Region, Country }
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Distinct(StringComparer.OrdinalIgnoreCase));
}

/// <summary>Current conditions. Values are always metric (°C, km/h); the UI converts.</summary>
public sealed record CurrentConditions(
    DateTime LocalTime,
    double TemperatureC,
    double FeelsLikeC,
    int HumidityPercent,
    double WindSpeedKmh,
    int WindDirectionDegrees,
    int WeatherCode,
    bool IsDay);

/// <summary>One day of the forecast, in the location's local calendar.</summary>
public sealed record DailyForecast(
    DateOnly Date,
    int WeatherCode,
    double HighC,
    double LowC,
    int? PrecipitationChancePercent);

public sealed record WeatherReport(CurrentConditions Current, IReadOnlyList<DailyForecast> Days);

public enum TemperatureUnit
{
    Fahrenheit,
    Celsius,
}
