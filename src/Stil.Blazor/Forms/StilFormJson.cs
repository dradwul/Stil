using System.Collections;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Text.Unicode;

namespace Stil.Blazor.Components;

/// <summary>
/// Reads and writes forms (<see cref="StilFormData"/>) and answers (<see cref="StilFormAnswers"/>)
/// as JSON: camelCase names and values, no empty values, and a version, so a newer format is
/// refused instead of read wrongly. A name that is not part of the format is refused too, so a
/// misspelled rule is not skipped in silence. It uses source-generated serialization, so it also
/// works in a trimmed WebAssembly app.
/// </summary>
public static class StilFormJson
{
    /// <summary>The version of the format that this version of Stil writes and reads.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = CreateOptions(writeIndented: true);
    private static readonly JsonSerializerOptions CompactOptions = CreateOptions(writeIndented: false);

    /// <summary>The form as JSON; indented by default, for files and diffs.</summary>
    public static string Serialize(StilFormData form, bool indented = true)
    {
        ArgumentNullException.ThrowIfNull(form);
        return JsonSerializer.Serialize(form, TypeInfo(indented ? Options : CompactOptions));
    }

    /// <summary>
    /// Reads a form. Throws a <see cref="JsonException"/> when the JSON is not a form, has a name that
    /// is not part of the format, or is of a newer version. Check what the form says with
    /// <see cref="StilFormValidator.ValidateForm"/>.
    /// </summary>
    public static StilFormData Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        StilFormData form;
        try
        {
            form = JsonSerializer.Deserialize(json, TypeInfo(Options)) ?? throw new JsonException("The JSON is not a form.");
        }
        catch (JsonException error) when (VersionOf(json) > CurrentVersion)
        {
            // A name this version does not know is then no mistake; say what is wrong.
            throw NewerVersion(VersionOf(json), error);
        }

        if (form.Version > CurrentVersion)
        {
            throw NewerVersion(form.Version, null);
        }

