using System.IO;
using System.Text.Json;
using WeatherApp.Models;

namespace WeatherApp.Services;

public sealed class AppSettings
{
    public GeoLocation? LastLocation { get; set; }
    public TemperatureUnit Unit { get; set; } = TemperatureUnit.Fahrenheit;
}

public interface ISettingsService
{
    AppSettings Load();
    void Save(AppSettings settings);
}

/// <summary>Stores settings as JSON in %AppData%\SimpleWeather\settings.json.</summary>
public sealed class JsonSettingsService(string? filePath = null) : ISettingsService
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _filePath = filePath ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SimpleWeather",
        "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_filePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_filePath), Options) ?? new AppSettings();
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A missing or damaged settings file should never stop the app from starting.
        }
        return new AppSettings();
    }

    public void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
            File.WriteAllText(_filePath, JsonSerializer.Serialize(settings, Options));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Not being able to remember settings is not worth interrupting the user over.
        }
    }
}
