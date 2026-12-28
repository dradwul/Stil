using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Stil.Blazor.Components;

/// <summary>
/// Reads and writes filters (<see cref="StilFilter"/>) and sorts (<see cref="StilSort"/>) as JSON:
/// camelCase names, operators and directions by name, and no empty values, so a saved filter is
/// short. It uses source-generated serialization, so it also works in a trimmed WebAssembly app.
/// Check a filter read from a user or a link with <see cref="StilFilter.Validate{TItem}"/> before
/// you apply it.
/// </summary>
public static class StilFilterJson
{
    // A filter nests a few groups at most; deeper JSON is refused rather than built.
    private const int MaxDepth = 32;

    private static readonly JsonSerializerOptions Options = CreateOptions(writeIndented: true);
    private static readonly JsonSerializerOptions CompactOptions = CreateOptions(writeIndented: false);

    // For links: also leaves out the defaults (AND, and the operator Is), which reading puts back.
    private static readonly JsonSerializerOptions LinkOptions = CreateOptions(writeIndented: false, omitDefaults: true);

    /// <summary>The filter as JSON; compact by default, for links and storage.</summary>
    public static string Serialize(StilFilter filter, bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return JsonSerializer.Serialize(filter, (JsonTypeInfo<StilFilter>)(indented ? Options : CompactOptions).GetTypeInfo(typeof(StilFilter)));
    }

    /// <summary>Reads a filter. Throws a <see cref="JsonException"/> when the JSON is not a filter.</summary>
    public static StilFilter Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var filter = JsonSerializer.Deserialize(json, (JsonTypeInfo<StilFilter>)Options.GetTypeInfo(typeof(StilFilter)))
            ?? throw new JsonException("The JSON is not a filter.");
        Normalize(filter);
        return filter;
    }

    /// <summary>The sorts as JSON; compact by default.</summary>
    public static string SerializeSorts(IEnumerable<StilSort> sorts, bool indented = false)
    {
        ArgumentNullException.ThrowIfNull(sorts);
        return JsonSerializer.Serialize([.. sorts], (JsonTypeInfo<List<StilSort>>)(indented ? Options : CompactOptions).GetTypeInfo(typeof(List<StilSort>)));
    }

    /// <summary>Reads sorts. Throws a <see cref="JsonException"/> when the JSON is not a list of sorts.</summary>
    public static IReadOnlyList<StilSort> DeserializeSorts(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        var sorts = JsonSerializer.Deserialize(json, (JsonTypeInfo<List<StilSort>>)Options.GetTypeInfo(typeof(List<StilSort>)))
            ?? throw new JsonException("The JSON is not a list of sorts.");
        if (sorts.Any(sort => sort is null || string.IsNullOrWhiteSpace(sort.Field)))
        {
            throw new JsonException("A sort has no field.");
        }

        return sorts;
    }

    // The shortest JSON for a filter, for StilFilterLink.
    internal static string SerializeForLink(StilFilter filter) =>
        JsonSerializer.Serialize(filter, (JsonTypeInfo<StilFilter>)LinkOptions.GetTypeInfo(typeof(StilFilter)));

    // "rules": null and the like become empty lists, so the filter can be used without null checks.
    internal static void Normalize(StilFilter filter)
    {
        filter.Rules = [.. (filter.Rules ?? []).OfType<StilFilterRule>()];
        filter.Groups = [.. (filter.Groups ?? []).OfType<StilFilter>()];
        foreach (var rule in filter.Rules)
        {
            rule.Field ??= "";
            rule.Values = [.. (rule.Values ?? []).OfType<string>()];
        }

        foreach (var group in filter.Groups)
        {
            Normalize(group);
        }
    }

    private static JsonSerializerOptions CreateOptions(bool writeIndented, bool omitDefaults = false) => new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = writeIndented,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        MaxDepth = MaxDepth,
        TypeInfoResolver = omitDefaults
            ? StilFilterJsonContext.Default.WithAddedModifier(OmitEmptyLists).WithAddedModifier(OmitDefaults)
            : StilFilterJsonContext.Default.WithAddedModifier(OmitEmptyLists),
    };

    private static void OmitDefaults(JsonTypeInfo typeInfo)
    {
        foreach (var property in typeInfo.Properties)
        {
            if (property.PropertyType == typeof(StilFilterLogic))
            {
                property.ShouldSerialize = (_, value) => value is not StilFilterLogic.And;
            }
            else if (property.PropertyType == typeof(StilFilterOperator))
            {
                property.ShouldSerialize = (_, value) => value is not StilFilterOperator.Is;
            }
        }
    }

    private static void OmitEmptyLists(JsonTypeInfo typeInfo)
    {
        if (typeInfo.Type != typeof(StilFilter) && typeInfo.Type != typeof(StilFilterRule))
        {
            return;
        }

        foreach (var property in typeInfo.Properties.Where(property => typeof(IList).IsAssignableFrom(property.PropertyType)))
        {
            property.ShouldSerialize = (_, value) => value is IList { Count: > 0 };
        }
    }
}

[JsonSerializable(typeof(StilFilter))]
[JsonSerializable(typeof(List<StilSort>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, UseStringEnumConverter = true)]
internal sealed partial class StilFilterJsonContext : JsonSerializerContext;
