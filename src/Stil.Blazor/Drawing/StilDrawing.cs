using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Stil.Blazor;

/// <summary>
/// A drawing from <c>StilDrawingPad</c> or <c>StilImageAnnotator</c>: its shapes, in the order they were drawn, in a coordinate
/// system of its own. It is data, so it can be saved as JSON and changed later.
/// </summary>
/// <param name="Width">The width of the drawing, in its own units.</param>
/// <param name="Height">The height of the drawing, in the same units.</param>
/// <param name="Shapes">The shapes. The last one is on top.</param>
public sealed record StilDrawing(double Width, double Height, IReadOnlyList<StilDrawingShape> Shapes)
{
    /// <summary>The drawing as JSON, to save it.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, StilDrawingJson.Default.StilDrawing);

    /// <summary>Reads a drawing that <see cref="ToJson"/> wrote.</summary>
    /// <exception cref="JsonException">The text is not a drawing.</exception>
    public static StilDrawing FromJson(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var drawing = JsonSerializer.Deserialize(json, StilDrawingJson.Default.StilDrawing);
        if (drawing is not { Width: > 0, Height: > 0, Shapes: { } shapes } || shapes.Any(s => s is not { IsValid: true }))
        {
            throw new JsonException("The JSON is not a drawing: it needs a width, a height and a list of shapes.");
        }

        return drawing;
    }

    /// <summary>
    /// The drawing as an SVG document. Colors of the theme are CSS variables, so in a page the
    /// drawing follows the theme and its color mode; other programs than a browser may not know
    /// them, and <c>StilDrawingPad.ToSvgAsync</c> writes them as plain colors.
    /// </summary>
    /// <param name="background">A CSS color behind the drawing. The default is none.</param>
    /// <param name="description">What the drawing shows, for those who cannot see it.</param>
    public string ToSvg(string? background = null, string? description = null)
    {
        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture, $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Width:0.##} {Height:0.##}\"");
        svg.Append(string.IsNullOrWhiteSpace(description) ? ">" : $" role=\"img\"><title>{StilDrawingText.Encode(description)}</title>");
        if (background is not null)
        {
            svg.Append($"<rect width=\"100%\" height=\"100%\" fill=\"{StilDrawingColor.ToCss(background)}\"/>");
        }

        foreach (var shape in Shapes)
        {
            svg.Append(shape.Markup);
        }

        return svg.Append("</svg>").ToString();
    }
}

/// <summary>A shape of a <see cref="StilDrawing"/>.</summary>
// JSON made by the source generator sets a property that the text leaves out to null or 0, not to
// its default, so the properties turn those into the default.
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(StilDrawingStroke), "stroke")]
[JsonDerivedType(typeof(StilDrawingArrow), "arrow")]
[JsonDerivedType(typeof(StilDrawingRectangle), "rectangle")]
[JsonDerivedType(typeof(StilDrawingEllipse), "ellipse")]
[JsonDerivedType(typeof(StilDrawingText), "text")]
[JsonDerivedType(typeof(StilDrawingMarker), "marker")]
public abstract record StilDrawingShape
{
    // The SVG of each shape, made once. Kept outside the record, since "with" copies fields.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<StilDrawingShape, string> Markups = [];

    private protected StilDrawingShape()
    {
    }

    /// <summary>Identifies the shape in its drawing.</summary>
    public string Id { get; init => field = string.IsNullOrEmpty(value) ? NewId() : value; } = NewId();

    /// <summary>
    /// A color of the theme (<c>text</c>, <c>primary</c>, <c>danger</c>, <c>warning</c>, <c>success</c>
    /// or <c>info</c>), or any CSS color.
    /// </summary>
    public string Color { get; init => field = value ?? StilDrawingColor.Text; } = StilDrawingColor.Text;

    /// <summary>
    /// The width of the lines, in the drawing's units; a text and a marker grow with it. A pen's line
    /// is this wide at normal pressure. The default is 4.
    /// </summary>
    public double Size { get; init => field = value > 0 ? value : 4; } = 4;

    /// <summary>The same shape somewhere else.</summary>
    /// <param name="x">How far to the right, in the drawing's units.</param>
    /// <param name="y">How far down.</param>
    public abstract StilDrawingShape Move(double x, double y);

    /// <summary>The same shape with its far corner somewhere else, or null for a shape that has none.</summary>
    internal virtual StilDrawingShape? Stretch(double x, double y) => null;

