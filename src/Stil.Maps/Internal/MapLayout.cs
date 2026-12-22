using System.Globalization;
using System.Text;

namespace Stil.Maps.Internal;

/// <summary>
/// A region as it is drawn: its SVG path, the point where its label goes, and how wide the region
/// is there, all in the units of the map's viewBox.
/// </summary>
internal sealed record DrawnRegion(string Id, string Path, FlatPoint Label, double LabelWidth, double LabelHeight);

/// <summary>
/// An area's shapes, projected and scaled to a viewBox that starts at 0. <paramref name="Context"/>
/// is the path of the land around the regions, or empty.
/// </summary>
internal sealed record MapLayout(double Width, double Height, IReadOnlyList<DrawnRegion> Regions, string Context, Func<MapPoint, FlatPoint> Project)
{
    /// <summary>Where a place is in the drawing, or null when it is outside the map (or is no place on earth).</summary>
    public FlatPoint? Place(double latitude, double longitude)
    {
        if (!(Math.Abs(latitude) <= 90 && Math.Abs(longitude) <= 180)) return null;
        var point = Project(new MapPoint(longitude, latitude));
        return point.X >= 0 && point.X <= Width && point.Y >= 0 && point.Y <= Height ? point : null;
    }

    /// <summary>The longest side of the viewBox. Whole numbers are then a fraction of a pixel, so the paths need no decimals.</summary>
    private const double Size = 4000;

    /// <summary>Space around the shapes, so the border lines at the edge are whole.</summary>
    private const double Margin = 24;

    /// <summary>
    /// Draws the regions. The frame is what the map shows; shapes are cut a little outside it.
    /// </summary>
    public static MapLayout Create(MapProjection projection, Frame frame, IEnumerable<MapRegion> regions, IEnumerable<MapRegion>? context = null)
    {
        var scale = (Size - 2 * Margin) / Math.Max(frame.Width, frame.Height);
        var width = Math.Round(frame.Width * scale + 2 * Margin);
        var height = Math.Round(frame.Height * scale + 2 * Margin);
        var visible = new Frame(-Margin, -Margin, width + Margin, height + Margin);

        FlatPoint Place(MapPoint point)
        {
            var p = projection.Project(point);
            return new FlatPoint((p.X - frame.Left) * scale + Margin, (p.Y - frame.Top) * scale + Margin);
        }

        List<List<List<FlatPoint>>> Draw(MapRegion region) =>
            [.. region.Polygons
                .Select(polygon => polygon.Select(ring => visible.Clip([.. ring.Skip(1).Select(Place)])).Where(ring => ring.Count > 2).ToList())
                .Where(polygon => polygon.Count > 0)];

        var drawn = new List<DrawnRegion>();
        foreach (var region in regions)
        {
            var polygons = Draw(region);
            if (polygons.Count == 0) continue;
            var (label, labelWidth, labelHeight) = LabelOf(polygons.MaxBy(p => Math.Abs(Area(p[0])))!);
            drawn.Add(new DrawnRegion(region.Id, PathOf(polygons), label, labelWidth, labelHeight));
        }

        return new MapLayout(width, height, drawn, PathOf([.. (context ?? []).SelectMany(Draw)]), Place);
    }

    private static double Area(IReadOnlyList<FlatPoint> ring)
    {
        double sum = 0;
        for (var i = 0; i < ring.Count; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
            sum += a.X * b.Y - b.X * a.Y;
        }
        return sum / 2;
    }

    /// <summary>
    /// Where a label fits in a polygon: at the height of its centroid, or a little above or below,
    /// in the middle of the widest part there.
    /// </summary>
    private static (FlatPoint Point, double Width, double Height) LabelOf(List<List<FlatPoint>> polygon)
    {
        var ring = polygon[0];
        var (top, bottom) = (ring.Min(p => p.Y), ring.Max(p => p.Y));
        var area = Area(ring);
        double sum = 0;
        for (var i = 0; i < ring.Count; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
            sum += (a.Y + b.Y) * (a.X * b.Y - b.X * a.Y);
        }
        var middle = Math.Abs(area) < 1 ? (top + bottom) / 2 : Math.Clamp(sum / (6 * area), top, bottom);

        var best = (Point: new FlatPoint((ring.Min(p => p.X) + ring.Max(p => p.X)) / 2, middle), Width: 0d);
        foreach (var step in (double[])[0, -0.06, 0.06, -0.12, 0.12])
        {
            // Half a unit off, so the line does not run through the points themselves.
            var y = Math.Floor(middle + step * (bottom - top)) + 0.5;
            var crossings = polygon.SelectMany(r => Crossings(r, y)).Order().ToList();
            for (var i = 0; i + 1 < crossings.Count; i += 2)
            {
                var width = crossings[i + 1] - crossings[i];
                // Away from the middle only when that is clearly wider.
                if (width > best.Width * (step == 0 ? 1 : 1.25))
                {
                    best = (new FlatPoint((crossings[i] + crossings[i + 1]) / 2, y), width);
                }
            }
        }
        return (best.Point, best.Width, bottom - top);
    }

