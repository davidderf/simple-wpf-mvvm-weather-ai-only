using System.Net;
using System.Net.Http;
using System.Text;
using WeatherApp.Models;
using WeatherApp.Services;

namespace WeatherApp.Tests;

public class OpenMeteoServiceTests
{
    /// <summary>Answers every request with fixed JSON and remembers the URL it was asked for.</summary>
    private sealed class StubHandler(string json) : HttpMessageHandler
    {
        public Uri? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json"),
            });
        }
    }

    [Fact]
    public async Task Parses_geocoding_results()
    {
        const string json = """
            {"results":[
              {"id":1,"name":"Springfield","latitude":39.80,"longitude":-89.64,"country":"United States","admin1":"Illinois"},
              {"id":2,"name":"Springfield","latitude":37.21,"longitude":-93.29,"country":"United States","admin1":"Missouri"}
            ]}
            """;
        var handler = new StubHandler(json);
        var service = new OpenMeteoService(new HttpClient(handler));

        var results = await service.SearchLocationsAsync("Springfield");

        Assert.Equal(2, results.Count);
        Assert.Equal("Springfield, Illinois, United States", results[0].DisplayName);
        Assert.Equal(-93.29, results[1].Longitude);
        Assert.Contains("name=Springfield", handler.LastRequest!.Query);
    }

    [Fact]
    public async Task No_geocoding_results_returns_empty_list()
    {
        var service = new OpenMeteoService(new HttpClient(new StubHandler("""{"generationtime_ms":0.5}""")));
        Assert.Empty(await service.SearchLocationsAsync("Qwertyuiop"));
    }

    [Fact]
    public async Task Parses_forecast_including_missing_values()
    {
        const string json = """
            {
              "current":{"time":"2026-12-11T14:15","temperature_2m":5.4,"relative_humidity_2m":71,
                         "apparent_temperature":2.1,"is_day":1,"weather_code":2,"wind_speed_10m":12.3,"wind_direction_10m":225},
              "daily":{"time":["2026-12-11","2026-12-12"],"weather_code":[2,61],
                       "temperature_2m_max":[7.0,9.5],"temperature_2m_min":[1.0,null],
                       "precipitation_probability_max":[10,null]}
            }
            """;
        var handler = new StubHandler(json);
        var service = new OpenMeteoService(new HttpClient(handler));

        var report = await service.GetForecastAsync(48.85, 2.35);

        Assert.Equal(5.4, report.Current.TemperatureC);
        Assert.Equal(71, report.Current.HumidityPercent);
        Assert.True(report.Current.IsDay);
        Assert.Equal(new DateTime(2026, 12, 11, 14, 15, 0), report.Current.LocalTime);
        Assert.Equal(2, report.Days.Count);
        Assert.Equal(new DateOnly(2026, 12, 12), report.Days[1].Date);
        Assert.True(double.IsNaN(report.Days[1].LowC));
        Assert.Null(report.Days[1].PrecipitationChancePercent);
        // Coordinates must use a dot as the decimal separator whatever the PC's language is.
        Assert.Contains("latitude=48.85", handler.LastRequest!.Query);
    }
}

public class FormattingTests
{
    [Theory]
    [InlineData(0, TemperatureUnit.Fahrenheit, "32°")]
    [InlineData(100, TemperatureUnit.Fahrenheit, "212°")]
    [InlineData(-40, TemperatureUnit.Celsius, "-40°")]
    [InlineData(-0.3, TemperatureUnit.Celsius, "0°")]
    [InlineData(21.5, TemperatureUnit.Celsius, "22°")]
    public void Formats_temperature(double celsius, TemperatureUnit unit, string expected) =>
        Assert.Equal(expected, UnitFormatter.Temperature(celsius, unit));

    [Fact]
    public void Missing_temperature_shows_dash() =>
        Assert.Equal("–", UnitFormatter.Temperature(double.NaN, TemperatureUnit.Celsius));

    [Theory]
    [InlineData(0, "N")]
    [InlineData(44, "NE")]
    [InlineData(180, "S")]
    [InlineData(350, "N")]
    [InlineData(270, "W")]
    public void Converts_degrees_to_compass(int degrees, string expected) =>
        Assert.Equal(expected, UnitFormatter.CompassDirection(degrees));

    [Fact]
    public void Wind_speed_in_each_unit()
    {
        Assert.Equal("16 mph", UnitFormatter.WindSpeed(25, TemperatureUnit.Fahrenheit));
        Assert.Equal("25 km/h", UnitFormatter.WindSpeed(25, TemperatureUnit.Celsius));
    }

    [Fact]
    public void Every_documented_weather_code_has_a_description()
    {
        int[] codes = [0, 1, 2, 3, 45, 48, 51, 53, 55, 56, 57, 61, 63, 65, 66, 67, 71, 73, 75, 77, 80, 81, 82, 85, 86, 95, 96, 99];
        Assert.All(codes, code => Assert.NotEqual("Unknown", WeatherCodes.Describe(code).Description));
    }
}
