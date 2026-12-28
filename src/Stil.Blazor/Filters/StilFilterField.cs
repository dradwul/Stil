using System.Globalization;
using System.Linq.Expressions;

namespace Stil.Blazor.Components;

/// <summary>A value a choice field offers: the value a rule stores, and the text a user sees.</summary>
public sealed record StilFilterOption(string Value, string Text);

/// <summary>
/// A field that a <see cref="StilFilter"/> or a <see cref="StilSort"/> can name: its key, the label a
/// user sees, and how to read it from an item. Its <see cref="Type"/> follows from the property's
/// type, and decides its <see cref="Operators"/>. Create one with <see cref="For{TValue}"/>.
/// </summary>
public sealed class StilFilterField<TItem>
{
    private static readonly HashSet<Type> NumberTypes =
    [
        typeof(byte), typeof(sbyte), typeof(short), typeof(ushort), typeof(int), typeof(uint),
        typeof(long), typeof(ulong), typeof(float), typeof(double), typeof(decimal),
    ];

    private StilFilterField(string key, string label, LambdaExpression property, Type valueType, bool allowsEmpty,
        StilFilterType type, IReadOnlyList<StilFilterOption>? options)
    {
        Key = key;
        Label = label;
        Property = property;
        ValueType = valueType;
        AllowsEmpty = allowsEmpty;
        Type = type;
        Options = options;
        Operators = OperatorsFor(type, allowsEmpty);
    }

    /// <summary>
    /// A field read by <paramref name="property"/>, such as <c>order =&gt; order.Amount</c>. Keep the
    /// expression to properties and simple calls, so a database can translate it. A string with
    /// <paramref name="options"/> is a choice; an enum is a choice of its names unless options are
    /// given. Throws an <see cref="ArgumentException"/> for a type a filter cannot compare, such as
    /// a <see cref="Guid"/>.
    /// </summary>
    public static StilFilterField<TItem> For<TValue>(string key, string label, Expression<Func<TItem, TValue>> property,
        IReadOnlyList<StilFilterOption>? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(label);
        ArgumentNullException.ThrowIfNull(property);

        var underlying = Nullable.GetUnderlyingType(typeof(TValue));
        var valueType = underlying ?? typeof(TValue);
        var allowsEmpty = underlying is not null || !typeof(TValue).IsValueType;

        StilFilterType type;
        if (valueType == typeof(string))
        {
            type = options is null ? StilFilterType.Text : StilFilterType.Choice;
        }
        else if (valueType.IsEnum)
        {
            type = StilFilterType.Choice;
            options ??= [.. Enum.GetNames(valueType).Select(name => new StilFilterOption(name, name))];
        }
        else if (options is not null)
        {
            throw new ArgumentException($"Options are for a string or an enum field; the field '{key}' is a {valueType.Name}.", nameof(options));
        }
        else if (valueType == typeof(bool))
        {
            type = StilFilterType.Boolean;
        }
        else if (NumberTypes.Contains(valueType))
        {
            type = StilFilterType.Number;
        }
        else if (valueType == typeof(DateOnly) || valueType == typeof(DateTime) || valueType == typeof(DateTimeOffset))
        {
            type = StilFilterType.Date;
        }
        else
        {
            throw new ArgumentException(
                $"A filter cannot compare the field '{key}', a {valueType.Name}: use text, a number, a date, a bool or an enum.", nameof(property));
        }

        return new StilFilterField<TItem>(key, label, property, valueType, allowsEmpty, type, options);
    }

    /// <summary>A field for StilFilterBuilder alone, where what it offers does not follow from a property. It cannot be read from an item.</summary>
    internal static StilFilterField<TItem> Create(string key, string label, StilFilterType type,
        IReadOnlyList<StilFilterOperator> operators, IReadOnlyList<StilFilterOption>? options, bool isTime)
    {
        var valueType = type switch
        {
            StilFilterType.Number => typeof(decimal),
            StilFilterType.Date => typeof(DateOnly),
            StilFilterType.Boolean => typeof(bool),
            _ => typeof(string),
        };
        Expression<Func<TItem, object?>> nothing = _ => null;
        return new StilFilterField<TItem>(key, label, nothing, valueType, true, type, options) { Operators = operators, IsTime = isTime };
    }

    /// <summary>A text that is a time of day, <c>14:30</c>.</summary>
    internal bool IsTime { get; private init; }