    [JsonIgnore]
    internal abstract StilDrawingBounds Bounds { get; }

    [JsonIgnore]
    internal string Markup => Markups.GetValue(this, static shape => shape.Draw());

    [JsonIgnore]
    internal abstract bool IsValid { get; }

    internal static string NewId() => Guid.NewGuid().ToString("n")[..8];

    /// <summary>The shape as SVG elements, with everything in it encoded.</summary>
    private protected abstract string Draw();

    /// <summary>A path in the shape's color, with an edge that shows it on any picture.</summary>
    private protected string Outline(string path)
    {
        string Path(string color, double width) => string.Create(CultureInfo.InvariantCulture,
            $"<path d=\"{path}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"{width:0.##}\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");
        return Path(StilDrawingColor.EdgeOf(Color), Size * 2) + Path(StilDrawingColor.ToCss(Color), Size);
    }

    // Two decimals, so that a shape that is moved does not collect the errors of the additions.
    private protected static double Add(double value, double distance) => Math.Round(value + distance, 2);
}

/// <summary>A point of a stroke, with the pressure of the pen from 0 to 1. A mouse or a finger gives 0.5.</summary>
public readonly record struct StilDrawingPoint(double X, double Y, double Pressure = 0.5);

/// <summary>A line drawn by hand, with the pen or the highlighter.</summary>
/// <param name="Points">The points of the line. A single point is a dot.</param>
public sealed record StilDrawingStroke([property: JsonConverter(typeof(StilDrawingPointsConverter))] IReadOnlyList<StilDrawingPoint> Points) : StilDrawingShape
{
    /// <summary>A wide, see-through line of even width.</summary>
    public bool Highlighter { get; init; }

    internal override bool IsValid => Points is { Count: > 0 };

    internal override StilDrawingBounds Bounds
    {
        get
        {
            var (x, y) = (Points.Min(p => p.X), Points.Min(p => p.Y));
            return new(x, y, Points.Max(p => p.X) - x, Points.Max(p => p.Y) - y);
        }
    }

    /// <inheritdoc />
    public override StilDrawingShape Move(double x, double y) =>
        this with { Points = [.. Points.Select(p => p with { X = Add(p.X, x), Y = Add(p.Y, y) })] };

    private protected override string Draw()
    {
        var color = StilDrawingColor.ToCss(Color, Highlighter);
        var svg = new StringBuilder();
        foreach (var (path, width) in Lines())
        {
            svg.Append(CultureInfo.InvariantCulture, $"<path d=\"{path}\" fill=\"none\" stroke=\"{color}\" stroke-width=\"{width:0.##}\" stroke-linecap=\"round\" stroke-linejoin=\"round\"");
            svg.Append(Highlighter ? " stroke-opacity=\"0.4\"/>" : "/>");
        }

        return svg.ToString();
    }

    /// <summary>
    /// The stroke as paths of one width each: a line's width follows the pressure in small steps,
    /// and a new path starts where it changes. It curves through the middle between the points.
    /// The same as lines() in stil-drawing.js, which draws the stroke while it is made.
    /// </summary>
    internal IEnumerable<(string Path, double Width)> Lines()
    {
        var path = new StringBuilder();
        Append("M", Points[0]);
        if (Points.Count == 1)
        {
            // A dot: a tiny line with round caps.
            yield return (path.Append("h0.01").ToString(), WidthAt(Points[0]));
            yield break;
        }

        var width = WidthAt(Points[0]);
        for (var i = 1; i < Points.Count - 1; i++)
        {
            var middle = Middle(Points[i], Points[i + 1]);
            if (WidthAt(Points[i]) is var next && next != width)
            {
                var start = Middle(Points[i - 1], Points[i]);
                if (i == 1)
                {
                    Append("L", start);
                }

                yield return (path.ToString(), width);
                path.Clear();
                Append("M", start);
                width = next;
            }

            Append("Q", Points[i]);
            Append(" ", middle);
        }

        Append("L", Points[^1]);
        yield return (path.ToString(), width);

        void Append(string command, StilDrawingPoint point) =>
            path.Append(CultureInfo.InvariantCulture, $"{command}{point.X:0.##} {point.Y:0.##}");
    }

    private double WidthAt(StilDrawingPoint point)
    {
        if (Highlighter)
        {
            return Size * 4;
        }

        var step = Math.Max(Size / 8, 0.25);
        return Math.Max(step, Math.Floor(Size * (0.4 + 1.2 * point.Pressure) / step + 0.5) * step);
    }

    private static StilDrawingPoint Middle(StilDrawingPoint a, StilDrawingPoint b) => new((a.X + b.X) / 2, (a.Y + b.Y) / 2);
}

/// <summary>A color to choose in <c>StilDrawingPad</c> and <c>StilImageAnnotator</c>.</summary>
/// <param name="Value">A color of the theme (see the constants), or any CSS color.</param>
/// <param name="Name">What the color is called, for a screen reader and the tooltip.</param>
public sealed record StilDrawingColor(string Value, string Name)
{
    /// <summary>The text color: dark in light mode, and light in dark mode.</summary>
    public const string Text = "text";

    /// <summary>The theme's primary color.</summary>
    public const string Primary = "primary";

    /// <summary>The theme's danger color, red unless the theme changes it.</summary>
    public const string Danger = "danger";

    /// <summary>The theme's warning color, yellow unless the theme changes it.</summary>
    public const string Warning = "warning";

    /// <summary>The theme's success color, green unless the theme changes it.</summary>
    public const string Success = "success";

    /// <summary>The theme's info color, blue unless the theme changes it.</summary>
    public const string Info = "info";

    internal const string Light = "#fff";
    internal const string Dark = "#1f2328";

    /// <summary>The color around a mark on an image: light, or dark around a white mark.</summary>
    internal static string EdgeOf(string color) => color.ToLowerInvariant() is "#fff" or "#ffffff" or "white" ? Dark : Light;

    /// <summary>
    /// The CSS of a color, safe in an attribute. A line in a color of the theme is mixed with the
    /// text color, since the theme's colors are made for surfaces and too light for thin lines.
    /// </summary>
    internal static string ToCss(string color, bool plain = false)
    {
        const string ink = "var(--stil-color-text, #1f2328)";
        var themed = color switch
        {
            Primary => "var(--stil-color-primary, #34dbbf)",
            Danger => "var(--stil-color-danger, #db3434)",
            Warning => "var(--stil-color-warning, #ebc444)",
            Success => "var(--stil-color-success, #34db58)",
            Info => "var(--stil-color-info, #34c2db)",
            _ => null
        };
        if (themed is not null)
        {
            return plain ? themed : $"color-mix(in srgb, {themed} 75%, {ink})";
        }

        // Saved drawings can come from anywhere, so a color must look like one, and never fetch something.
        return color != Text && color.All(c => char.IsAsciiLetterOrDigit(c) || "#(),.%/- ".Contains(c)) && !color.Contains("url", StringComparison.OrdinalIgnoreCase)
            ? color
            : ink;
    }
}

/// <summary>Points as one list of numbers, x, y, pressure, x, y, pressure, …, since a drawing has many.</summary>
internal sealed class StilDrawingPointsConverter : JsonConverter<IReadOnlyList<StilDrawingPoint>>
{
    public override IReadOnlyList<StilDrawingPoint> Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("The points of a stroke are a list of numbers.");
        }

        var numbers = new List<double>();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.Number)
            {
                throw new JsonException("The points of a stroke are a list of numbers.");
            }

