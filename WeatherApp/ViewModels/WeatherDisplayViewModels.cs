using System.Globalization;
using WeatherApp.Models;
using WeatherApp.Services;

namespace WeatherApp.ViewModels;

/// <summary>Ready-to-display text for the "current conditions" card.</summary>
public sealed class CurrentWeatherViewModel
{
    public CurrentWeatherViewModel(GeoLocation location, CurrentConditions current, TemperatureUnit unit)
    {
        var (description, icon) = WeatherCodes.Describe(current.WeatherCode, current.IsDay);

        LocationName = location.DisplayName;
        Description = description;
        Icon = icon;
        Temperature = UnitFormatter.Temperature(current.TemperatureC, unit);
        FeelsLike = UnitFormatter.Temperature(current.FeelsLikeC, unit);
        Humidity = $"{current.HumidityPercent}%";
        Wind = $"{UnitFormatter.WindSpeed(current.WindSpeedKmh, unit)} {UnitFormatter.CompassDirection(current.WindDirectionDegrees)}";
        UpdatedAt = $"As of {current.LocalTime.ToString("t", CultureInfo.CurrentCulture)} local time";
    }

    public string LocationName { get; }
    public string Description { get; }
    public string Icon { get; }
    public string Temperature { get; }
    public string FeelsLike { get; }
    public string Humidity { get; }
    public string Wind { get; }
    public string UpdatedAt { get; }
}

/// <summary>Ready-to-display text for one day in the 7-day forecast.</summary>
public sealed class DayForecastViewModel
{
    public DayForecastViewModel(DailyForecast day, bool isToday, TemperatureUnit unit)
    {
        var (description, icon) = WeatherCodes.Describe(day.WeatherCode);

        DayName = isToday ? "Today" : day.Date.ToString("ddd", CultureInfo.CurrentCulture);
        DateText = day.Date.ToString("MMM d", CultureInfo.CurrentCulture);
        Description = description;
        Icon = icon;
        High = UnitFormatter.Temperature(day.HighC, unit);
        Low = UnitFormatter.Temperature(day.LowC, unit);
        PrecipitationChance = day.PrecipitationChancePercent is int p ? $"💧 {p}%" : "";
    }

    public string DayName { get; }
    public string DateText { get; }
    public string Description { get; }
    public string Icon { get; }
    public string High { get; }
    public string Low { get; }
    public string PrecipitationChance { get; }
}
