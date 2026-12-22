using System.Globalization;

namespace Stil.Maps.Internal;

/// <summary>One step of a color scale. <see cref="From"/> or <see cref="To"/> is null for a step without that end.</summary>
internal sealed record MapStep(double? From, double? To, string Color);

/// <summary>A color scale in steps, which are easier to tell apart and to find in the legend than a smooth one.</summary>
internal sealed class MapScale
{
    /// <summary>Round sizes of a step, times a power of ten.</summary>
    private static readonly double[] RoundSizes = [1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10];

    private MapScale(IReadOnlyList<MapStep> steps) => Steps = steps;

    public IReadOnlyList<MapStep> Steps { get; }

    /// <summary>The step a value is in. A step has its lower end, and the last one its upper end too.</summary>
    public int IndexOf(double value)
    {
        for (var i = Steps.Count - 1; i > 0; i--)
        {
            if (value >= Steps[i].From) return i;
        }
        return 0;
    }

    /// <summary>Equal steps with round limits, at most <paramref name="count"/>.</summary>
    public static MapScale Sequential(IReadOnlyCollection<double> values, int count)
    {
        var (min, max) = (values.Min(), values.Max());
        if (min == max) return new([new(min, max, Tint("var(--_map)", 1, 2))]);

        double size, start;
        var tries = (max - min) / count;
        do
        {
            size = RoundUp(tries);
            start = Math.Floor(Clean(min / size)) * size;
            tries = size * 1.0001;
        }
        while (Clean((max - start) / size) > count);

        var needed = (int)Math.Ceiling(Clean((max - start) / size));
        return new([.. Enumerable.Range(0, needed)
            .Select(i => new MapStep(Clean(start + i * size), Clean(start + (i + 1) * size), Tint("var(--_map)", i, needed)))]);
    }

    /// <summary>Equal steps with round sizes on both sides of a midpoint, at most <paramref name="count"/> or one more.</summary>
    public static MapScale Diverging(IReadOnlyCollection<double> values, double midpoint, int count)
    {
        var sides = Math.Max(1, (count + 1) / 2);
        var farthest = values.Max(v => Math.Abs(v - midpoint));
        var size = farthest == 0 ? 1 : RoundUp(farthest / sides);
        var needed = farthest == 0 ? 1 : (int)Math.Ceiling(Clean(farthest / size));
        return new([.. Enumerable.Range(-needed, 2 * needed).Select(i => new MapStep(
            Clean(midpoint + i * size), Clean(midpoint + (i + 1) * size),
            i < 0 ? Tint("var(--_low)", -i - 1, needed) : Tint("var(--_high)", i, needed)))]);
    }

    /// <summary>Steps with the app's own limits: below the first, between them, and from the last.</summary>
    public static MapScale FromLimits(IEnumerable<double> limits, double? midpoint)
    {
        var sorted = limits.Where(double.IsFinite).Distinct().Order().ToList();
        var ends = new List<(double? From, double? To)>();
        for (var i = 0; i <= sorted.Count; i++)
        {
            ends.Add((i == 0 ? null : sorted[i - 1], i == sorted.Count ? null : sorted[i]));
        }

        // The steps below the midpoint; the one that holds it counts as above.
        var low = midpoint is { } middle ? ends.Count(e => e.To <= middle) : 0;
        var high = ends.Count - low;
        return new([.. ends.Select((e, i) => new MapStep(e.From, e.To,
            midpoint is null ? Tint("var(--_map)", i, ends.Count)
            : i < low ? Tint("var(--_low)", low - 1 - i, low)
            : Tint("var(--_high)", i - low, high)))]);
    }

    /// <summary>
    /// The color of step <paramref name="index"/> of <paramref name="count"/>: from mostly the surface, through the
    /// color itself, to the color with some of the text color in it. That way the steps differ clearly also when the
    /// theme's color is a light one, and in dark mode the strongest is the lightest.
    /// </summary>
    internal static string Tint(string color, int index, int count)
    {
        const double full = 0.6;
        var t = count == 1 ? full : (double)index / (count - 1);
        return t <= full
            ? $"color-mix(in oklab, {color} {Percent(0.28 + 0.72 * t / full)}, var(--_surface))"
            : $"color-mix(in oklab, {color}, var(--_deep) {Percent(0.5 * (t - full) / (1 - full))})";
    }

    private static string Percent(double share) => (share * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    private static double RoundUp(double size)
    {
        var power = Math.Pow(10, Math.Floor(Math.Log10(size)));
        return Clean(RoundSizes.First(s => s * power >= size * (1 - 1e-9)) * power);
    }

    /// <summary>The nearest round number that is not higher, for a positive value.</summary>
    public static double RoundDown(double value)
    {
        var power = Math.Pow(10, Math.Floor(Math.Log10(value)));
        return Clean(RoundSizes.Last(s => s == RoundSizes[0] || s * power <= value * (1 + 1e-9)) * power);
    }

    /// <summary>Without the rounding errors of binary fractions, so 0.30000000000000004 is 0.3.</summary>
    private static double Clean(double value) => double.Parse(value.ToString("G12", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
}