    private static IEnumerable<double> Crossings(List<FlatPoint> ring, double y)
    {
        for (var i = 0; i < ring.Count; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
            if (a.Y > y != b.Y > y)
            {
                yield return a.X + (b.X - a.X) * (y - a.Y) / (b.Y - a.Y);
            }
        }
    }

    /// <summary>An SVG path in whole numbers, each point as the distance from the one before.</summary>
    private static string PathOf(List<List<List<FlatPoint>>> polygons)
    {
        var path = new StringBuilder();
        // Largest first, so a region that is only specks still gets its largest one.
        foreach (var ring in polygons.SelectMany(p => p).OrderByDescending(r => Math.Abs(Area(r))))
        {
            var points = new List<(int X, int Y)>();
            foreach (var p in ring)
            {
                var point = ((int)Math.Round(p.X), (int)Math.Round(p.Y));
                if (points.Count == 0 || points[^1] != point) points.Add(point);
            }
            if (points.Count < 3)
            {
                if (path.Length > 0) continue;
                // A country smaller than a unit is still a (very small) shape.
                points = [points[0], (points[0].X + 1, points[0].Y), (points[0].X, points[0].Y + 1)];
            }

            path.Append('M').Append(Text(points[0].X));
            Append(path, points[0].Y);
            path.Append('l');
            for (var i = 1; i < points.Count; i++)
            {
                var (dx, dy) = (points[i].X - points[i - 1].X, points[i].Y - points[i - 1].Y);
                if (i == 1) path.Append(Text(dx));
                else Append(path, dx);
                Append(path, dy);
            }
            path.Append('z');
        }
        return path.ToString();

        // A minus sign separates numbers as well as a space does.
        static void Append(StringBuilder path, int number)
        {
            if (number >= 0) path.Append(' ');
            path.Append(Text(number));
        }

        static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);
    }
}

/// <summary>A rectangle on the flat map.</summary>
internal readonly record struct Frame(double Left, double Top, double Right, double Bottom)
{
    public double Width => Right - Left;

    public double Height => Bottom - Top;

    /// <summary>The smallest frame around the points.</summary>
    public static Frame Around(IEnumerable<FlatPoint> points)
    {
        var frame = new Frame(double.MaxValue, double.MaxValue, double.MinValue, double.MinValue);
        foreach (var p in points)
        {
            frame = new Frame(Math.Min(frame.Left, p.X), Math.Min(frame.Top, p.Y), Math.Max(frame.Right, p.X), Math.Max(frame.Bottom, p.Y));
        }
        return frame;
    }

    public Frame Union(Frame other) => new(
        Math.Min(Left, other.Left), Math.Min(Top, other.Top), Math.Max(Right, other.Right), Math.Max(Bottom, other.Bottom));

    /// <summary>The distance between two frames, 0 when they touch.</summary>
    public double DistanceTo(Frame other)
    {
        var dx = Math.Max(0, Math.Max(other.Left - Right, Left - other.Right));
        var dy = Math.Max(0, Math.Max(other.Top - Bottom, Top - other.Bottom));
        return Math.Sqrt(dx * dx + dy * dy);
    }

    /// <summary>The part of a ring inside the frame (Sutherland and Hodgman's method). Empty when none is.</summary>
    public List<FlatPoint> Clip(List<FlatPoint> ring)
    {
        var around = Around(ring);
        if (around.Left >= Left && around.Right <= Right && around.Top >= Top && around.Bottom <= Bottom) return ring;
        if (around.Right <= Left || around.Left >= Right || around.Bottom <= Top || around.Top >= Bottom) return [];

        var (left, top, right, bottom) = this;
        ring = Cut(ring, p => p.X - left);
        ring = Cut(ring, p => right - p.X);
        ring = Cut(ring, p => p.Y - top);
        return Cut(ring, p => bottom - p.Y);
    }

    // Keeps the points where inside(p) is not negative, and adds those where the ring crosses the edge.
    private static List<FlatPoint> Cut(List<FlatPoint> ring, Func<FlatPoint, double> inside)
    {
        var result = new List<FlatPoint>();
        for (var i = 0; i < ring.Count; i++)
        {
            var (a, b) = (ring[i], ring[(i + 1) % ring.Count]);
            var (da, db) = (inside(a), inside(b));
            if (da >= 0) result.Add(a);
            if (da >= 0 != db >= 0)
            {
                var t = da / (da - db);
                result.Add(new FlatPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
            }
        }
        return result;
    }
}
