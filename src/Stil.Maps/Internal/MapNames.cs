using System.Globalization;

namespace Stil.Maps.Internal;

/// <summary>The regions' names in English, Swedish, Norwegian, Danish and Finnish, by their key.</summary>
internal static class MapNames
{
    private static readonly string[] Languages = ["en", "sv", "nb", "da", "fi"];

    private static readonly Lazy<Dictionary<string, string[]>> Names = new(Read);

    /// <summary>The keys that have a name.</summary>
    public static IReadOnlyCollection<string> Keys => Names.Value.Keys;

    /// <summary>The region's name in the culture's language, in English for other languages, or the key itself for an unknown region.</summary>
    public static string Get(string key, CultureInfo culture)
    {
        if (!Names.Value.TryGetValue(key, out var names)) return key;

        var language = culture.TwoLetterISOLanguageName is "nn" or "no" ? "nb" : culture.TwoLetterISOLanguageName;
        var column = Array.IndexOf(Languages, language) + 1;
        return column > 0 && column < names.Length && names[column].Length > 0 ? names[column] : names[1];
    }

    private static Dictionary<string, string[]> Read()
    {
        using var stream = typeof(MapNames).Assembly.GetManifestResourceStream("Stil.Maps.names.txt")
            ?? throw new InvalidOperationException("The regions' names are not in the package.");
        using var reader = new StreamReader(stream);
        var names = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0 || line[0] == '#') continue;
            // The key, then the names in the order of Languages.
            var parts = line.Split('|');
            names.Add(parts[0], parts);
        }
        return names;
    }
}
