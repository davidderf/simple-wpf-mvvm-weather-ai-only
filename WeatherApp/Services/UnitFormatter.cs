using WeatherApp.Models;

namespace WeatherApp.Services;

/// <summary>Converts metric values from the API into display text in the user's chosen unit.</summary>
public static class UnitFormatter
{
    private static readonly string[] Compass = ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    public static string Temperature(double celsius, TemperatureUnit unit)
    {
        if (double.IsNaN(celsius))
            return "–";
        var value = unit == TemperatureUnit.Fahrenheit ? celsius * 9 / 5 + 32 : celsius;
        // "+ 0.0" turns -0 into 0 so we never show "-0°".
        return $"{Math.Round(value, MidpointRounding.AwayFromZero) + 0.0:0}°";
    }

    public static string WindSpeed(double kmh, TemperatureUnit unit) => unit == TemperatureUnit.Fahrenheit
        ? $"{Math.Round(kmh * 0.621371, MidpointRounding.AwayFromZero):0} mph"
        : $"{Math.Round(kmh, MidpointRounding.AwayFromZero):0} km/h";

    public static string CompassDirection(int degrees)
    {
        var normalized = ((degrees % 360) + 360) % 360;
        return Compass[(int)Math.Round(normalized / 45.0) % 8];
    }
}
