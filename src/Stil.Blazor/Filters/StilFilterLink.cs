using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace Stil.Blazor.Components;

/// <summary>
/// Puts a filter (<see cref="StilFilter"/>) and sorts (<see cref="StilSort"/>) in a link and reads
/// them back, so a view can be shared or bookmarked. A filter becomes short, URL-safe text (its
/// JSON in base64url, with unfinished rules and default values left out); sorts stay readable, such
/// as <c>-amount,customer</c> (a minus for descending). Put them in the query with
/// <c>NavigationManager.GetUriWithQueryParameters</c> and read them with
/// <c>[SupplyParameterFromQuery]</c>. A link can come from anyone: check the filter with
/// <see cref="StilFilter.Validate{TItem}"/> before you apply it.
/// </summary>
public static class StilFilterLink
{
    /// <summary>The longest text <see cref="Decode"/> reads; a longer one is refused.</summary>
    public const int MaxLength = 8000;

    // A sort names a few columns at most.
    private const int MaxSorts = 20;

    /// <summary>
    /// The filter as URL-safe text, or <c>null</c> when it has no complete rule, so that
    /// <c>GetUriWithQueryParameters</c> leaves the parameter out. Unfinished rules, empty groups and
    /// values the operator does not use are left out.
    /// </summary>
    public static string? Encode(StilFilter? filter)
    {
        if (filter is null || Pruned(filter) is not { } pruned)
        {
            return null;
        }

        return Base64Url.EncodeToString(Encoding.UTF8.GetBytes(StilFilterJson.SerializeForLink(pruned)));
    }

    /// <summary>
    /// Reads a filter from <see cref="Encode"/>'s text. Throws a <see cref="FormatException"/> when the
    /// text is not base64url or is longer than <see cref="MaxLength"/>, and a <see cref="JsonException"/>
    /// when it is not a filter.
    /// </summary>
    public static StilFilter Decode(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        text = text.Trim();
        if (text.Length > MaxLength)
        {
            throw new FormatException($"The filter is longer than {MaxLength} characters.");
        }

        string json;
        try
        {
            json = Encoding.UTF8.GetString(Base64Url.DecodeFromChars(text));
        }
        catch (FormatException)
        {
            throw new FormatException("The filter is not in the form of a link.");
        }

        return StilFilterJson.Deserialize(json);
    }

    /// <summary>
    /// Reads a filter from <see cref="Encode"/>'s text, or gives false (and no filter) when there is no
    /// text or it is not a filter, such as a link that was cut short.
    /// </summary>
    public static bool TryDecode(string? text, [NotNullWhen(true)] out StilFilter? filter)
    {
        filter = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        try
        {
            filter = Decode(text);
            return true;
        }
        catch (Exception exception) when (exception is FormatException or JsonException or DecoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>
    /// The sorts as readable text, such as <c>-amount,customer</c>: the fields' keys in order, a minus
    /// before a descending one. <c>null</c> when there is no sort; a sort with
    /// <see cref="StilSortDirection.None"/> is left out.
    /// </summary>
    public static string? EncodeSorts(IEnumerable<StilSort>? sorts)
    {
        var parts = (sorts ?? [])
            .Where(sort => sort is not null && sort.Direction != StilSortDirection.None && !string.IsNullOrWhiteSpace(sort.Field))
            .Select(sort => (sort.Direction == StilSortDirection.Descending ? "-" : "") + Escape(sort.Field))
            .ToList();
        return parts.Count == 0 ? null : string.Join(',', parts);
    }

    /// <summary>
    /// Reads sorts from <see cref="EncodeSorts"/>'s text. It never throws: empty parts are skipped, and
    /// no text gives no sorts. Check the fields with <see cref="StilSort.Validate{TItem}"/>.
    /// </summary>
    public static IReadOnlyList<StilSort> DecodeSorts(string? text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxLength)
        {
            return [];
        }

        var sorts = new List<StilSort>();
        foreach (var part in text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var descending = part.StartsWith('-');
            var field = Uri.UnescapeDataString(descending ? part[1..] : part).Trim();
            if (field.Length > 0 && !sorts.Exists(sort => sort.Field == field))
            {
                sorts.Add(new StilSort(field, descending ? StilSortDirection.Descending : StilSortDirection.Ascending));
            }

            if (sorts.Count == MaxSorts)
            {
                break;
            }
        }

        return sorts;
    }

    // A key such as "amount" or "customer.name" stays as it is; a comma, a percent sign or a leading
    // minus is escaped, so the text splits and reads back the same.
    private static string Escape(string key)
    {
        var escaped = Uri.EscapeDataString(key);
        return escaped.StartsWith('-') ? "%2D" + escaped[1..] : escaped;
    }

    // Only what the filter does: complete rules with the values their operator uses, and groups
    // that have any.
    private static StilFilter? Pruned(StilFilter filter)
    {
        var rules = (filter.Rules ?? []).Where(rule => rule.IsComplete).Select(Pruned).ToList();
        var groups = (filter.Groups ?? []).Select(Pruned).OfType<StilFilter>().ToList();
        return rules.Count == 0 && groups.Count == 0 ? null : new StilFilter { Logic = filter.Logic, Rules = rules, Groups = groups };
    }

    private static StilFilterRule Pruned(StilFilterRule rule) => rule.Operator switch
    {
        StilFilterOperator.IsEmpty or StilFilterOperator.IsNotEmpty => new() { Field = rule.Field, Operator = rule.Operator },
        StilFilterOperator.Between => new() { Field = rule.Field, Operator = rule.Operator, Value = rule.Value, Value2 = rule.Value2 },
        StilFilterOperator.IsOneOf or StilFilterOperator.IsNotOneOf => new()
        {
            Field = rule.Field,
            Operator = rule.Operator,
            Values = [.. (rule.Values ?? []).Where(value => !string.IsNullOrWhiteSpace(value))],
        },
        _ => new() { Field = rule.Field, Operator = rule.Operator, Value = rule.Value },
    };
}
