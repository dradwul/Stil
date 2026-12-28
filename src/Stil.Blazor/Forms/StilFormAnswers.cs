using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Stil.Blazor.Components;

/// <summary>
/// A file in an answer: its name, size and type as the browser gave them, and an id that the app
/// sets when it has stored the file. What is in the file is not part of the answer.
/// </summary>
/// <param name="Name">The file's name, from the user's computer. Do not use it as a path.</param>
/// <param name="Size">The size in bytes.</param>
/// <param name="ContentType">The type, such as <c>application/pdf</c>.</param>
/// <param name="Id">Where the app stored the file: a key or an address of your own.</param>
public sealed record StilFormFile(string Name, long Size, string? ContentType = null, string? Id = null);

/// <summary>
/// The answers to a form (<see cref="StilFormData"/>): an object with a value for each field that
/// has one, under the field's key. <see cref="StilFormFieldType"/> says what each type stores. Read
/// and write it as JSON with <see cref="StilFormJson"/>. An answer from a client can hold anything,
/// so check it with <see cref="StilFormValidator.Validate"/> and use the answers it returns.
/// </summary>
public sealed class StilFormAnswers
{
    private const string DateFormat = "yyyy-MM-dd";

    public StilFormAnswers()
        : this([])
    {
    }

    /// <summary>Answers with these values, by field key.</summary>
    public StilFormAnswers(JsonObject values)
    {
        ArgumentNullException.ThrowIfNull(values);
        Values = values;
    }

    /// <summary>The values, by field key.</summary>
    public JsonObject Values { get; }

    /// <summary>
    /// Sets the answer of a field and returns the answers. Null removes it. It takes a string, a
    /// bool, a number, a <see cref="DateOnly"/>, a <see cref="TimeOnly"/>, a list of strings, a list
    /// of <see cref="StilFormFile"/>, a <see cref="StilSignature"/> or a <see cref="JsonNode"/>.
    /// </summary>
    public StilFormAnswers Set(string key, object? value)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (value is null)
        {
            Values.Remove(key);
            return this;
        }