    // True for the types For accepts without options: text, a number, a date, a bool or an enum.
    internal static bool CanCompare(Type type)
    {
        var valueType = Nullable.GetUnderlyingType(type) ?? type;
        return valueType == typeof(string) || valueType.IsEnum || valueType == typeof(bool) || NumberTypes.Contains(valueType)
            || valueType == typeof(DateOnly) || valueType == typeof(DateTime) || valueType == typeof(DateTimeOffset);
    }

    /// <summary>The name that rules and sorts use for the field, such as <c>amount</c>.</summary>
    public string Key { get; }

    /// <summary>The name a user sees, such as "Amount".</summary>
    public string Label { get; }

    /// <summary>How to read the field from an item.</summary>
    public LambdaExpression Property { get; }

    /// <summary>The property's type, without <see cref="Nullable{T}"/>.</summary>
    public Type ValueType { get; }

    /// <summary>True when the field can have no value (a nullable value or a string), so it offers IsEmpty and IsNotEmpty.</summary>
    public bool AllowsEmpty { get; }

    public StilFilterType Type { get; }

    /// <summary>The values of a choice field, in the order to show them; null for other fields.</summary>
    public IReadOnlyList<StilFilterOption>? Options { get; }

    /// <summary>The operators the field offers, in the order to show them.</summary>
    public IReadOnlyList<StilFilterOperator> Operators { get; private init; }

    private static IReadOnlyList<StilFilterOperator> OperatorsFor(StilFilterType type, bool allowsEmpty)
    {
        List<StilFilterOperator> operators = type switch
        {
            StilFilterType.Text =>
            [
                StilFilterOperator.Contains, StilFilterOperator.DoesNotContain, StilFilterOperator.Is, StilFilterOperator.IsNot,
                StilFilterOperator.StartsWith, StilFilterOperator.EndsWith,
            ],
            StilFilterType.Number or StilFilterType.Date =>
            [
                StilFilterOperator.Is, StilFilterOperator.IsNot, StilFilterOperator.GreaterThan, StilFilterOperator.AtLeast,
                StilFilterOperator.LessThan, StilFilterOperator.AtMost, StilFilterOperator.Between,
            ],
            StilFilterType.Boolean => [StilFilterOperator.Is],
            _ => [StilFilterOperator.Is, StilFilterOperator.IsNot, StilFilterOperator.IsOneOf, StilFilterOperator.IsNotOneOf],
        };

        if (allowsEmpty)
        {
            operators.Add(StilFilterOperator.IsEmpty);
            operators.Add(StilFilterOperator.IsNotEmpty);
        }

        return operators;
    }

    /// <summary>
    /// Reads a rule's value as the field's type: the text for text, the option for a choice, and a
    /// number, a date (<c>yyyy-MM-dd</c>) or a bool in invariant form. False when it is not one.
    /// </summary>
    internal bool TryParse(string? text, out object? value)
    {
        value = null;
        if (text is null)
        {
            return false;
        }

        switch (Type)
        {
            case StilFilterType.Text:
                value = text;
                return true;
            case StilFilterType.Choice:
                var option = Options!.FirstOrDefault(option => string.Equals(option.Value, text,
                    ValueType.IsEnum ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
                if (option is null)
                {
                    return false;
                }

                value = ValueType.IsEnum ? Enum.Parse(ValueType, option.Value, ignoreCase: true) : option.Value;
                return true;
            case StilFilterType.Boolean:
                if (!bool.TryParse(text, out var flag))
                {
                    return false;
                }

                value = flag;
                return true;
            case StilFilterType.Date:
                if (!DateOnly.TryParseExact(text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                {
                    return false;
                }

                value = date;
                return true;
            default:
                return TryParseNumber(text.Trim(), out value);
        }
    }

    private bool TryParseNumber(string text, out object? value)
    {
        value = null;
        if (ValueType == typeof(double) || ValueType == typeof(float))
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var floating)
                || double.IsNaN(floating) || double.IsInfinity(floating)
                || (ValueType == typeof(float) && Math.Abs(floating) > float.MaxValue))
            {
                return false;
            }

            value = ValueType == typeof(float) ? (float)floating : floating;
            return true;
        }

        if (!decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            || (ValueType != typeof(decimal) && decimal.Truncate(number) != number))
        {
            return false;
        }

        try
        {
            value = Convert.ChangeType(number, ValueType, CultureInfo.InvariantCulture);
            return true;
        }
        catch (OverflowException)
        {
            return false;
        }
    }
}
