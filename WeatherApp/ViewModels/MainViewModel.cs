using System.Collections.ObjectModel;
using System.Net.Http;
using WeatherApp.Models;
using WeatherApp.Services;

namespace WeatherApp.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IWeatherService _weatherService;
    private readonly ISettingsService _settingsService;

    private AppSettings _settings = new();
    private WeatherReport? _report;
    private CancellationTokenSource? _loadCts;

    private string _searchText = "";
    private string _statusMessage = "";
    private bool _isBusy;
    private TemperatureUnit _unit = TemperatureUnit.Fahrenheit;
    private GeoLocation? _location;
    private GeoLocation? _selectedMatch;
    private CurrentWeatherViewModel? _current;
    private IReadOnlyList<DayForecastViewModel> _days = [];

    public MainViewModel(IWeatherService weatherService, ISettingsService settingsService)
    {
        _weatherService = weatherService;
        _settingsService = settingsService;

        SearchCommand = new AsyncRelayCommand(SearchAsync, () => !IsBusy && !string.IsNullOrWhiteSpace(SearchText));
        RefreshCommand = new AsyncRelayCommand(RefreshAsync, () => !IsBusy && Location is not null);
        Matches.CollectionChanged += (_, _) => OnPropertyChanged(nameof(IsChoosingMatch));
    }

    // ---- Bindable state ----

    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand RefreshCommand { get; }

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
                SearchCommand.RaiseCanExecuteChanged();
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (SetProperty(ref _statusMessage, value))
                OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                SearchCommand.RaiseCanExecuteChanged();
                RefreshCommand.RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Places matching the last search, when there was more than one.</summary>
    public ObservableCollection<GeoLocation> Matches { get; } = [];

    public bool IsChoosingMatch => Matches.Count > 0;

    /// <summary>Set by the UI when the user clicks one of the <see cref="Matches"/>.</summary>
    public GeoLocation? SelectedMatch
    {
        get => _selectedMatch;
        set
        {
            if (SetProperty(ref _selectedMatch, value) && value is not null)
                _ = LoadWeatherAsync(value);
        }
    }

    public GeoLocation? Location
    {
        get => _location;
        private set
        {
            if (SetProperty(ref _location, value))
                RefreshCommand.RaiseCanExecuteChanged();
        }
    }

    public CurrentWeatherViewModel? Current
    {
        get => _current;
        private set
        {
            if (SetProperty(ref _current, value))
                OnPropertyChanged(nameof(HasWeather));
        }
    }

    public bool HasWeather => Current is not null;

    public IReadOnlyList<DayForecastViewModel> Days
    {
        get => _days;
        private set => SetProperty(ref _days, value);
    }

    public TemperatureUnit Unit
    {
        get => _unit;
        set
        {
            if (!SetProperty(ref _unit, value))
                return;
            OnPropertyChanged(nameof(IsFahrenheit));
            OnPropertyChanged(nameof(IsCelsius));
            Render();
            _settings.Unit = value;
            _settingsService.Save(_settings);
        }
    }

    // Convenience properties for the °F / °C toggle buttons.
    public bool IsFahrenheit
    {
        get => Unit == TemperatureUnit.Fahrenheit;
        set { if (value) Unit = TemperatureUnit.Fahrenheit; }
    }

    public bool IsCelsius
    {
        get => Unit == TemperatureUnit.Celsius;
        set { if (value) Unit = TemperatureUnit.Celsius; }
    }

    // ---- Actions ----

    /// <summary>Restores saved settings and shows the last city, if there was one.</summary>
    public async Task InitializeAsync()
    {
        _settings = _settingsService.Load();
        _unit = _settings.Unit;
        OnPropertyChanged(nameof(Unit));
        OnPropertyChanged(nameof(IsFahrenheit));
        OnPropertyChanged(nameof(IsCelsius));

        if (_settings.LastLocation is { } last)
        {
            SearchText = last.Name;
            await LoadWeatherAsync(last);
        }
        else
        {
            StatusMessage = "Type a city name and press Enter to see its weather.";
        }
    }

    public async Task SearchAsync()
    {
        var query = SearchText.Trim();
        if (query.Length == 0)
            return;

        Matches.Clear();
        IsBusy = true;
        StatusMessage = $"Looking for \"{query}\"…";

        IReadOnlyList<GeoLocation> results;
        try
        {
            results = await _weatherService.SearchLocationsAsync(query);
        }
        catch (Exception ex)
        {
            StatusMessage = FriendlyError(ex);
            return;
        }
        finally
        {
            IsBusy = false;
        }

        switch (results.Count)
        {
            case 0:
                StatusMessage = $"Couldn't find a place called \"{query}\". Check the spelling and try again.";
                break;
            case 1:
                await LoadWeatherAsync(results[0]);
                break;
            default:
                foreach (var match in results)
                    Matches.Add(match);
                StatusMessage = "More than one place has that name. Which one did you mean?";
                break;
        }
    }

    public Task RefreshAsync() => Location is null ? Task.CompletedTask : LoadWeatherAsync(Location);

    public async Task LoadWeatherAsync(GeoLocation location)
    {
        // If the user picks a new place while another is still loading, abandon the older request.
        _loadCts?.Cancel();
        var cts = new CancellationTokenSource();
        _loadCts = cts;

        IsBusy = true;
        StatusMessage = $"Getting the weather for {location.DisplayName}…";
        try
        {
            var report = await _weatherService.GetForecastAsync(location.Latitude, location.Longitude, cts.Token);
            if (cts.IsCancellationRequested)
                return;

            _report = report;
            Location = location;
            Matches.Clear();
            SelectedMatch = null;
            Render();
            StatusMessage = "";

            _settings.LastLocation = location;
            _settingsService.Save(_settings);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            // Replaced by a newer request; nothing to show.
        }
        catch (Exception ex)
        {
            StatusMessage = FriendlyError(ex);
            SelectedMatch = null; // so clicking the same place again retries
        }
        finally
        {
            if (_loadCts == cts)
                IsBusy = false;
        }
    }

    private void Render()
    {
        if (_report is null || Location is null)
            return;

        Current = new CurrentWeatherViewModel(Location, _report.Current, Unit);
        Days = _report.Days
            .Select((day, index) => new DayForecastViewModel(day, isToday: index == 0, Unit))
            .ToList();
    }

    private static string FriendlyError(Exception ex) => ex switch
    {
        HttpRequestException => "Couldn't reach the weather service. Check your internet connection and try again.",
        TaskCanceledException => "The weather service took too long to answer. Please try again.",
        _ => $"Something went wrong: {ex.Message}",
    };
}
