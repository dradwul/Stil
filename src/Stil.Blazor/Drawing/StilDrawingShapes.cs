using System.Globalization;
using System.Net;
using System.Text;

namespace Stil.Blazor;

/// <summary>An arrow. Like the other marks for an image, it has a light edge, so it shows on any picture.</summary>
/// <param name="X1">Where the arrow starts.</param>
/// <param name="Y1">Where the arrow starts.</param>
/// <param name="X2">What the arrow points at.</param>
/// <param name="Y2">What the arrow points at.</param>
public sealed record StilDrawingArrow(double X1, double Y1, double X2, double Y2) : StilDrawingShape
{
    internal override bool IsValid => true;

    internal override StilDrawingBounds Bounds => new(Math.Min(X1, X2), Math.Min(Y1, Y2), Math.Abs(X2 - X1), Math.Abs(Y2 - Y1));

    /// <inheritdoc />
    public override StilDrawingShape Move(double x, double y) => this with { X1 = Add(X1, x), Y1 = Add(Y1, y), X2 = Add(X2, x), Y2 = Add(Y2, y) };

    internal override StilDrawingShape Stretch(double x, double y) => this with { X2 = Add(X2, x), Y2 = Add(Y2, y) };

    // The outlines of the arrow, the rectangle and the ellipse are the same as outline() in
    // stil-drawing.js, which draws them while they are made.
    private protected override string Draw()
    {
        var length = Math.Min(Size * 5, Math.Sqrt((X2 - X1) * (X2 - X1) + (Y2 - Y1) * (Y2 - Y1)));
        var angle = Math.Atan2(Y2 - Y1, X2 - X1);
        string Head(double turn) => string.Create(CultureInfo.InvariantCulture, $"{X2 - length * Math.Cos(angle + turn):0.##} {Y2 - length * Math.Sin(angle + turn):0.##}");
        return Outline(string.Create(CultureInfo.InvariantCulture, $"M{X1:0.##} {Y1:0.##}L{X2:0.##} {Y2:0.##}M{Head(0.5)}L{X2:0.##} {Y2:0.##}L{Head(-0.5)}"));
    }
}

/// <summary>The outline of a rectangle.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public sealed record StilDrawingRectangle(double X, double Y, double Width, double Height) : StilDrawingShape
{
    internal override bool IsValid => Width >= 0 && Height >= 0;

    internal override StilDrawingBounds Bounds => new(X, Y, Width, Height);

    /// <inheritdoc />
    public override StilDrawingShape Move(double x, double y) => this with { X = Add(X, x), Y = Add(Y, y) };

    internal override StilDrawingShape Stretch(double x, double y) => this with { Width = Math.Max(1, Add(Width, x)), Height = Math.Max(1, Add(Height, y)) };

    private protected override string Draw() =>
        Outline(string.Create(CultureInfo.InvariantCulture, $"M{X:0.##} {Y:0.##}h{Width:0.##}v{Height:0.##}h{-Width:0.##}z"));
}

/// <summary>The outline of an ellipse, by the rectangle around it.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
public sealed record StilDrawingEllipse(double X, double Y, double Width, double Height) : StilDrawingShape
{
    internal override bool IsValid => Width >= 0 && Height >= 0;

    internal override StilDrawingBounds Bounds => new(X, Y, Width, Height);

    /// <inheritdoc />
    public override StilDrawingShape Move(double x, double y) => this with { X = Add(X, x), Y = Add(Y, y) };

    internal override StilDrawingShape Stretch(double x, double y) => this with { Width = Math.Max(1, Add(Width, x)), Height = Math.Max(1, Add(Height, y)) };

    private protected override string Draw()
    {
        var radii = string.Create(CultureInfo.InvariantCulture, $"a{Width / 2:0.##} {Height / 2:0.##} 0 1 0 ");
        return Outline(string.Create(CultureInfo.InvariantCulture, $"M{X:0.##} {Y + Height / 2:0.##}{radii}{Width:0.##} 0{radii}{-Width:0.##} 0z"));
    }
}