        Normalize(form);
        return form;
    }

    /// <summary>The answers as JSON; compact by default, to store and send.</summary>
    public static string SerializeAnswers(StilFormAnswers answers, bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(answers);
        return JsonSerializer.Serialize(answers.Values, (JsonTypeInfo<JsonObject>)(indented ? Options : CompactOptions).GetTypeInfo(typeof(JsonObject)));
    }

    /// <summary>
    /// Reads answers. Throws a <see cref="JsonException"/> when the JSON is not an object, or has the
    /// same name twice. The values are not checked: <see cref="StilFormValidator.Validate"/> does that.
    /// </summary>
    public static StilFormAnswers DeserializeAnswers(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        return JsonNode.Parse(json, documentOptions: new JsonDocumentOptions { AllowDuplicateProperties = false }) is JsonObject values
            ? new StilFormAnswers(values)
            : throw new JsonException("The JSON is not the answers to a form.");
    }

    private static JsonTypeInfo<StilFormData> TypeInfo(JsonSerializerOptions options) =>
        (JsonTypeInfo<StilFormData>)options.GetTypeInfo(typeof(StilFormData));

    private static JsonException NewerVersion(int version, Exception? inner) =>
        new($"The form is in version {version} of the format; this version of Stil reads up to version {CurrentVersion}.", inner);

    private static int VersionOf(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("version", out var version)
                && version.ValueKind == JsonValueKind.Number && version.TryGetInt32(out var number)
                    ? number
                    : 0;
        }
        catch (JsonException)
        {
            return 0;
        }
    }

    // "fields": null and the like become empty lists, so the form can be used without null checks.
    private static void Normalize(StilFormData form)
    {
        form.Sections = [.. (form.Sections ?? []).OfType<StilFormSection>()];
        foreach (var section in form.Sections)
        {
            section.Fields = [.. (section.Fields ?? []).OfType<StilFormField>()];
            Normalize(section.ShowWhen);
            foreach (var field in section.Fields)
            {
                field.Key ??= "";
                field.Label ??= "";
                field.Options = [.. (field.Options ?? []).OfType<StilFormOption>()];
                Normalize(field.ShowWhen);
            }
        }
    }

    private static void Normalize(StilFilter? filter)
    {
        if (filter is not null)
        {
            StilFilterJson.Normalize(filter);
        }
    }

    private static JsonSerializerOptions CreateOptions(bool writeIndented) => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = writeIndented,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        // The texts are for people, so å and é stay as they are; <, > and & are still escaped, since
        // answers come from anyone and the JSON may end up in a page.
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
        Converters =
        {
            new JsonStringEnumConverter<StilFormFieldType>(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
            new JsonStringEnumConverter<StilFilterOperator>(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
            new JsonStringEnumConverter<StilFilterLogic>(JsonNamingPolicy.CamelCase, allowIntegerValues: false),
            new OptionConverter(),
        },
        TypeInfoResolver = StilFormJsonContext.Default.WithAddedModifier(Shorten).WithAddedModifier(TakePlainValues),
    };

    // Leaves out empty lists and rules that are off.
    private static void Shorten(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Type == typeof(StilFormData))
        {
            return;
        }

        foreach (var property in typeInfo.Properties)
        {
            if (typeof(IList).IsAssignableFrom(property.PropertyType))
            {
                property.ShouldSerialize = (_, value) => value is IList { Count: > 0 };
            }
            else if (property.PropertyType == typeof(bool))
            {
                property.ShouldSerialize = (_, value) => value is true;
            }
        }
    }

    // Limits and the values of conditions are text, but are natural to write as 5 or true in JSON.
    private static void TakePlainValues(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Type != typeof(StilFormField) && typeInfo.Type != typeof(StilFilterRule))
        {
            return;
        }

        foreach (var property in typeInfo.Properties.Where(property => property.Name is "min" or "max" or "value" or "value2"))
        {
            property.CustomConverter = new PlainValueConverter();
        }
    }

    private sealed class PlainValueConverter : JsonConverter<string>
    {
        public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.True => "true",
            JsonTokenType.False => "false",
            JsonTokenType.Number when reader.TryGetDecimal(out var number) => number.ToString(CultureInfo.InvariantCulture),
            _ => throw new JsonException("The value must be a text, a number, true or false."),
        };

        public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options) => writer.WriteStringValue(value);
    }

    // An option is { "value": "s", "text": "Small" }, or just "Small" when the two are the same.
    private sealed class OptionConverter : JsonConverter<StilFormOption>
    {
        public override StilFormOption Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                return new StilFormOption(reader.GetString()!);
            }

            if (reader.TokenType != JsonTokenType.StartObject)
            {
                throw new JsonException("An option is a text, or an object with a value and a text.");
            }

            string? value = null, text = null;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                var name = reader.GetString();
                reader.Read();
                if (reader.TokenType is not (JsonTokenType.String or JsonTokenType.Null))
                {
                    throw new JsonException($"The {name} of an option must be a text.");
                }

                switch (name)
                {
                    case "value":
                        value = reader.GetString();
                        break;
                    case "text":
                        text = reader.GetString();
                        break;
                    default:
                        throw new JsonException($"An option has a value and a text, not '{name}'.");
                }
            }

            return new StilFormOption(value ?? "", text);
        }

        public override void Write(Utf8JsonWriter writer, StilFormOption value, JsonSerializerOptions options)
        {
            if (value.DisplayText == value.Value)
            {
                writer.WriteStringValue(value.Value);
                return;
            }

            writer.WriteStartObject();
            writer.WriteString("value", value.Value);
            writer.WriteString("text", value.Text);
            writer.WriteEndObject();
        }
    }
}

[JsonSerializable(typeof(StilFormData))]
[JsonSerializable(typeof(JsonObject))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
internal sealed partial class StilFormJsonContext : JsonSerializerContext;
