namespace Stil.Maps.Internal;

/// <summary>A point on the flat map. Y grows downwards, as in SVG.</summary>
internal readonly record struct FlatPoint(double X, double Y);

/// <summary>Turns places on the earth into points on a flat map.</summary>
internal abstract class MapProjection
{
    private protected const double Radians = Math.PI / 180;

    public abstract FlatPoint Project(MapPoint point);

    /// <summary>Whether the numbers can be a place on this map.</summary>
    public virtual bool Has(MapPoint point) => Math.Abs(point.Longitude) <= 180 && Math.Abs(point.Latitude) <= 90;

    /// <summary>The whole world, in the Natural Earth projection: a compromise that looks right and keeps sizes nearly right.</summary>
    public static MapProjection World { get; } = new NaturalEarth();

    /// <summary>A part of the world around a center, with every region's area right (Lambert's azimuthal equal-area projection).</summary>
    public static MapProjection Around(double longitude, double latitude) => new EqualArea(longitude, latitude);

    /// <summary>No projection: x is the longitude and y the latitude, in the plan's own unit.</summary>
    public static MapProjection Plan(bool down) => new Flat(down);

    private sealed class Flat(bool down) : MapProjection
    {
        public override FlatPoint Project(MapPoint point) => new(point.Longitude, down ? point.Latitude : -point.Latitude);

        public override bool Has(MapPoint point) => double.IsFinite(point.Longitude) && double.IsFinite(point.Latitude);
    }

    private sealed class NaturalEarth : MapProjection
    {
        // The polynomials of Tom Patterson and Bojan Šavrič.
        public override FlatPoint Project(MapPoint point)
        {
            var lambda = point.Longitude * Radians;
            var phi = point.Latitude * Radians;
            var p2 = phi * phi;
            var p4 = p2 * p2;
            return new FlatPoint(
                lambda * (0.8707 - 0.131979 * p2 + p4 * (-0.013791 + p4 * (0.003971 * p2 - 0.001529 * p4))),
                -phi * (1.007226 + p2 * (0.015085 + p4 * (-0.044475 + 0.028874 * p2 - 0.005916 * p4))));
        }
    }

    private sealed class EqualArea(double longitude, double latitude) : MapProjection
    {
        private readonly double _center = longitude * Radians;
        private readonly double _sin = Math.Sin(latitude * Radians);
        private readonly double _cos = Math.Cos(latitude * Radians);

        public override FlatPoint Project(MapPoint point)
        {
            var lambda = point.Longitude * Radians - _center;
            var phi = point.Latitude * Radians;
            var (sin, cos) = (Math.Sin(phi), Math.Cos(phi));
            // The opposite side of the earth has no point of its own: it lies all around the edge.
            var k = Math.Sqrt(2 / Math.Max(1e-9, 1 + _sin * sin + _cos * cos * Math.Cos(lambda)));
            return new FlatPoint(k * cos * Math.Sin(lambda), -k * (_cos * sin - _sin * cos * Math.Cos(lambda)));
        }
    }
}