/// <summary>A text, of one or more lines. Its letters are six times <see cref="StilDrawingShape.Size"/> high.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The baseline of the first line.</param>
/// <param name="Text">The text.</param>
public sealed record StilDrawingText(double X, double Y, string Text) : StilDrawingShape
{
    internal const string Font = "system-ui, 'Segoe UI', Roboto, Arial, sans-serif";

    internal override bool IsValid => !string.IsNullOrWhiteSpace(Text);

    private double FontSize => Size * 6;

    private string[] TextLines => Text.ReplaceLineEndings("\n").Split('\n');

    // About as wide as it is: C# cannot measure text.
    internal override StilDrawingBounds Bounds => new(X, Y - FontSize, TextLines.Max(l => l.Length) * FontSize * 0.55, TextLines.Length * FontSize * 1.25);

    /// <inheritdoc />
    public override StilDrawingShape Move(double x, double y) => this with { X = Add(X, x), Y = Add(Y, y) };

    private protected override string Draw()
    {
        var svg = new StringBuilder();
        svg.Append(CultureInfo.InvariantCulture, $"<text x=\"{X:0.##}\" y=\"{Y:0.##}\" font-family=\"{Font}\" font-size=\"{FontSize:0.##}\" font-weight=\"600\" ");
        svg.Append(CultureInfo.InvariantCulture, $"fill=\"{StilDrawingColor.ToCss(Color)}\" stroke=\"{StilDrawingColor.EdgeOf(Color)}\" stroke-width=\"{Size:0.##}\" stroke-linejoin=\"round\" paint-order=\"stroke\">");
        foreach (var (line, index) in TextLines.Select((l, i) => (l, i)))
        {
            var text = Encode(line);
            svg.Append(CultureInfo.InvariantCulture, $"<tspan x=\"{X:0.##}\" dy=\"{(index == 0 ? 0 : FontSize * 1.25):0.##}\">{(text.Length == 0 ? "&#160;" : text)}</tspan>");
        }

        return svg.Append("</text>").ToString();
    }

    // Without the characters that XML does not allow, which would make the whole drawing unreadable.
    internal static string Encode(string text) =>
        WebUtility.HtmlEncode(new string([.. text.Where(c => !char.IsControl(c) && c is not ('\uFFFE' or '\uFFFF'))]));
}

/// <summary>A number in a circle, to refer to from a text. Its radius is 3.5 times <see cref="StilDrawingShape.Size"/>.</summary>
/// <param name="X">The middle.</param>
/// <param name="Y">The middle.</param>
/// <param name="Number">The number.</param>
public sealed record StilDrawingMarker(double X, double Y, int Number) : StilDrawingShape
{
    internal override bool IsValid => true;

    private double Radius => Size * 3.5;

    internal override StilDrawingBounds Bounds => new(X - Radius, Y - Radius, 2 * Radius, 2 * Radius);

    /// <inheritdoc />
    public override StilDrawingShape Move(double x, double y) => this with { X = Add(X, x), Y = Add(Y, y) };

    private protected override string Draw()
    {
        // Always dark on light, or light on dark for white, so that the number is readable in every color.
        var fill = StilDrawingColor.EdgeOf(Color);
        var ink = fill == StilDrawingColor.Light ? StilDrawingColor.Dark : StilDrawingColor.Light;
        string Circle(string color, double width) => string.Create(CultureInfo.InvariantCulture,
            $"<circle cx=\"{X:0.##}\" cy=\"{Y:0.##}\" r=\"{Radius:0.##}\" fill=\"{fill}\" stroke=\"{color}\" stroke-width=\"{width:0.##}\"/>");
        return Circle(fill, Size * 2) + Circle(StilDrawingColor.ToCss(Color), Size) + string.Create(CultureInfo.InvariantCulture,
            $"<text x=\"{X:0.##}\" y=\"{Y:0.##}\" dy=\"0.35em\" text-anchor=\"middle\" font-family=\"{StilDrawingText.Font}\" font-size=\"{Size * 4:0.##}\" font-weight=\"700\" fill=\"{ink}\">{Number}</text>");
    }
}

/// <summary>The rectangle around a shape, without the width of its lines.</summary>
internal readonly record struct StilDrawingBounds(double X, double Y, double Width, double Height)
{
    public bool IsIn(double width, double height) => X <= width && Y <= height && X + Width >= 0 && Y + Height >= 0;
}
