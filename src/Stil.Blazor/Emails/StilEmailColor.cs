using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Stil.Blazor.Emails;

/// <summary>
/// A color as linear sRGB. E-mail apps know no custom properties, light-dark() or relative colors, so
/// what Stil's derived.css computes in the browser is computed here, with the same constants.
/// </summary>
internal readonly partial record struct StilEmailColor(double R, double G, double B)
{
    public double Luminance => 0.2126 * R + 0.7152 * G + 0.0722 * B;

    public static double Contrast(StilEmailColor a, StilEmailColor b)
    {
        var (light, dark) = a.Luminance > b.Luminance ? (a.Luminance, b.Luminance) : (b.Luminance, a.Luminance);
        return (light + 0.05) / (dark + 0.05);
    }

    /// <summary>Text on this color: white, or a soft dark gray that darkens only where AA needs it (--_fg).</summary>
    public StilEmailColor Text()
    {
        var gray = Math.Clamp((Luminance + 0.05) / 4.6 - 0.05, 0, 0.0466);
        return Luminance < 0.1791 ? new(1, 1, 1) : new(gray, gray, gray);
    }

    /// <summary>This color, dark enough to read as text on the light surfaces (--_ink).</summary>
    public StilEmailColor Ink()
    {
        var scale = Math.Min(1, 0.15 / (Luminance + 0.0001));
        return new(R * scale, G * scale, B * scale);
    }

    /// <summary>This color, light enough to read as text on the dark surfaces (--_ink in dark mode).</summary>
    public StilEmailColor DarkInk()
    {
        var scale = Math.Min(1, 0.7 / (1.0001 - Luminance));
        return new(1 - (1 - R) * scale, 1 - (1 - G) * scale, 1 - (1 - B) * scale);
    }

    /// <summary>The color as #rrggbb.</summary>
    public override string ToString() => $"#{Encode(R):x2}{Encode(G):x2}{Encode(B):x2}";

    /// <summary>Reads a CSS color: hex, rgb(), hsl(), oklch() or a name. Null for anything else, such as var().</summary>
    public static StilEmailColor? Parse(string value)
    {
        value = value.Trim().ToLowerInvariant();
        if (value.StartsWith('#'))
        {
            var hex = value[1..];
            if (hex.Length == 3)
            {
                hex = string.Concat(hex.Select(c => $"{c}{c}"));
            }

            return hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var rgb)
                ? FromBytes(rgb >> 16, (rgb >> 8) & 255, rgb & 255)
                : null;
        }

        if (Function().Match(value) is { Success: true } function)
        {
            var parts = Part().Matches(function.Groups["arguments"].Value);
            return parts.Count != 3 ? null : function.Groups["name"].Value switch
            {
                "rgb" or "rgba" => FromBytes(Number(parts[0], 255), Number(parts[1], 255), Number(parts[2], 255)),
                "hsl" or "hsla" => FromHsl(Number(parts[0], 360), Number(parts[1], 1, 100), Number(parts[2], 1, 100)),
                _ => FromOklch(Number(parts[0], 1), Number(parts[1], 0.4), Number(parts[2], 360)),
            };
        }

        // .NET has the names of CSS, but only the American spelling of gray. Its system colors are not in CSS.
        var named = Color.FromName(value.Replace("grey", "gray", StringComparison.Ordinal));
        return named is { IsKnownColor: true, IsSystemColor: false, A: 255 } ? FromBytes(named.R, named.G, named.B) : null;
    }

    // A part of a color function: a percentage of `whole`, or a number (over `scale`).
    private static double Number(Match part, double whole, double scale = 1)
    {
        var number = double.Parse(part.Groups["number"].Value, CultureInfo.InvariantCulture);
        return part.Groups["unit"].Value == "%" ? number / 100 * whole : number / scale;
    }

    private static StilEmailColor FromBytes(double r, double g, double b) => new(Decode(r / 255), Decode(g / 255), Decode(b / 255));

    private static StilEmailColor FromHsl(double hue, double saturation, double lightness)
    {
        var amount = saturation * Math.Min(lightness, 1 - lightness);
        double Channel(double n)
        {
            var k = (((n + hue / 30) % 12) + 12) % 12;
            return Decode(lightness - amount * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)));
        }

        return new(Channel(0), Channel(8), Channel(4));
    }

    private static StilEmailColor FromOklch(double lightness, double chroma, double hue)
    {
        var (sin, cos) = Math.SinCos(hue * Math.PI / 180);
        var (a, b) = (chroma * cos, chroma * sin);
        var l = Math.Pow(lightness + 0.3963377774 * a + 0.2158037573 * b, 3);
        var m = Math.Pow(lightness - 0.1055613458 * a - 0.0638541728 * b, 3);
        var s = Math.Pow(lightness - 0.0894841775 * a - 1.2914855480 * b, 3);
        // A color outside sRGB is cut off to it, as an e-mail app would.
        return new(
            Math.Clamp(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s, 0, 1),
            Math.Clamp(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s, 0, 1),
            Math.Clamp(-0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s, 0, 1));
    }

    private static double Decode(double channel)
    {
        channel = Math.Clamp(channel, 0, 1);
        return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
    }

    private static int Encode(double channel)
    {
        channel = Math.Clamp(channel, 0, 1);
        return (int)Math.Round(255 * (channel <= 0.0031308 ? channel * 12.92 : 1.055 * Math.Pow(channel, 1 / 2.4) - 0.055));
    }

    // Three parts: a color you can see through has no place in an e-mail.
    [GeneratedRegex(@"^(?<name>rgba?|hsla?|oklch)\((?<arguments>[^()/]*)\)$")]
    private static partial Regex Function();

    [GeneratedRegex(@"(?<number>[+-]?(?:\d+\.?\d*|\.\d+))(?<unit>%|deg)?")]
    private static partial Regex Part();
}
