# Simple Weather

A small Windows desktop app that shows the current weather and a 7-day forecast for any city.
Weather data comes from [Open-Meteo](https://open-meteo.com/), which is free and needs no account or API key.

## Using it

1. Type a city name in the box and press **Enter** (or click **Search**).
2. If more than one place has that name (for example "Springfield"), pick the one you meant from the list.
3. Use the **°F / °C** switch at the top right to change units. Wind speed switches between mph and km/h along with it.
4. Click **↻ Refresh** to get the latest weather.

The app remembers your last city and your unit choice, and shows them the next time you open it.
They are saved in `%AppData%\SimpleWeather\settings.json`.

## Running it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows.

```
dotnet run --project WeatherApp
```

To run the automated tests:

```
dotnet test
```

## How the code is organized (MVVM)

| Folder | What's in it |
|---|---|
| `WeatherApp/Models` | Plain data: a place, current conditions, a forecast day. |
| `WeatherApp/Services` | Calls to Open-Meteo, saving settings, unit conversion, weather-code descriptions. |
| `WeatherApp/ViewModels` | Screen logic: searching, picking a place, switching units. No UI code. |
| `MainWindow.xaml` | The screen layout. It only binds to the view model. |
| `WeatherApp.Tests` | Automated tests for the view model, the API parsing and the formatting. |
