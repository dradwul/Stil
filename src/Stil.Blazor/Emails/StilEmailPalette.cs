using System.Globalization;
using Stil.Blazor.Components;

namespace Stil.Blazor.Emails;

/// <summary>The theme's colors written out, for the light e-mail and for the apps that follow dark mode.</summary>
internal sealed class StilEmailPalette
{
    private readonly StilTheme?[] _themes;

    /// <param name="themes">The themes to look in, the one that wins first.</param>
    public StilEmailPalette(params StilTheme?[] themes)
    {
        _themes = themes;
        (Page, DarkPage) = Pair("--stil-color-surface-muted", "#f1f3f5", "#262a30");
        (Surface, DarkSurface) = Pair("--stil-color-surface", "#ffffff", "#1b1e23");
        (Text, DarkText) = Pair("--stil-color-text", "#1f2328", "#e6e8eb");
        (Muted, DarkMuted) = Pair("--stil-color-text-muted", "#59636e", "#9da7b3");
        (Border, DarkBorder) = Pair("--stil-color-border", "#d0d7de", "#343a42");
        var primary = Single("--stil-color-primary", "#34dbbf");
        var (accent, darkAccent) = Value("--stil-color-accent") is null ? (primary.Ink(), null) : Read("--stil-color-accent");
        // A theme can be dark in light mode too.
        Accent = StilEmailColor.Contrast(accent, Surface) >= 4.5 ? accent : primary.DarkInk();
        DarkAccent = darkAccent ?? (Value("--stil-color-accent") is null ? primary : accent).DarkInk();
        Radius = Pixels(Value("--stil-radius-md")) ?? 4;
    }

    // The page around the card, also the color of the boxes in it.
    public StilEmailColor Page { get; }
    public StilEmailColor DarkPage { get; }
    public StilEmailColor Surface { get; }
    public StilEmailColor DarkSurface { get; }
    public StilEmailColor Text { get; }
    public StilEmailColor DarkText { get; }
    public StilEmailColor Muted { get; }
    public StilEmailColor DarkMuted { get; }
    public StilEmailColor Border { get; }
    public StilEmailColor DarkBorder { get; }
    public StilEmailColor Accent { get; }
    public StilEmailColor DarkAccent { get; }

    /// <summary>The corner radius in pixels, since e-mail apps have no root font size to rely on.</summary>
    public int Radius { get; }

    /// <summary>A variant's color and the text on it.</summary>
    public (StilEmailColor Fill, StilEmailColor Text) Fill(StilVariant variant)
    {
        var (name, standard) = variant switch
        {
            StilVariant.Secondary => ("secondary", "#a6dbd2"),
            StilVariant.Success => ("success", "#34db58"),
            StilVariant.Danger => ("danger", "#db3434"),
            StilVariant.Warning => ("warning", "#ebc444"),
            StilVariant.Info => ("info", "#34c2db"),
            _ => ("primary", "#34dbbf"),
        };
        var fill = Single($"--stil-color-{name}", standard);
        return (fill, Value($"--stil-color-{name}-contrast") is null ? fill.Text() : Read($"--stil-color-{name}-contrast").Light);
    }

    private StilEmailColor Single(string token, string standard) => Value(token) is null ? StilEmailColor.Parse(standard)!.Value : Read(token).Light;

    // A theme that sets one color, not light-dark(), has said nothing about dark mode. Dark mode then keeps
    // Stil's own, since a mix of the two could not be read.
    private (StilEmailColor Light, StilEmailColor Dark) Pair(string token, string light, string dark)
    {
        var (own, ownDark) = Value(token) is null ? (StilEmailColor.Parse(light)!.Value, null) : Read(token);
        return (own, ownDark ?? StilEmailColor.Parse(dark)!.Value);
    }

    // The color the theme sets, and the one for dark mode when it is light-dark().
    private (StilEmailColor Light, StilEmailColor? Dark) Read(string token)
    {
        var value = Value(token)!;
        if (value.StartsWith("light-dark(", StringComparison.OrdinalIgnoreCase) && value.EndsWith(')'))
        {
            // The two can have commas of their own.
            var inner = value["light-dark(".Length..^1];
            var depth = 0;
            for (var i = 0; i < inner.Length; i++)
            {
                depth += inner[i] switch { '(' => 1, ')' => -1, _ => 0 };
                if (inner[i] == ',' && depth == 0)
                {
                    return (Color(token, inner[..i]), Color(token, inner[(i + 1)..]));
                }
            }
        }

        return (Color(token, value), null);
    }

    private static StilEmailColor Color(string token, string value) => StilEmailColor.Parse(value) ?? throw new InvalidOperationException(
        $"The theme's {token} is '{value.Trim()}', which an e-mail app cannot read and Stil cannot write out. " +
        "Use hex, rgb(), hsl(), oklch() or a color name, or give the e-mail a Theme of its own.");

    private string? Value(string token) => _themes.Select(theme => theme?.Find(token)).FirstOrDefault(value => value is not null);

    private static int? Pixels(string? length)
    {
        length = length?.Trim().ToLowerInvariant();
        var (number, scale) = length switch
        {
            null => ("", 1),
            _ when length.EndsWith("rem", StringComparison.Ordinal) => (length[..^3], 16),
            _ when length.EndsWith("px", StringComparison.Ordinal) => (length[..^2], 1),
            _ => (length, 1),
        };
        return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value is >= 0 and < 1000
            ? (int)Math.Round(value * scale)
            : null;
    }
}
