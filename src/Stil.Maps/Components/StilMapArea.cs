using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using Stil.Maps.Internal;

namespace Stil.Maps;

/// <summary>
/// What a <c>StilMap</c> shows: the world, Europe, the Nordic countries, one country, or your own
/// shapes from a GeoJSON file. Each area has regions with a key: a country's ISO 3166-1 code
/// (<c>SE</c>), a region's ISO 3166-2 code (<c>SE-AB</c>), or the keys of your file.
/// </summary>
public sealed class StilMapArea
{
    // The regions of Stil's map of Europe. The land around them is drawn too, but is not theirs.
    private static readonly HashSet<string> EuropeanCountries =
    [
        "AD", "AL", "AT", "AX", "BA", "BE", "BG", "BY", "CH", "CY", "CZ", "DE", "DK", "EE", "ES", "FI", "FO", "FR", "GB",
        "GG", "GR", "HR", "HU", "IE", "IM", "IS", "IT", "JE", "LI", "LT", "LU", "LV", "MC", "MD", "ME", "MK", "MT", "NL",
        "NO", "PL", "PT", "RO", "RS", "RU", "SE", "SI", "SK", "SM", "TR", "UA", "VA", "XK",
    ];

    // Points at the edges of the map of Europe: Iceland, the North Cape, Cyprus, Portugal and the Volga.
    private static readonly MapPoint[] EuropeanEdges = [new(-24.6, 65.5), new(25.8, 71.3), new(34, 34.5), new(-9.6, 36.9), new(44.5, 48)];

    private static readonly ConcurrentDictionary<string, StilMapArea> Countries = new(StringComparer.OrdinalIgnoreCase);

    private readonly Lazy<MapLayout> _layout;

    // The names of the app's own regions. The others' are in the package, in five languages.
    private readonly IReadOnlyDictionary<string, string>? _names;

    private StilMapArea(Func<MapLayout> layout, IReadOnlyDictionary<string, string>? names = null) =>
        (_layout, _names) = (new Lazy<MapLayout>(layout), names);

    /// <summary>The world, with its countries as regions. Antarctica is left out.</summary>
    public static StilMapArea World { get; } = new(() =>
    {
        var regions = MapShapes.World.Where(r => r.Id != "AQ").ToList();
        return MapLayout.Create(MapProjection.World, FrameOf(MapProjection.World, regions), regions);
    });

    /// <summary>Europe, with its countries as regions. The countries around it are drawn as land.</summary>
    public static StilMapArea Europe { get; } = new(() =>
    {
        var projection = MapProjection.Around(12, 53);
        return MapLayout.Create(projection, Frame.Around(EuropeanEdges.Select(projection.Project)),
            MapShapes.Countries.Where(r => EuropeanCountries.Contains(r.Id)),
            MapShapes.Countries.Where(r => !EuropeanCountries.Contains(r.Id)));
    });

    /// <summary>
    /// Sweden, Norway, Denmark, Finland and Iceland with their regions (län, fylker, regioner,
    /// maakunnat), and the Faroe Islands as one region.
    /// </summary>
    public static StilMapArea Nordics { get; } = new(() => Regions(MapShapes.Nordics, 13, 63));

    /// <summary>Sweden, with its 21 counties (län) as regions: <c>SE-AB</c> is Stockholm.</summary>
    public static StilMapArea Sweden { get; } = Nordic("SE", 16.5, 62);

    /// <summary>Norway, with its 15 counties (fylker) as regions: <c>NO-03</c> is Oslo.</summary>
    public static StilMapArea Norway { get; } = Nordic("NO", 16, 65);

    /// <summary>Denmark, with its 4 regions of 2027: <c>DK-81</c> is Nordjylland.</summary>
    public static StilMapArea Denmark { get; } = Nordic("DK", 11, 56);

    /// <summary>Finland, with its 19 regions (maakunnat): <c>FI-18</c> is Uusimaa.</summary>
    public static StilMapArea Finland { get; } = Nordic("FI", 26, 65);

    /// <summary>Iceland, with its 8 regions: <c>IS-1</c> is the capital region.</summary>
    public static StilMapArea Iceland { get; } = Nordic("IS", -19, 65);

    /// <summary>The keys of the area's regions, in the order the arrow keys start from.</summary>
    public IReadOnlyList<string> RegionKeys => field ??= [.. Layout.Regions.Select(r => r.Id)];

    internal MapLayout Layout => _layout.Value;

    /// <summary>
    /// One country by its ISO 3166-1 code, such as <c>DE</c>. The Nordic countries have their
    /// regions; another country is one region. Islands far from the country's mainland are outside the map.
    /// </summary>
    /// <exception cref="ArgumentException">There is no country with the code.</exception>
    public static StilMapArea Country(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return code.ToUpperInvariant() switch
        {
            "SE" => Sweden,
            "NO" => Norway,
            "DK" => Denmark,
            "FI" => Finland,
            "IS" => Iceland,
            _ => Countries.GetOrAdd(code, Outline)
        };
    }

    /// <summary>
    /// Your own regions, such as sales districts, municipalities or the rooms of a floor plan, from
    /// the polygons of a GeoJSON file. Reading takes a moment, so keep the area in a static field, and
    /// do not make a new one for each render.
    /// </summary>
    /// <exception cref="FormatException">The text is not GeoJSON with polygons, or not what the options say.</exception>
    public static StilMapArea FromGeoJson(string geoJson) => FromGeoJson(geoJson, new StilMapGeoJson());

