namespace WeatherApp.Services;

/// <summary>Turns WMO weather codes (used by Open-Meteo) into a short description and an icon.</summary>
public static class WeatherCodes
{
    public static (string Description, string Icon) Describe(int code, bool isDay = true) => code switch
    {
        0 => ("Clear sky", isDay ? "☀️" : "🌙"),
        1 => ("Mainly clear", isDay ? "🌤️" : "🌙"),
        2 => ("Partly cloudy", "⛅"),
        3 => ("Overcast", "☁️"),
        45 or 48 => ("Fog", "🌫️"),
        51 or 53 or 55 => ("Drizzle", "🌦️"),
        56 or 57 => ("Freezing drizzle", "🌧️"),
        61 => ("Light rain", "🌧️"),
        63 => ("Rain", "🌧️"),
        65 => ("Heavy rain", "🌧️"),
        66 or 67 => ("Freezing rain", "🌧️"),
        71 => ("Light snow", "🌨️"),
        73 => ("Snow", "🌨️"),
        75 => ("Heavy snow", "❄️"),
        77 => ("Snow grains", "🌨️"),
        80 or 81 => ("Rain showers", "🌦️"),
        82 => ("Heavy rain showers", "🌧️"),
        85 or 86 => ("Snow showers", "🌨️"),
        95 => ("Thunderstorm", "⛈️"),
        96 or 99 => ("Thunderstorm with hail", "⛈️"),
        _ => ("Unknown", "❔"),
    };
}
