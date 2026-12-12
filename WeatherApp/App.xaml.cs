using System.Net.Http;
using System.Windows;
using WeatherApp.Services;
using WeatherApp.ViewModels;

namespace WeatherApp;

public partial class App : Application
{
    private HttpClient? _http;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Wire up the pieces by hand: small app, no DI container needed.
        _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SimpleWeather/1.0");

        var viewModel = new MainViewModel(new OpenMeteoService(_http), new JsonSettingsService());
        new MainWindow { DataContext = viewModel }.Show();

        await viewModel.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _http?.Dispose();
        base.OnExit(e);
    }
}