    /// <summary>Your own regions from GeoJSON, with the properties that hold their keys and names, or for a flat plan.</summary>
    /// <exception cref="FormatException">The text is not GeoJSON with polygons, or not what the options say.</exception>
    public static StilMapArea FromGeoJson(string geoJson, StilMapGeoJson options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(geoJson);
        return Read(() => JsonDocument.Parse(geoJson.TrimStart('\uFEFF')), options);
    }

    /// <summary>Your own regions from a GeoJSON file, for example one embedded in the app.</summary>
    /// <exception cref="FormatException">The file is not GeoJSON with polygons, or not what the options say.</exception>
    public static StilMapArea FromGeoJson(Stream geoJson) => FromGeoJson(geoJson, new StilMapGeoJson());

    /// <summary>Your own regions from a GeoJSON file, with the properties that hold their keys and names, or for a flat plan.</summary>
    /// <exception cref="FormatException">The file is not GeoJSON with polygons, or not what the options say.</exception>
    public static StilMapArea FromGeoJson(Stream geoJson, StilMapGeoJson options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(geoJson);
        return Read(() => JsonDocument.Parse(geoJson), options);
    }

    /// <summary>
    /// The name of one of the area's regions: for your own shapes the name in the file, and for the
    /// others as <see cref="RegionName"/>.
    /// </summary>
    public string NameOf(string key, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _names is null ? RegionName(key, culture) : _names.GetValueOrDefault(key, key);
    }

    /// <summary>
    /// The name of a region in English, Swedish, Norwegian, Danish or Finnish, by the culture, which
    /// is the current UI culture by default. Other languages get the English name, and an unknown
    /// region its key.
    /// </summary>
    public static string RegionName(string key, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(key);
        return MapNames.Get(key, culture ?? CultureInfo.CurrentUICulture);
    }

    private static StilMapArea Nordic(string country, double longitude, double latitude) => new(() =>
        Regions(MapShapes.NordicsDetailed.Where(r => r.Id.StartsWith(country + "-", StringComparison.Ordinal)), longitude, latitude));

    private static MapLayout Regions(IEnumerable<MapRegion> shapes, double longitude, double latitude)
    {
        var projection = MapProjection.Around(longitude, latitude);
        var regions = shapes.ToList();
        return MapLayout.Create(projection, FrameOf(projection, regions), regions);
    }

    private static StilMapArea Read(Func<JsonDocument> parse, StilMapGeoJson options)
    {
        IReadOnlyList<MapRegion> regions;
        IReadOnlyDictionary<string, string> names;
        try
        {
            using var document = parse();
            (regions, names) = GeoJson.Read(document.RootElement, options);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or IndexOutOfRangeException)
        {
            throw new FormatException($"This is not GeoJSON that a map can read: {e.Message}", e);
        }

        return new StilMapArea(() =>
        {
            var shapes = regions.ToList();
            var points = shapes.SelectMany(r => r.Polygons).SelectMany(p => p[0]).ToList();
            var (west, east) = (points.Min(p => p.Longitude), points.Max(p => p.Longitude));
            var (south, north) = (points.Min(p => p.Latitude), points.Max(p => p.Latitude));
            var projection = options.Coordinates != StilMapCoordinates.Degrees ? MapProjection.Plan(options.Coordinates == StilMapCoordinates.PlanDown)
                : east - west > 180 ? MapProjection.World
                : MapProjection.Around((west + east) / 2, (south + north) / 2);
            return MapLayout.Create(projection, FrameOf(projection, shapes), shapes);
        }, names);
    }

    private static StilMapArea Outline(string code)
    {
        var country = MapShapes.Countries.FirstOrDefault(r => string.Equals(r.Id, code, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"There is no country with the code '{code}'. Use an ISO 3166-1 code, such as DE.", nameof(code));

        return new StilMapArea(() =>
        {
            // Around the mainland, so an island on the other side of the date line is close to it.
            var outlines = country.Polygons.Select(p => p[0]).ToList();
            var mainland = outlines.MaxBy(Size)!;
            var projection = MapProjection.Around(
                (mainland.Min(p => p.Longitude) + mainland.Max(p => p.Longitude)) / 2,
                (mainland.Min(p => p.Latitude) + mainland.Max(p => p.Latitude)) / 2);

            // The mainland and what lies near it. A far island, such as an overseas territory, would make the country tiny.
            var frame = Frame.Around(mainland.Select(projection.Project));
            var others = outlines.Where(o => o != mainland).Select(o => Frame.Around(o.Select(projection.Project))).ToList();
            while (others.FindIndex(o => o.DistanceTo(frame) < 0.2 * Math.Max(frame.Width, frame.Height)) is >= 0 and var near)
            {
                frame = frame.Union(others[near]);
                others.RemoveAt(near);
            }
            return MapLayout.Create(projection, frame, [country]);
        });

        static double Size(IReadOnlyList<MapPoint> ring) => Math.Abs(ring.Zip(ring.Skip(1), (a, b) =>
            (a.Longitude * b.Latitude - b.Longitude * a.Latitude) * Math.Cos(a.Latitude * Math.PI / 180)).Sum());
    }

    private static Frame FrameOf(MapProjection projection, List<MapRegion> regions) =>
        Frame.Around(regions.SelectMany(r => r.Polygons).SelectMany(p => p[0]).Select(projection.Project));
}
