using Microsoft.AspNetCore.Components;

namespace Stil.Blazor.Emails;

/// <summary>
/// Base class of what goes in a <see cref="StilEmail"/>. It has the frame's colors and font, which
/// each element must have in its own style, since many e-mail apps read nothing else.
/// </summary>
public abstract class StilEmailPart : ComponentBase
{
    private static readonly StilEmailPalette Standard = new();

    [CascadingParameter]
    private StilEmail? Email { get; set; }

    internal StilEmailPalette Palette => Email?.Palette ?? Standard;

    internal string Font => $"font-family:{Email?.FontFamily ?? StilEmail.SystemFonts};";

    internal string Start => Email?.RightToLeft == true ? "right" : "left";

    internal string End => Email?.RightToLeft == true ? "left" : "right";

    internal int ContentWidth => (Email?.Width ?? 600) - 2 * StilEmail.Padding;
}
