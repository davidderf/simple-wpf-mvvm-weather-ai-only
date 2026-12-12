using WeatherApp.Models;

namespace WeatherApp.Services;

public interface IWeatherService
{
    /// <summary>Finds places whose name matches <paramref name="query"/>. Returns an empty list when nothing matches.</summary>
    Task<IReadOnlyList<GeoLocation>> SearchLocationsAsync(string query, CancellationToken cancellationToken = default);

    /// <summary>Gets current conditions plus a 7-day forecast for the given coordinates.</summary>
    Task<WeatherReport> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default);
}
