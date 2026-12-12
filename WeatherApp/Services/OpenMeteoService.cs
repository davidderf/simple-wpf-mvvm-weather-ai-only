using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using WeatherApp.Models;

namespace WeatherApp.Services;

/// <summary>
/// Talks to the free Open-Meteo APIs (no API key needed).
/// Geocoding: https://open-meteo.com/en/docs/geocoding-api
/// Forecast:  https://open-meteo.com/en/docs
/// </summary>
public sealed class OpenMeteoService(HttpClient http) : IWeatherService
{
    private const string GeocodingUrl = "https://geocoding-api.open-meteo.com/v1/search";
    private const string ForecastUrl = "https://api.open-meteo.com/v1/forecast";

    public async Task<IReadOnlyList<GeoLocation>> SearchLocationsAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return [];

        var url = $"{GeocodingUrl}?name={Uri.EscapeDataString(query.Trim())}&count=10&language=en&format=json";
        var response = await http.GetFromJsonAsync<GeocodingResponse>(url, cancellationToken);

        return response?.Results?
            .Select(r => new GeoLocation(r.Name, r.Admin1, r.Country, r.Latitude, r.Longitude))
            .ToList() ?? [];
    }

    public async Task<WeatherReport> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
    {
        // Invariant culture so coordinates always use "." even on PCs set to e.g. German.
        var lat = latitude.ToString(CultureInfo.InvariantCulture);
        var lon = longitude.ToString(CultureInfo.InvariantCulture);
        var url =
            $"{ForecastUrl}?latitude={lat}&longitude={lon}" +
            "&current=temperature_2m,relative_humidity_2m,apparent_temperature,is_day,weather_code,wind_speed_10m,wind_direction_10m" +
            "&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max" +
            "&timezone=auto&forecast_days=7";

        var response = await http.GetFromJsonAsync<ForecastResponse>(url, cancellationToken)
            ?? throw new InvalidDataException("The weather service returned an empty response.");

        return Map(response);
    }

    private static WeatherReport Map(ForecastResponse response)
    {
        var c = response.Current ?? throw new InvalidDataException("The weather service response had no current conditions.");
        var d = response.Daily ?? throw new InvalidDataException("The weather service response had no daily forecast.");

        var current = new CurrentConditions(
            LocalTime: DateTime.Parse(c.Time, CultureInfo.InvariantCulture),
            TemperatureC: c.Temperature,
            FeelsLikeC: c.ApparentTemperature,
            HumidityPercent: c.RelativeHumidity,
            WindSpeedKmh: c.WindSpeed,
            WindDirectionDegrees: c.WindDirection,
            WeatherCode: c.WeatherCode,
            IsDay: c.IsDay == 1);

        var days = new List<DailyForecast>();
        for (var i = 0; i < d.Time.Length; i++)
        {
            days.Add(new DailyForecast(
                Date: DateOnly.Parse(d.Time[i], CultureInfo.InvariantCulture),
                WeatherCode: d.WeatherCode.ElementAtOrDefault(i) ?? 0,
                HighC: d.TemperatureMax.ElementAtOrDefault(i) ?? double.NaN,
                LowC: d.TemperatureMin.ElementAtOrDefault(i) ?? double.NaN,
                PrecipitationChancePercent: d.PrecipitationProbabilityMax.ElementAtOrDefault(i)));
        }

        return new WeatherReport(current, days);
    }

    // ---- JSON shapes returned by Open-Meteo ----

    private sealed class GeocodingResponse
    {
        [JsonPropertyName("results")] public List<GeocodingResult>? Results { get; set; }
    }

    private sealed class GeocodingResult
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("latitude")] public double Latitude { get; set; }
        [JsonPropertyName("longitude")] public double Longitude { get; set; }
        [JsonPropertyName("country")] public string? Country { get; set; }
        [JsonPropertyName("admin1")] public string? Admin1 { get; set; }
    }

    private sealed class ForecastResponse
    {
        [JsonPropertyName("current")] public CurrentBlock? Current { get; set; }
        [JsonPropertyName("daily")] public DailyBlock? Daily { get; set; }
    }

    private sealed class CurrentBlock
    {
        [JsonPropertyName("time")] public string Time { get; set; } = "";
        [JsonPropertyName("temperature_2m")] public double Temperature { get; set; }
        [JsonPropertyName("relative_humidity_2m")] public int RelativeHumidity { get; set; }
        [JsonPropertyName("apparent_temperature")] public double ApparentTemperature { get; set; }
        [JsonPropertyName("is_day")] public int IsDay { get; set; }
        [JsonPropertyName("weather_code")] public int WeatherCode { get; set; }
        [JsonPropertyName("wind_speed_10m")] public double WindSpeed { get; set; }
        [JsonPropertyName("wind_direction_10m")] public int WindDirection { get; set; }
    }

    private sealed class DailyBlock
    {
        [JsonPropertyName("time")] public string[] Time { get; set; } = [];
        [JsonPropertyName("weather_code")] public int?[] WeatherCode { get; set; } = [];
        [JsonPropertyName("temperature_2m_max")] public double?[] TemperatureMax { get; set; } = [];
        [JsonPropertyName("temperature_2m_min")] public double?[] TemperatureMin { get; set; } = [];
        [JsonPropertyName("precipitation_probability_max")] public int?[] PrecipitationProbabilityMax { get; set; } = [];
    }
}
