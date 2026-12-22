namespace Stil.Maps;

/// <summary>How a <c>StilMap</c> colors its values.</summary>
public enum StilMapScale
{
    /// <summary>From light to strong in one color, for amounts: the higher the value, the stronger the color.</summary>
    Sequential,

    /// <summary>Two colors that meet at a midpoint, for changes and differences: one below it, one above.</summary>
    Diverging
}

/// <summary>What a <c>StilMap</c> writes on its regions. A label is left out where it does not fit.</summary>
public enum StilMapLabels
{
    /// <summary>No labels.</summary>
    None,

    /// <summary>The regions' names.</summary>
    Names,

    /// <summary>The regions' values, or their categories.</summary>
    Values
}

/// <summary>
/// A region of a map: its key (<c>SE-AB</c>), its name in the current language, and its value or
/// category when it has one.
/// </summary>
public sealed record StilMapRegion(string Key, string Name, double? Value = null, string? Category = null);
