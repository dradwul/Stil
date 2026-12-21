using System.Globalization;

namespace Stil.Blazor.Components;

/// <summary>The weather that StilWeather shows, each with its own icon.</summary>
public enum StilWeatherCondition
{
    /// <summary>A clear sky: the sun, or the moon at night.</summary>
    Clear,

    /// <summary>Partly cloudy: the sun (or the moon) behind a cloud.</summary>
    PartlyCloudy,

    /// <summary>Cloudy or overcast.</summary>
    Cloudy,

    /// <summary>Fog or mist.</summary>
    Fog,

    /// <summary>Drizzle: light, fine rain.</summary>
    Drizzle,

    /// <summary>Rain or rain showers.</summary>
    Rain,

    /// <summary>Sleet: rain and snow together.</summary>
    Sleet,

    /// <summary>Snow or snow showers.</summary>
    Snow,

    /// <summary>A thunderstorm.</summary>
    Thunder,
}

/// <summary>The unit of a temperature.</summary>
public enum StilTemperatureUnit
{
    /// <summary>Degrees Celsius (°C).</summary>
    Celsius,

    /// <summary>Degrees Fahrenheit (°F).</summary>
    Fahrenheit,
}

/// <summary>How StilWeatherForecast lays out its days or hours.</summary>
public enum StilForecastLayout
{
    /// <summary>Side by side, scrolling sideways when they do not fit.</summary>
    Row,

    /// <summary>One under the other, with the columns lined up.</summary>
    List,
}

/// <summary>
/// One day or hour of a StilWeatherForecast. <see cref="Temperature"/> is the day's high (or the
/// hour's temperature), in the forecast's unit.
/// </summary>
/// <param name="Time">The day (its date) or the hour (its start).</param>
/// <param name="Condition">The weather, shown as its icon.</param>
/// <param name="Temperature">The temperature, or the day's high.</param>
public sealed record StilForecastItem(DateTime Time, StilWeatherCondition? Condition, double? Temperature)
{
    /// <summary>The day's low, shown before the high: "−2° / 4°".</summary>
    public double? Low { get; init; }

    /// <summary>The precipitation in millimeters (rain, or snow as water), shown as "0.4 mm". Screen readers hear nothing for none.</summary>
    public double? Rain { get; init; }

    /// <summary>The wind speed in meters per second, shown as "5 m/s".</summary>
    public double? Wind { get; init; }

    /// <summary>At night: the moon instead of the sun for clear and partly cloudy weather.</summary>
    public bool Night { get; init; }

    /// <summary>The weather's name for screen readers, instead of the built-in one (such as "Light rain").</summary>
    public string? Label { get; init; }
}

/// <summary>
/// Turns the weather codes of free forecast services into a <see cref="StilWeatherCondition"/>.
/// Stil fetches no weather: the app gets the forecast (on its server, cached) and passes the
/// code here.
/// </summary>
public static class StilWeatherCodes
{
    /// <summary>
    /// The condition for one of SMHI's weather symbols, 1 to 27 (<c>symbol_code</c> in its forecast API,
    /// formerly Wsymb2), or <c>null</c> for a number SMHI does not use, such as 9999 for a missing value.
    /// Night is not in the symbol: set Night from the time.
    /// </summary>
    public static StilWeatherCondition? FromSmhi(int symbol) => symbol switch
    {
        1 or 2 => StilWeatherCondition.Clear,                  // clear, nearly clear
        3 or 4 => StilWeatherCondition.PartlyCloudy,           // variable cloudiness, half clear
        5 or 6 => StilWeatherCondition.Cloudy,                 // cloudy, overcast
        7 => StilWeatherCondition.Fog,
        8 or 9 or 10 or 18 or 19 or 20 => StilWeatherCondition.Rain, // rain showers and rain
        11 or 21 => StilWeatherCondition.Thunder,              // thunderstorm, thunder
        12 or 13 or 14 or 22 or 23 or 24 => StilWeatherCondition.Sleet,
        15 or 16 or 17 or 25 or 26 or 27 => StilWeatherCondition.Snow,
        _ => null,
    };

