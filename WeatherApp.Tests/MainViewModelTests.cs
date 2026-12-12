using System.Net.Http;
using WeatherApp.Models;
using WeatherApp.Services;
using WeatherApp.ViewModels;

namespace WeatherApp.Tests;

public class MainViewModelTests
{
    private static readonly GeoLocation Paris = new("Paris", "Île-de-France", "France", 48.85, 2.35);
    private static readonly GeoLocation ParisTexas = new("Paris", "Texas", "United States", 33.66, -95.55);

    private static WeatherReport SampleReport(double tempC = 0) => new(
        new CurrentConditions(new DateTime(2026, 12, 11, 14, 0, 0), tempC, tempC - 2, 80, 10, 270, 3, IsDay: true),
        Enumerable.Range(0, 7)
            .Select(i => new DailyForecast(new DateOnly(2026, 12, 11).AddDays(i), 61, 10, 0, 40))
            .ToList());

    private sealed class FakeWeatherService : IWeatherService
    {
        public List<GeoLocation> SearchResults { get; set; } = [];
        public Exception? ForecastError { get; set; }
        public int ForecastCalls { get; private set; }

        public Task<IReadOnlyList<GeoLocation>> SearchLocationsAsync(string query, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<GeoLocation>>(SearchResults);

        public Task<WeatherReport> GetForecastAsync(double latitude, double longitude, CancellationToken cancellationToken = default)
        {
            ForecastCalls++;
            return ForecastError is null ? Task.FromResult(SampleReport()) : Task.FromException<WeatherReport>(ForecastError);
        }
    }

    private sealed class MemorySettings : ISettingsService
    {
        public AppSettings Stored { get; set; } = new();
        public AppSettings Load() => Stored;
        public void Save(AppSettings settings) => Stored = settings;
    }

    [Fact]
    public async Task Search_with_one_match_shows_weather_and_remembers_city()
    {
        var weather = new FakeWeatherService { SearchResults = [Paris] };
        var settings = new MemorySettings();
        var vm = new MainViewModel(weather, settings) { SearchText = "Paris" };

        await vm.SearchAsync();

        Assert.True(vm.HasWeather);
        Assert.Equal("Paris, Île-de-France, France", vm.Current!.LocationName);
        Assert.Equal(7, vm.Days.Count);
        Assert.Equal("Today", vm.Days[0].DayName);
        Assert.False(vm.IsChoosingMatch);
        Assert.Equal(Paris, settings.Stored.LastLocation);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Search_with_several_matches_asks_user_to_choose()
    {
        var weather = new FakeWeatherService { SearchResults = [Paris, ParisTexas] };
        var vm = new MainViewModel(weather, new MemorySettings()) { SearchText = "Paris" };

        await vm.SearchAsync();

        Assert.True(vm.IsChoosingMatch);
        Assert.Equal(2, vm.Matches.Count);
        Assert.False(vm.HasWeather);
        Assert.Equal(0, weather.ForecastCalls);

        vm.SelectedMatch = ParisTexas;
        await Task.Yield();

        Assert.True(vm.HasWeather);
        Assert.Equal("Paris, Texas, United States", vm.Current!.LocationName);
        Assert.False(vm.IsChoosingMatch);
    }

    [Fact]
    public async Task Search_with_no_matches_explains_the_problem()
    {
        var vm = new MainViewModel(new FakeWeatherService(), new MemorySettings()) { SearchText = "Nowhereville" };

        await vm.SearchAsync();

        Assert.False(vm.HasWeather);
        Assert.Contains("Couldn't find", vm.StatusMessage);
    }

    [Fact]
    public async Task Network_failure_shows_friendly_message()
    {
        var weather = new FakeWeatherService { SearchResults = [Paris], ForecastError = new HttpRequestException("boom") };
        var vm = new MainViewModel(weather, new MemorySettings()) { SearchText = "Paris" };

        await vm.SearchAsync();

        Assert.False(vm.HasWeather);
        Assert.Contains("internet connection", vm.StatusMessage);
        Assert.False(vm.IsBusy);
    }

    [Fact]
    public async Task Switching_units_updates_display_and_is_saved()
    {
        var weather = new FakeWeatherService { SearchResults = [Paris] };
        var settings = new MemorySettings();
        var vm = new MainViewModel(weather, settings) { SearchText = "Paris" };
        await vm.SearchAsync();

        Assert.Equal("32°", vm.Current!.Temperature); // 0 °C shown in °F by default
        Assert.EndsWith("mph W", vm.Current.Wind);

        vm.IsCelsius = true;

        Assert.Equal(TemperatureUnit.Celsius, vm.Unit);
        Assert.Equal("0°", vm.Current!.Temperature);
        Assert.Equal("10 km/h W", vm.Current.Wind);
        Assert.Equal(TemperatureUnit.Celsius, settings.Stored.Unit);
        Assert.Equal(1, weather.ForecastCalls); // no extra network call
    }

    [Fact]
    public async Task Startup_restores_last_city_and_unit()
    {
        var settings = new MemorySettings { Stored = new AppSettings { LastLocation = Paris, Unit = TemperatureUnit.Celsius } };
        var vm = new MainViewModel(new FakeWeatherService(), settings);

        await vm.InitializeAsync();

        Assert.True(vm.IsCelsius);
        Assert.True(vm.HasWeather);
        Assert.Equal("Paris", vm.SearchText);
    }

    [Fact]
    public void Search_is_disabled_when_box_is_empty()
    {
        var vm = new MainViewModel(new FakeWeatherService(), new MemorySettings());
        Assert.False(vm.SearchCommand.CanExecute(null));

        vm.SearchText = "Rome";
        Assert.True(vm.SearchCommand.CanExecute(null));
    }
}
