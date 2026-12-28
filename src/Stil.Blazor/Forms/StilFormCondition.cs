using System.Text.Json;
using System.Text.Json.Nodes;

namespace Stil.Blazor.Components;

/// <summary>
/// The conditions of a form ("show when"): a <see cref="StilFilter"/> on the answers instead of on
/// the rows of a table. The operators mean the same as in a filter: text ignores case, and a
/// negation also matches a field with no answer.
/// </summary>
internal static class StilFormCondition
{
    /// <summary>The operators a condition can use on a type of field.</summary>
    public static IReadOnlyList<StilFilterOperator> OperatorsFor(StilFormFieldType type) => type switch
    {
        StilFormFieldType.Text or StilFormFieldType.LongText or StilFormFieldType.Email =>
        [
            StilFilterOperator.Contains, StilFilterOperator.DoesNotContain, StilFilterOperator.Is, StilFilterOperator.IsNot,
            StilFilterOperator.StartsWith, StilFilterOperator.EndsWith, StilFilterOperator.IsEmpty, StilFilterOperator.IsNotEmpty,
        ],
        StilFormFieldType.Number or StilFormFieldType.Rating or StilFormFieldType.Date or StilFormFieldType.Time =>
        [
            StilFilterOperator.Is, StilFilterOperator.IsNot, StilFilterOperator.GreaterThan, StilFilterOperator.AtLeast,
            StilFilterOperator.LessThan, StilFilterOperator.AtMost, StilFilterOperator.Between,
            StilFilterOperator.IsEmpty, StilFilterOperator.IsNotEmpty,
        ],
        StilFormFieldType.Choice =>
        [
            StilFilterOperator.Is, StilFilterOperator.IsNot, StilFilterOperator.IsOneOf, StilFilterOperator.IsNotOneOf,
            StilFilterOperator.IsEmpty, StilFilterOperator.IsNotEmpty,
        ],
        // Contains is one option among the chosen; IsOneOf is any of several.
        StilFormFieldType.Choices =>
        [
            StilFilterOperator.Contains, StilFilterOperator.DoesNotContain, StilFilterOperator.IsOneOf, StilFilterOperator.IsNotOneOf,
            StilFilterOperator.IsEmpty, StilFilterOperator.IsNotEmpty,
        ],
        StilFormFieldType.Checkbox => [StilFilterOperator.Is],
        _ => [StilFilterOperator.IsEmpty, StilFilterOperator.IsNotEmpty],
    };

    /// <summary>What is wrong with a condition: a message for each rule that cannot be used.</summary>
    public static IEnumerable<string> Validate(StilFilter filter, IReadOnlyDictionary<string, StilFormField> earlier, Func<string, bool> exists)
    {
        foreach (var rule in filter.Rules ?? [])
        {
            if (Validate(rule, earlier, exists) is { } message)
            {
                yield return message;
            }
        }

        foreach (var message in (filter.Groups ?? []).SelectMany(group => Validate(group, earlier, exists)))
        {
            yield return message;
        }
    }

    private static string? Validate(StilFilterRule rule, IReadOnlyDictionary<string, StilFormField> earlier, Func<string, bool> exists)
    {
        if (string.IsNullOrWhiteSpace(rule.Field))
        {
            return "A condition names no field.";
        }

        if (!earlier.TryGetValue(rule.Field, out var field))
        {
            return exists(rule.Field)
                ? $"A condition can only look at a field that comes before; '{rule.Field}' does not."
                : $"A condition looks at the field '{rule.Field}', which is not in the form.";
        }

        if (!OperatorsFor(field.Type).Contains(rule.Operator))
        {
            return $"A condition on the field '{rule.Field}' ({field.Type}) cannot use the operator {rule.Operator}.";
        }

        if (!rule.IsComplete)
        {
            return $"A condition on the field '{rule.Field}' has no value to compare with.";
        }

        return ValuesOf(rule).FirstOrDefault(value => Parse(field, value) is null) is { } bad
            ? $"A condition compares the field '{rule.Field}' ({field.Type}) with '{bad}', which is not a value of it."
            : null;
    }

