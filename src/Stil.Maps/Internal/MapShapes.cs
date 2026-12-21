using System.Text.Json;

namespace Stil.Maps.Internal;

/// <summary>A place on the earth, in degrees.</summary>
internal readonly record struct MapPoint(double Longitude, double Latitude);

/// <summary>
/// A region's shape. Each polygon is a list of rings: the outer border, then its holes. A ring is
/// closed, so its last point is the same as its first.
/// </summary>
internal sealed record MapRegion(string Id, IReadOnlyList<IReadOnlyList<IReadOnlyList<MapPoint>>> Polygons);

/// <summary>
/// The shapes that ship in the package, read from TopoJSON files that <c>tools/make-maps.mjs</c>
/// writes. Each file is read once, the first time it is used.
/// </summary>
internal static class MapShapes
{
    private static readonly Lazy<IReadOnlyList<MapRegion>> WorldFile = new(() => ReadResource("world"));
    private static readonly Lazy<IReadOnlyList<MapRegion>> CountriesFile = new(() => ReadResource("countries"));
    private static readonly Lazy<IReadOnlyList<MapRegion>> NordicsFile = new(() => ReadResource("nordics"));
    private static readonly Lazy<IReadOnlyList<MapRegion>> NordicsDetailedFile = new(() => ReadResource("nordics-detailed"));

    /// <summary>The world's countries, for a map of the whole world.</summary>
    public static IReadOnlyList<MapRegion> World => WorldFile.Value;

    /// <summary>The world's countries with more detail, for a map of a continent or a country.</summary>
    public static IReadOnlyList<MapRegion> Countries => CountriesFile.Value;

    /// <summary>The regions of the Nordic countries, for a map of them all.</summary>
    public static IReadOnlyList<MapRegion> Nordics => NordicsFile.Value;

    /// <summary>The regions of the Nordic countries with more detail, for a map of one of them.</summary>
    public static IReadOnlyList<MapRegion> NordicsDetailed => NordicsDetailedFile.Value;

    private static IReadOnlyList<MapRegion> ReadResource(string name)
    {
        using var stream = typeof(MapShapes).Assembly.GetManifestResourceStream($"Stil.Maps.{name}.json")
            ?? throw new InvalidOperationException($"The map '{name}' is not in the package.");
        using var document = JsonDocument.Parse(stream);
        return Read(document.RootElement, name);
    }

    /// <summary>Reads the regions of one object in a TopoJSON topology.</summary>
    internal static IReadOnlyList<MapRegion> Read(JsonElement topology, string name)
    {
        var transform = topology.GetProperty("transform");
        var (scaleX, scaleY) = Pair(transform.GetProperty("scale"));
        var (moveX, moveY) = Pair(transform.GetProperty("translate"));

        // Each point is written as its distance from the one before.
        var arcs = topology.GetProperty("arcs").EnumerateArray().Select(arc =>
        {
            var points = new MapPoint[arc.GetArrayLength()];
            double x = 0, y = 0;
            var i = 0;
            foreach (var step in arc.EnumerateArray())
            {
                var (dx, dy) = Pair(step);
                x += dx;
                y += dy;
                points[i++] = new MapPoint(x * scaleX + moveX, y * scaleY + moveY);
            }
            return points;
        }).ToArray();

        return [.. topology.GetProperty("objects").GetProperty(name).GetProperty("geometries").EnumerateArray()
            .Select(geometry => new MapRegion(
                geometry.GetProperty("id").GetString()!,
                [.. geometry.GetProperty("arcs").EnumerateArray().Select(polygon =>
                    (IReadOnlyList<IReadOnlyList<MapPoint>>)[.. polygon.EnumerateArray().Select(ring => Ring(ring, arcs))])]))];
    }

    // A ring is made of arcs, each starting where the one before ended. ~n is arc n backwards.
    private static IReadOnlyList<MapPoint> Ring(JsonElement ring, MapPoint[][] arcs)
    {
        var points = new List<MapPoint>();
        foreach (var number in ring.EnumerateArray().Select(n => n.GetInt32()))
        {
            var arc = number < 0 ? arcs[~number].Reverse() : arcs[number];
            points.AddRange(points.Count == 0 ? arc : arc.Skip(1));
        }
        return points;
    }

    private static (double X, double Y) Pair(JsonElement pair) => (pair[0].GetDouble(), pair[1].GetDouble());
}