        Values[key] = value switch
        {
            JsonNode node => node,
            string text => JsonValue.Create(text),
            bool flag => JsonValue.Create(flag),
            int number => JsonValue.Create(number),
            long number => JsonValue.Create(number),
            double number => JsonValue.Create(number),
            decimal number => JsonValue.Create(number),
            DateOnly date => JsonValue.Create(date.ToString(DateFormat, CultureInfo.InvariantCulture)),
            TimeOnly time => JsonValue.Create(TimeText(time)),
            StilSignature signature => SignatureNode(signature),
            IEnumerable<StilFormFile> files => new JsonArray([.. files.Select(FileNode)]),
            IEnumerable<string> list => new JsonArray([.. list.Select(item => (JsonNode?)JsonValue.Create(item))]),
            _ => throw new ArgumentException($"An answer cannot hold a {value.GetType().Name}.", nameof(value)),
        };
        return this;
    }

    /// <summary>A text, an e-mail address or the value of a chosen option; null when there is none.</summary>
    public string? GetText(string key) => TextOf(Values[key]);

    /// <summary>A number or a rating, or null.</summary>
    public decimal? GetNumber(string key) => NumberOf(Values[key]);

    /// <summary>A date, or null.</summary>
    public DateOnly? GetDate(string key) => TryParseDate(GetText(key), out var date) ? date : null;

    /// <summary>A time of day, or null.</summary>
    public TimeOnly? GetTime(string key) => TryParseTime(GetText(key), out var time) ? time : null;

    /// <summary>True when a checkbox is checked.</summary>
    public bool GetBool(string key) => KindOf(Values[key]) == JsonValueKind.True;

    /// <summary>The values of the chosen options; empty when there are none.</summary>
    public IReadOnlyList<string> GetList(string key) => TryReadList(Values[key], TextOf) ?? [];

    /// <summary>The files; empty when there are none.</summary>
    public IReadOnlyList<StilFormFile> GetFiles(string key) => TryReadList(Values[key], FileOf) ?? [];

    /// <summary>A signature, or null.</summary>
    public StilSignature? GetSignature(string key) => SignatureOf(Values[key]);

    internal static JsonValueKind KindOf(JsonNode? node) => node?.GetValueKind() ?? JsonValueKind.Null;

    internal static string? TextOf(JsonNode? node) =>
        KindOf(node) == JsonValueKind.String ? node!.GetValue<string>() : null;

    // Read from its JSON, since a value set in code may hold an int or a double.
    internal static decimal? NumberOf(JsonNode? node) =>
        KindOf(node) == JsonValueKind.Number && TryParseNumber(node!.ToJsonString(), out var number) ? number : null;

    // Every item of a list, or null when the node is not a list or an item is not of the right kind.
    internal static IReadOnlyList<T>? TryReadList<T>(JsonNode? node, Func<JsonNode?, T?> read) where T : class
    {
        if (node is not JsonArray array)
        {
            return null;
        }

        var items = new List<T>(array.Count);
        foreach (var item in array)
        {
            if (read(item) is not { } value)
            {
                return null;
            }

            items.Add(value);
        }

        return items;
    }

    internal static StilFormFile? FileOf(JsonNode? node) =>
        node is JsonObject file && TextOf(file["name"]) is { } name && !string.IsNullOrWhiteSpace(name)
        && NumberOf(file["size"]) is { } size && size >= 0 && size <= long.MaxValue && size == decimal.Truncate(size)
            ? new StilFormFile(name, (long)size, TextOf(file["contentType"]), TextOf(file["id"]))
            : null;

    internal static JsonNode FileNode(StilFormFile file)
    {
        var node = new JsonObject { ["name"] = file.Name, ["size"] = file.Size };
        if (file.ContentType is not null)
        {
            node["contentType"] = file.ContentType;
        }

        if (file.Id is not null)
        {
            node["id"] = file.Id;
        }

        return node;
    }

    // { "typedName": "…" }, or { "width": 600, "height": 150, "strokes": [[x, y, pressure, x, …], …] }.
    internal static JsonNode SignatureNode(StilSignature signature)
    {
        var node = new JsonObject { ["width"] = Round(signature.Width), ["height"] = Round(signature.Height) };
        if (!string.IsNullOrWhiteSpace(signature.TypedName))
        {
            node["typedName"] = signature.TypedName;
        }

        if (signature.Strokes.Count > 0)
        {
            node["strokes"] = new JsonArray([.. signature.Strokes.Select(stroke => (JsonNode?)new JsonArray(
                [.. stroke.SelectMany(point => new[] { point.X, point.Y, point.Pressure }).Select(value => (JsonNode?)Round(value))]))]);
        }

        return node;

        static double Round(double value) => Math.Round(value, 2);
    }

    internal static StilSignature? SignatureOf(JsonNode? node)
    {
        if (node is not JsonObject signature)
        {
            return null;
        }

        var typedName = TextOf(signature["typedName"]);
        var strokes = new List<IReadOnlyList<StilSignaturePoint>>();
        if (signature["strokes"] is { } strokesNode)
        {
            if (strokesNode is not JsonArray lines)
            {
                return null;
            }

            foreach (var line in lines)
            {
                if (line is not JsonArray { Count: > 0 } numbers || numbers.Count % 3 != 0)
                {
                    return null;
                }

                var values = new double[numbers.Count];
                for (var i = 0; i < values.Length; i++)
                {
                    if (NumberOf(numbers[i]) is not { } value)
                    {
                        return null;
                    }

                    values[i] = (double)value;
                }

                strokes.Add([.. Enumerable.Range(0, values.Length / 3)
                    .Select(i => new StilSignaturePoint(values[3 * i], values[3 * i + 1], values[3 * i + 2]))]);
            }
        }

        // A typed name has the size of StilSignature.Typed when the answer has none.
        var width = signature["width"] is null ? 600 : NumberOf(signature["width"]);
        var height = signature["height"] is null ? 150 : NumberOf(signature["height"]);
        if (width is not > 0 || height is not > 0)
        {
            return null;
        }

        var result = new StilSignature(strokes, typedName, (double)width, (double)height);
        return result.HasContent ? result : null;
    }

    internal static bool TryParseNumber(string? text, out decimal number) =>
        decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    internal static bool TryParseDate(string? text, out DateOnly date) =>
        DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    internal static bool TryParseTime(string? text, out TimeOnly time) =>
        TimeOnly.TryParseExact(text, ["HH:mm", "HH:mm:ss"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);

    internal static string TimeText(TimeOnly time) =>
        time.ToString(time.Second == 0 ? "HH:mm" : "HH:mm:ss", CultureInfo.InvariantCulture);
}
