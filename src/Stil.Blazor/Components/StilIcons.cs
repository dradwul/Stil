using System.Text.Json;

namespace Stil.Blazor.Components;

/// <summary>
/// The names of Stil's built-in icons, for <c>&lt;StilIcon Name="…" /&gt;</c>. The icons come from
/// <c>src/Stil.Css/src/icons.json</c> and, for the weather, <c>icons-weather.json</c>, which also
/// generate the <c>stil-icon-*</c> CSS classes (the weather ones in <c>stil-weather.css</c>).
/// </summary>
public static class StilIcons
{
    public const string ArrowLeft = "arrow-left";
    public const string ArrowRight = "arrow-right";
    public const string Bell = "bell";
    public const string Camera = "camera";
    public const string Check = "check";
    public const string ChevronDown = "chevron-down";
    public const string ChevronLeft = "chevron-left";
    public const string ChevronRight = "chevron-right";
    public const string ChevronUp = "chevron-up";
    public const string ChevronsLeft = "chevrons-left";
    public const string ChevronsRight = "chevrons-right";
    public const string Close = "close";
    public const string Copy = "copy";
    public const string Danger = "danger";
    public const string Download = "download";
    public const string External = "external";
    public const string File = "file";
    public const string Filter = "filter";
    public const string Folder = "folder";
    public const string Globe = "globe";
    public const string Home = "home";
    public const string Info = "info";
    public const string Mail = "mail";
    public const string MapPin = "map-pin";
    public const string Menu = "menu";
    public const string Minus = "minus";
    public const string Moon = "moon";
    public const string More = "more";
    public const string Pencil = "pencil";
    public const string Phone = "phone";
    public const string Plus = "plus";
    public const string Search = "search";
    public const string Share = "share";
    public const string Star = "star";
    public const string Success = "success";
    public const string Sun = "sun";
    public const string Upload = "upload";
    public const string Warning = "warning";

    // The weather icons (icons-weather.json; their CSS classes are in stil-weather.css).

    /// <summary>A cloud: cloudy weather.</summary>
    public const string Cloud = "cloud";

    /// <summary>The moon behind a cloud: partly cloudy at night.</summary>
    public const string CloudMoon = "cloud-moon";

    /// <summary>The sun behind a cloud: partly cloudy.</summary>
    public const string CloudSun = "cloud-sun";

    /// <summary>A cloud with short drops: drizzle.</summary>
    public const string Drizzle = "drizzle";

    /// <summary>A cloud over lines of mist: fog.</summary>
    public const string Fog = "fog";

    /// <summary>A cloud with rain.</summary>
    public const string Rain = "rain";

    /// <summary>A cloud with rain and snow.</summary>
    public const string Sleet = "sleet";

    /// <summary>A cloud with snow.</summary>
    public const string Snow = "snow";

    /// <summary>A thermometer: a temperature.</summary>
    public const string Thermometer = "thermometer";

    /// <summary>A cloud with lightning: a thunderstorm.</summary>
    public const string Thunder = "thunder";

    /// <summary>Lines with curls: wind.</summary>
    public const string Wind = "wind";

    private static readonly Lazy<IReadOnlyDictionary<string, string>> BuiltInIcons = new(Load);

    // Icons that point along the reading direction (also listed in the CSS build).
    private static readonly HashSet<string> Directional = [ArrowLeft, ArrowRight, ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight];

    /// <summary>
    /// The icon for the weather: <see cref="Sun"/> for clear weather, <see cref="CloudSun"/> for partly
    /// cloudy, <see cref="Rain"/> for rain and so on; at night the moon instead of the sun.
    /// </summary>
    public static string ForWeather(StilWeatherCondition condition, bool night = false) => condition switch
    {
        StilWeatherCondition.Clear => night ? Moon : Sun,
        StilWeatherCondition.PartlyCloudy => night ? CloudMoon : CloudSun,
        StilWeatherCondition.Cloudy => Cloud,
        StilWeatherCondition.Fog => Fog,
        StilWeatherCondition.Drizzle => Drizzle,
        StilWeatherCondition.Rain => Rain,
        StilWeatherCondition.Sleet => Sleet,
        StilWeatherCondition.Snow => Snow,
        StilWeatherCondition.Thunder => Thunder,
        _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, "Not a weather condition."),
    };

    /// <summary>Whether the icon points left or right, and is mirrored in right-to-left text.</summary>
    public static bool IsDirectional(string name) => Directional.Contains(name);

    /// <summary>The inner SVG markup of every built-in icon, keyed by name.</summary>
    public static IReadOnlyDictionary<string, string> BuiltIn => BuiltInIcons.Value;

    private static IReadOnlyDictionary<string, string> Load()
    {
        var icons = Read("Stil.Blazor.icons.json");
        foreach (var (name, markup) in Read("Stil.Blazor.icons-weather.json"))
        {
            icons.Add(name, markup);
        }

        return icons;
    }

    private static Dictionary<string, string> Read(string resource)
    {
        using var stream = typeof(StilIcons).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"The embedded icon set ({resource}) is missing.");
        return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
            ?? throw new InvalidOperationException($"The embedded icon set ({resource}) is empty.");
    }
}