    /// <summary>True when the condition holds for the answers of the fields that show. Null and an empty condition always hold.</summary>
    public static bool Holds(StilFilter? filter, IReadOnlyDictionary<string, StilFormField> fields, IReadOnlyDictionary<string, object> answers)
    {
        if (filter is null)
        {
            return true;
        }

        var parts = (filter.Rules ?? []).Where(rule => rule.IsComplete && fields.ContainsKey(rule.Field))
            .Select(rule => Holds(rule, fields[rule.Field], answers.GetValueOrDefault(rule.Field)))
            .Concat((filter.Groups ?? []).Where(group => !group.IsEmpty).Select(group => Holds(group, fields, answers)))
            .ToList();

        return parts.Count == 0 || (filter.Logic == StilFilterLogic.Or ? parts.Contains(true) : !parts.Contains(false));
    }

    private static bool Holds(StilFilterRule rule, StilFormField field, object? answer)
    {
        // A box that is not checked has the answer false, whether it is stored or not.
        if (field.Type == StilFormFieldType.Checkbox)
        {
            return (answer is true) == (Parse(field, rule.Value) is true);
        }

        switch (rule.Operator)
        {
            case StilFilterOperator.IsEmpty:
                return answer is null;
            case StilFilterOperator.IsNotEmpty:
                return answer is not null;
        }

        var values = ValuesOf(rule).Select(value => Parse(field, value)).OfType<object>().ToList();
        if (values.Count == 0)
        {
            return false;
        }

        if (rule.Operator is StilFilterOperator.IsNot or StilFilterOperator.DoesNotContain or StilFilterOperator.IsNotOneOf)
        {
            return answer is null || !Matches(field.Type, rule.Operator, answer, values);
        }

        return answer is not null && Matches(field.Type, rule.Operator, answer, values);
    }

    // For a negation, whether the thing it denies is true.
    private static bool Matches(StilFormFieldType type, StilFilterOperator op, object answer, List<object> values)
    {
        if (answer is IReadOnlyList<string> chosen)
        {
            return values.OfType<string>().Any(value => chosen.Contains(value));
        }

        // One of the options: exactly that one, or one of several.
        if (type == StilFormFieldType.Choice)
        {
            return values.Contains(answer);
        }

        if (answer is string text)
        {
            var value = (string)values[0];
            return op switch
            {
                StilFilterOperator.Contains or StilFilterOperator.DoesNotContain => text.Contains(value, StringComparison.OrdinalIgnoreCase),
                StilFilterOperator.StartsWith => text.StartsWith(value, StringComparison.OrdinalIgnoreCase),
                StilFilterOperator.EndsWith => text.EndsWith(value, StringComparison.OrdinalIgnoreCase),
                _ => text.Equals(value, StringComparison.OrdinalIgnoreCase),
            };
        }

        int Compare(int index) => ((IComparable)answer).CompareTo(values[index]);
        return op switch
        {
            StilFilterOperator.GreaterThan => Compare(0) > 0,
            StilFilterOperator.AtLeast => Compare(0) >= 0,
            StilFilterOperator.LessThan => Compare(0) < 0,
            StilFilterOperator.AtMost => Compare(0) <= 0,
            StilFilterOperator.Between => values.Count > 1 && Compare(0) >= 0 && Compare(1) <= 0,
            _ => Compare(0) == 0,
        };
    }

    private static IEnumerable<string> ValuesOf(StilFilterRule rule) => rule.Operator switch
    {
        StilFilterOperator.IsEmpty or StilFilterOperator.IsNotEmpty => [],
        StilFilterOperator.Between => [rule.Value!, rule.Value2!],
        StilFilterOperator.IsOneOf or StilFilterOperator.IsNotOneOf => rule.Values.Where(value => !string.IsNullOrWhiteSpace(value)),
        _ => [rule.Value!],
    };

    // A rule's text as the kind of value the field's answers have, or null when it is not one.
    private static object? Parse(StilFormField field, string? text) => field.Type switch
    {
        StilFormFieldType.Number or StilFormFieldType.Rating => StilFormAnswers.TryParseNumber(text, out var number) ? number : null,
        StilFormFieldType.Date => StilFormAnswers.TryParseDate(text, out var date) ? date : null,
        StilFormFieldType.Time => StilFormAnswers.TryParseTime(text, out var time) ? time : null,
        StilFormFieldType.Checkbox => bool.TryParse(text, out var flag) ? flag : null,
        StilFormFieldType.Choice or StilFormFieldType.Choices => field.Options.Any(option => option.Value == text) ? text : null,
        _ => text,
    };
}
