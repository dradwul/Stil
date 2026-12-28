namespace Stil.Blazor.Emails;

/// <summary>The addresses an e-mail may have. A reader's mail app has no page to resolve a relative one against.</summary>
internal static class StilEmailUrl
{
    private static readonly string[] Links = ["http", "https", "mailto", "tel"];

    // cid: is an image that the app attaches to the e-mail.
    private static readonly string[] Images = ["http", "https", "cid"];

    public static string Link(string? url) => Check(url, Links, "A link");

    public static string Image(string? url) => Check(url, Images, "An image");

    private static string Check(string? url, string[] schemes, string what)
    {
        var trimmed = url?.Trim();
        return Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && schemes.Contains(uri.Scheme, StringComparer.OrdinalIgnoreCase)
            ? trimmed!
            : throw new InvalidOperationException(
                $"{what} in an e-mail must be a whole address that starts with {string.Join(", ", schemes[..^1])} or {schemes[^1]}, not '{url}'.");
    }
}