    /// <summary>
    /// The condition for a WMO weather code (WMO table 4677, as Open-Meteo's <c>weather_code</c>
    /// gives it), or <c>null</c> for a code that is not in the table. Night is not in the code:
    /// Open-Meteo's <c>is_day</c> tells it.
    /// </summary>
    public static StilWeatherCondition? FromWmo(int code) => code switch
    {
        0 or 1 => StilWeatherCondition.Clear,                  // clear, mainly clear
        2 => StilWeatherCondition.PartlyCloudy,
        3 => StilWeatherCondition.Cloudy,                      // overcast
        45 or 48 => StilWeatherCondition.Fog,                  // fog, rime fog
        51 or 53 or 55 or 56 or 57 => StilWeatherCondition.Drizzle, // drizzle, freezing drizzle
        61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => StilWeatherCondition.Rain, // rain, freezing rain, showers
        71 or 73 or 75 or 77 or 85 or 86 => StilWeatherCondition.Snow, // snow, snow grains, snow showers
        95 or 96 or 99 => StilWeatherCondition.Thunder,        // thunderstorm, with hail
        _ => null,
    };

    /// <summary>
    /// The condition for a MET Norway symbol code (such as <c>lightrainshowers_day</c> or
    /// <c>partlycloudy_night</c>), or <c>null</c> for a code it does not know. A code that ends in
    /// <c>_night</c> is at night.
    /// </summary>
    public static StilWeatherCondition? FromMetNorway(string? symbolCode)
    {
        if (string.IsNullOrWhiteSpace(symbolCode))
        {
            return null;
        }

        var code = symbolCode.Trim().ToLowerInvariant();
        var underscore = code.IndexOf('_', StringComparison.Ordinal);
        if (underscore >= 0)
        {
            code = code[..underscore];
        }

        return code switch
        {
            "clearsky" or "fair" => StilWeatherCondition.Clear,
            "partlycloudy" => StilWeatherCondition.PartlyCloudy,
            "cloudy" => StilWeatherCondition.Cloudy,
            "fog" => StilWeatherCondition.Fog,
            _ when code.Contains("thunder", StringComparison.Ordinal) => StilWeatherCondition.Thunder,
            _ when code.Contains("sleet", StringComparison.Ordinal) => StilWeatherCondition.Sleet,
            _ when code.Contains("snow", StringComparison.Ordinal) => StilWeatherCondition.Snow,
            _ when code.Contains("rain", StringComparison.Ordinal) => StilWeatherCondition.Rain,
            _ => null,
        };
    }
}

// The texts StilWeather and StilWeatherForecast show and read out.
internal static class StilWeatherText
{
    // A real minus sign (U+2212), which lines up with the digits, and whole degrees.
    public static string Degrees(double value)
    {
        var rounded = (int)Math.Round(value, MidpointRounding.AwayFromZero);
        return rounded < 0 ? "\u2212" + (-rounded).ToString(CultureInfo.InvariantCulture) : rounded.ToString(CultureInfo.InvariantCulture);
    }

    public static string Unit(StilTemperatureUnit unit, bool compact) =>
        compact ? "°" : unit == StilTemperatureUnit.Fahrenheit ? "\u00a0°F" : "\u00a0°C";

    public static string ConditionKey(StilWeatherCondition condition) => "Weather." + condition;

    // What a screen reader hears: "Rain, 4 degrees", "08: Rain, −2 to 4 degrees". More parts (the
    // rain, the wind) come after the degrees.
    public static string Spoken(
        string? time, string? condition, double? temperature, double? low, StilTemperatureUnit unit,
        Func<string, string> text, CultureInfo culture, params string?[] more)
    {
        string? degrees = null;
        if (temperature is { } high)
        {
            var spokenHigh = Rounded(high).ToString(culture);
            degrees = low is { } lowest
                ? string.Format(culture, text("Weather.RangeFormat"), Rounded(lowest).ToString(culture), spokenHigh)
                : string.Format(culture, text(Math.Abs(Rounded(high)) == 1 ? "Weather.DegreeFormat" : "Weather.DegreesFormat"), spokenHigh);
            if (unit == StilTemperatureUnit.Fahrenheit)
            {
                degrees += " Fahrenheit";
            }
        }

        var weather = string.Join(", ", new[] { condition, degrees }.Concat(more).Where(part => !string.IsNullOrEmpty(part)));
        return string.IsNullOrEmpty(time) ? weather : $"{time}: {weather}";
    }

    // The rain with one decimal at most ("0.4"), in the culture's numbers.
    public static string Millimeters(double value, CultureInfo culture) =>
        Math.Round(value, 1, MidpointRounding.AwayFromZero).ToString("0.#", culture);

    // The wind in whole meters per second.
    public static string MetersPerSecond(double value, CultureInfo culture) =>
        Rounded(value).ToString(culture);

    private static int Rounded(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
