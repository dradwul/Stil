namespace Stil.Maps;

/// <summary>
/// A place on a map, such as an office or a shop, by its latitude and longitude in degrees
/// (WGS 84, as in a street map's links: Stockholm is 59.33, 18.07). Derive from it for places
/// with more to show, such as opening hours.
/// </summary>
public record StilMapPlace(string Name, double Latitude, double Longitude)
{
    /// <summary>
    /// What identifies the place, for example its id in a database. The default is its name. When
    /// two places share a key, the later ones get "#2", "#3" and so on after it.
    /// </summary>
    public string Key { get => field ?? Name; init; }

    /// <summary>What kind of place it is, for example "Office". Each kind has its own color and shape.</summary>
    public string? Kind { get; init; }

    /// <summary>A value, which sets the size of the place's bubble and is shown in the list and the card.</summary>
    public double? Value { get; init; }

    /// <summary>A line under the name, for example the address.</summary>
    public string? Description { get; init; }
}

/// <summary>How a kind of places looks on a map. What is not set comes from the kind's order.</summary>
public sealed record StilMapKind(string Name)
{
    /// <summary>A CSS color. The default is the tokens --stil-map-1 to --stil-map-6 in order.</summary>
    public string? Color { get; init; }

    /// <summary>The shape in the pin. The default is the shapes in order, so kinds never differ by color alone.</summary>
    public StilMapShape? Shape { get; init; }

    /// <summary>The name of an icon to have in the pin instead of a shape, from <c>StilIcons</c> or your icon provider.</summary>
    public string? Icon { get; init; }
}

/// <summary>The shape in a pin, which tells kinds of places apart without their color.</summary>
public enum StilMapShape
{
    Circle,
    Square,
    Triangle,
    Diamond,
    Star,
    Cross
}

/// <summary>How a <c>StilMap</c> draws its places.</summary>
public enum StilMapPlaceStyle
{
    /// <summary>A pin at each place. Pins close together are one with their number until the map is zoomed in.</summary>
    Pins,

    /// <summary>A circle at each place, with an area by its value.</summary>
    Bubbles
}
