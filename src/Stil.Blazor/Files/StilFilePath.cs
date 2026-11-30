namespace Stil.Blazor;

/// <summary>
/// The paths and names of an <see cref="IStilFileSource"/>. A path starts with <c>/</c> and separates
/// folders with <c>/</c>, such as <c>/Invoices/2026/March.pdf</c>; <c>/</c> alone is the top folder.
/// Every source uses these rules, so a name that one source refuses is refused by all of them.
/// </summary>
public static class StilFilePath
{
    /// <summary>The top folder.</summary>
    public const string Root = "/";

    /// <summary>The longest name allowed, in characters.</summary>
    public const int MaxNameLength = 255;

    private static readonly Dictionary<string, string> ContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = "image/png",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".gif"] = "image/gif",
        [".webp"] = "image/webp",
        [".avif"] = "image/avif",
        [".svg"] = "image/svg+xml",
        [".ico"] = "image/x-icon",
        [".pdf"] = "application/pdf",
        [".txt"] = "text/plain",
        [".md"] = "text/markdown",
        [".csv"] = "text/csv",
        [".json"] = "application/json",
        [".xml"] = "application/xml",
        [".html"] = "text/html",
        [".htm"] = "text/html",
        [".css"] = "text/css",
        [".js"] = "text/javascript",
        [".zip"] = "application/zip",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".mp3"] = "audio/mpeg",
        [".mp4"] = "video/mp4",
    };

    /// <summary>
    /// Whether a file or folder may have this name: not empty or only spaces, not <c>.</c> or <c>..</c>, at
    /// most <see cref="MaxNameLength"/> characters, and without <c>/</c>, <c>\</c> or a control character.
    /// </summary>
    public static bool IsValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && name is not ("." or "..")
        && name.Length <= MaxNameLength
        && !name.Any(c => c is '/' or '\\' || char.IsControl(c));

    /// <summary>
    /// The path in its one form (<c>/a/b</c>: a leading <c>/</c>, no trailing <c>/</c>), or null when a part of
    /// it is not a valid name. An empty path is the top folder.
    /// </summary>
    public static string? Normalize(string? path)
    {
        if (string.IsNullOrEmpty(path) || path == Root)
        {
            return Root;
        }

        var parts = path.Split('/');
        // A leading / gives an empty first part; any other empty part (a // or a trailing /) is not allowed.
        var names = parts[0].Length == 0 ? parts[1..] : parts;
        return names.All(IsValidName) ? Root + string.Join('/', names) : null;
    }

    /// <summary>The path of a name in a folder.</summary>
    public static string Combine(string folder, string name) =>
        folder is Root or "" ? Root + name : $"{folder.TrimEnd('/')}/{name}";

    /// <summary>The last part of a path; empty for the top folder.</summary>
    public static string NameOf(string path) => path is Root or "" ? "" : path[(path.TrimEnd('/').LastIndexOf('/') + 1)..].TrimEnd('/');

    /// <summary>The folder a path is in; the top folder for a path at the top, and for the top folder itself.</summary>
    public static string FolderOf(string path)
    {
        var trimmed = path.TrimEnd('/');
        var slash = trimmed.LastIndexOf('/');
        return slash <= 0 ? Root : trimmed[..slash];
    }

    /// <summary>Whether a path is the folder itself or inside it, at any depth.</summary>
    public static bool IsInside(string path, string folder, StringComparison comparison = StringComparison.OrdinalIgnoreCase) =>
        folder is Root or ""
        || string.Equals(path, folder, comparison)
        || path.StartsWith(folder.TrimEnd('/') + "/", comparison);

    /// <summary>A file's media type from its extension, such as <c>image/png</c>, or null when it is not known.</summary>
    public static string? ContentTypeOf(string name) =>
        ContentTypes.TryGetValue(Path.GetExtension(name), out var type) ? type : null;
}