            numbers.Add(reader.GetDouble());
        }

        return numbers.Count % 3 == 0 ? ToPoints(numbers) : throw new JsonException("Each point of a stroke has three numbers: x, y and pressure.");
    }

    public override void Write(Utf8JsonWriter writer, IReadOnlyList<StilDrawingPoint> value, JsonSerializerOptions options)
    {
        writer.WriteStartArray();
        foreach (var point in value)
        {
            writer.WriteNumberValue(Math.Round(point.X, 2));
            writer.WriteNumberValue(Math.Round(point.Y, 2));
            writer.WriteNumberValue(Math.Round(point.Pressure, 2));
        }

        writer.WriteEndArray();
    }

    internal static StilDrawingPoint[] ToPoints(IReadOnlyList<double> numbers)
    {
        var points = new StilDrawingPoint[numbers.Count / 3];
        for (var i = 0; i < points.Length; i++)
        {
            points[i] = new StilDrawingPoint(numbers[3 * i], numbers[3 * i + 1], Math.Clamp(numbers[3 * i + 2], 0, 1));
        }

        return points;
    }
}

// A database can store the properties in another order (jsonb does), so "type" may come later.
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, AllowOutOfOrderMetadataProperties = true, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault)]
[JsonSerializable(typeof(StilDrawing))]
internal sealed partial class StilDrawingJson : JsonSerializerContext;
