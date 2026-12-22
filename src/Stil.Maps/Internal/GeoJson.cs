using System.Text.Json;

namespace Stil.Maps.Internal;

/// <summary>Reads the polygons of a GeoJSON file as regions. Points and lines have no area, so they are left out.</summary>
internal static class GeoJson
{
    public static (IReadOnlyList<MapRegion> Regions, IReadOnlyDictionary<string, string> Names) Read(JsonElement root, StilMapGeoJson options)
    {
        var polygons = new Dictionary<string, List<IReadOnlyList<IReadOnlyList<MapPoint>>>>();
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var order = new List<string>();
        var number = 0;
        foreach (var feature in Features(root))
        {
            number++;
            var shapes = new List<IReadOnlyList<IReadOnlyList<MapPoint>>>();
            var isFeature = TypeOf(feature) == "Feature";
            AddPolygons(isFeature ? Get(feature, "geometry") : feature, shapes, options.Coordinates);
            if (shapes.Count == 0) continue;

            var properties = isFeature ? Get(feature, "properties") : null;
            var key = KeyOf(feature, properties, options, number);
            if (!polygons.TryGetValue(key, out var list))
            {
                polygons[key] = list = [];
                order.Add(key);
                names[key] = (options.NameProperty is { } property ? Text(Get(properties, property)) : Text(Get(properties, "name", ignoreCase: true))) ?? key;
            }
            list.AddRange(shapes);
        }

        if (order.Count == 0)
        {
            throw new FormatException("The GeoJSON has no polygons. A map needs features with a Polygon or MultiPolygon geometry.");
        }
        return ([.. order.Select(key => new MapRegion(key, polygons[key]))], names);
    }

    private static IEnumerable<JsonElement> Features(JsonElement root) => TypeOf(root) switch
    {
        "FeatureCollection" when Get(root, "features") is { ValueKind: JsonValueKind.Array } features => features.EnumerateArray(),
        "Feature" or "Polygon" or "MultiPolygon" or "GeometryCollection" => [root],
        "Topology" => throw new FormatException("This is TopoJSON. Convert it to GeoJSON first."),
        _ => throw new FormatException("This is not GeoJSON: it needs a \"type\", such as \"FeatureCollection\".")
    };

    private static string KeyOf(JsonElement feature, JsonElement? properties, StilMapGeoJson options, int number)
    {
        if (options.KeyProperty is not { } property)
        {
            return Text(Get(feature, "id")) ?? Text(Get(properties, "id")) ?? number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        if (Text(Get(properties, property)) is { } key) return key;

        var others = properties is { ValueKind: JsonValueKind.Object } p ? string.Join(", ", p.EnumerateObject().Select(o => o.Name).Take(20)) : "";
        throw new FormatException($"Feature {number} has no property '{property}' for its key. It has: {(others.Length > 0 ? others : "none")}.");
    }

    private static void AddPolygons(JsonElement? geometry, List<IReadOnlyList<IReadOnlyList<MapPoint>>> polygons, StilMapCoordinates coordinates)
    {
        if (geometry is not { ValueKind: JsonValueKind.Object } shape) return;
        switch (TypeOf(shape))
        {
            case "Polygon":
                Add(shape.GetProperty("coordinates"));
                break;
            case "MultiPolygon":
                foreach (var polygon in shape.GetProperty("coordinates").EnumerateArray()) Add(polygon);
                break;
            case "GeometryCollection":
                foreach (var part in shape.GetProperty("geometries").EnumerateArray()) AddPolygons(part, polygons, coordinates);
                break;
        }

        void Add(JsonElement polygon)
        {
            var rings = polygon.EnumerateArray().Select(ring => Ring(ring, coordinates)).ToList();
            // Without its outer border there is no polygon. A hole without an area is nothing.
            if (rings.Count > 0 && rings[0].Count > 3) polygons.Add([.. rings.Where(r => r.Count > 3)]);
        }
    }

    private static List<MapPoint> Ring(JsonElement ring, StilMapCoordinates coordinates)
    {
        var points = new List<MapPoint>(ring.GetArrayLength() + 1);
        foreach (var position in ring.EnumerateArray())
        {
            // A third number is the height.
            var (x, y) = (position[0].GetDouble(), position[1].GetDouble());
            if (coordinates == StilMapCoordinates.Degrees && !(Math.Abs(x) <= 180.001 && Math.Abs(y) <= 90.001))
            {
                throw new FormatException(FormattableString.Invariant(
                    $"The point {x}, {y} is not a longitude and a latitude. Convert the file to WGS 84 (EPSG:4326), or set Coordinates to Plan to draw it as it is."));
            }
            points.Add(new MapPoint(x, y));
        }
        if (points.Count > 0 && points[0] != points[^1]) points.Add(points[0]);
        return points;
    }

    private static string? TypeOf(JsonElement element) => Text(Get(element, "type"));

    private static JsonElement? Get(JsonElement? element, string name, bool ignoreCase = false)
    {
        if (element is not { ValueKind: JsonValueKind.Object } o) return null;
        if (o.TryGetProperty(name, out var value)) return value;
        if (!ignoreCase) return null;
        foreach (var property in o.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) return property.Value;
        }
        return null;
    }

    private static string? Text(JsonElement? value) => value switch
    {
        { ValueKind: JsonValueKind.String } text when !string.IsNullOrWhiteSpace(text.GetString()) => text.GetString(),
        { ValueKind: JsonValueKind.Number } number => number.GetRawText(),
        _ => null
    };
}
