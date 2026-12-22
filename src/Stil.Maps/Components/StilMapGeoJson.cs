namespace Stil.Maps;

/// <summary>How <see cref="StilMapArea.FromGeoJson(string, StilMapGeoJson)"/> reads a file.</summary>
public sealed record StilMapGeoJson
{
    /// <summary>
    /// The property with a region's key, for example <c>"code"</c>. The default is the feature's
    /// <c>id</c>, then a property named <c>id</c>, then its number in the file, from 1. Features
    /// with the same key are one region.
    /// </summary>
    public string? KeyProperty { get; init; }

    /// <summary>The property with a region's name. The default is one named <c>name</c>, and else the key.</summary>
    public string? NameProperty { get; init; }

    /// <summary>What the numbers in the file are. The default is longitude and latitude, as GeoJSON says.</summary>
    public StilMapCoordinates Coordinates { get; init; }
}

/// <summary>What the coordinates of a GeoJSON file are.</summary>
public enum StilMapCoordinates
{
    /// <summary>Longitude and latitude in degrees (WGS 84), which is what GeoJSON is meant to have.</summary>
    Degrees,

    /// <summary>
    /// A flat plan with y upwards, in any unit: a national grid in meters, or a drawing. Places on
    /// the map then have their x as longitude and their y as latitude.
    /// </summary>
    Plan,

    /// <summary>A flat plan with y downwards, as in SVG and images: a floor plan drawn in pixels.</summary>
    PlanDown
}
