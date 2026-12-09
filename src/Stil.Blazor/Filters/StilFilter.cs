using System.Linq.Expressions;
using System.Text.Json.Serialization;

namespace Stil.Blazor.Components;

/// <summary>How the rules and groups of a <see cref="StilFilter"/> are combined.</summary>
public enum StilFilterLogic
{
    /// <summary>Every rule and group must match.</summary>
    And,

    /// <summary>At least one rule or group must match.</summary>
    Or,
}

/// <summary>
/// What a <see cref="StilFilterRule"/> checks. Which operators a field offers depends on its
/// <see cref="StilFilterType"/>: see <see cref="StilFilterField{TItem}.Operators"/>.
/// </summary>
public enum StilFilterOperator
{
    /// <summary>Equal to the value. Text ignores case; a date matches the whole day.</summary>
    Is,

    /// <summary>Not equal to the value. A row with no value matches.</summary>
    IsNot,

    /// <summary>Text that contains the value, ignoring case.</summary>
    Contains,

    /// <summary>Text that does not contain the value, ignoring case. A row with no text matches.</summary>
    DoesNotContain,

    /// <summary>Text that starts with the value, ignoring case.</summary>
    StartsWith,

    /// <summary>Text that ends with the value, ignoring case.</summary>
    EndsWith,

    /// <summary>A number or date after the value.</summary>
    GreaterThan,

    /// <summary>A number or date that is the value or after it.</summary>
    AtLeast,

    /// <summary>A number or date before the value.</summary>
    LessThan,

    /// <summary>A number or date that is the value or before it.</summary>
    AtMost,

    /// <summary>A number or date from <see cref="StilFilterRule.Value"/> to <see cref="StilFilterRule.Value2"/>, both included.</summary>
    Between,

    /// <summary>No value (null, or empty text).</summary>
    IsEmpty,

    /// <summary>Any value (not null, and not empty text).</summary>
    IsNotEmpty,

    /// <summary>One of <see cref="StilFilterRule.Values"/>.</summary>
    IsOneOf,

    /// <summary>None of <see cref="StilFilterRule.Values"/>. A row with no value matches.</summary>
    IsNotOneOf,
}

/// <summary>The kind of value a <see cref="StilFilterField{TItem}"/> holds, which decides its operators and its input.</summary>
public enum StilFilterType
{
    /// <summary>A string.</summary>
    Text,

    /// <summary>Any .NET number type.</summary>
    Number,

    /// <summary>A <see cref="DateOnly"/>, <see cref="DateTime"/> or <see cref="DateTimeOffset"/>, filtered by whole days.</summary>
    Date,

    /// <summary>A bool.</summary>
    Boolean,

    /// <summary>An enum, or a string with a fixed list of options.</summary>
    Choice,
}

/// <summary>
/// One condition: a field, an operator and the value or values it compares with. Values are text in
/// an invariant form, so a rule can be saved as JSON or put in a link: numbers as <c>1200.5</c>,
/// dates as <c>2026-12-10</c>, yes and no as <c>true</c> and <c>false</c>, and an enum by its name.
/// </summary>
public sealed class StilFilterRule
{
    /// <summary>The <see cref="StilFilterField{TItem}.Key"/> of the field it checks.</summary>
    public string Field { get; set; } = "";

    public StilFilterOperator Operator { get; set; }

    /// <summary>The value, or the start of the range for <see cref="StilFilterOperator.Between"/>.</summary>
    public string? Value { get; set; }

    /// <summary>The end of the range for <see cref="StilFilterOperator.Between"/>.</summary>
    public string? Value2 { get; set; }

    /// <summary>The values for <see cref="StilFilterOperator.IsOneOf"/> and <see cref="StilFilterOperator.IsNotOneOf"/>.</summary>
    public List<string> Values { get; set; } = [];

    /// <summary>
    /// True when the rule names a field and has the values its operator needs. A rule that is not
    /// complete yet, such as one the user is still filling in, is left out of the filter.
    /// </summary>
    [JsonIgnore]
    public bool IsComplete => !string.IsNullOrWhiteSpace(Field) && Operator switch
    {
        StilFilterOperator.IsEmpty or StilFilterOperator.IsNotEmpty => true,
        StilFilterOperator.Between => !string.IsNullOrWhiteSpace(Value) && !string.IsNullOrWhiteSpace(Value2),
        StilFilterOperator.IsOneOf or StilFilterOperator.IsNotOneOf => Values is { Count: > 0 } && Values.Any(value => !string.IsNullOrWhiteSpace(value)),
        _ => !string.IsNullOrEmpty(Value),
    };

    /// <summary>A copy that shares nothing with this rule.</summary>
    public StilFilterRule Clone() => new()
    {
        Field = Field,
        Operator = Operator,
        Value = Value,
        Value2 = Value2,
        Values = [.. Values ?? []],
    };
}

/// <summary>
/// A filter: a group of rules and groups, combined with AND or OR, such as "status is Open and
/// (the amount is over 1000 or the customer starts with A)". It is data, so it can be saved as
/// JSON (<see cref="StilFilterJson"/>) and shared in a link; the fields it names
/// (<see cref="StilFilterField{TItem}"/>) say how to read each one from an item. It becomes an
/// expression tree on <see cref="IQueryable{T}"/>, so a database such as EF Core does the work.
/// </summary>
public sealed class StilFilter
{
    public StilFilterLogic Logic { get; set; } = StilFilterLogic.And;

    public List<StilFilterRule> Rules { get; set; } = [];

    /// <summary>Groups inside this one, after its rules.</summary>
    public List<StilFilter> Groups { get; set; } = [];

    /// <summary>True when the filter has no complete rule anywhere, so it lets every item through.</summary>
    [JsonIgnore]
    public bool IsEmpty => !(Rules ?? []).Any(rule => rule.IsComplete) && (Groups ?? []).All(group => group.IsEmpty);

    /// <summary>A copy that shares nothing with this filter.</summary>
    public StilFilter Clone() => new()
    {
        Logic = Logic,
        Rules = [.. (Rules ?? []).Select(rule => rule.Clone())],
        Groups = [.. (Groups ?? []).Select(group => group.Clone())],
    };

    /// <summary>
    /// What is wrong with the filter for these fields: a field that is not among them, an operator
    /// the field does not offer, or a value that is not of the field's type. Rules that are not
    /// complete are not wrong; they are left out.
    /// </summary>
    public IReadOnlyList<StilFilterIssue> Validate<TItem>(IEnumerable<StilFilterField<TItem>> fields) =>
        StilFilterQuery.Validate(this, StilFilterQuery.ByKey(fields));

    /// <summary>
    /// The filter as an expression to pass to <c>Where</c>, or null when it has no complete rule. The
    /// whole filter is checked first: a <see cref="StilFilterException"/> lists what is wrong, and
    /// no expression is built.
    /// </summary>
    public Expression<Func<TItem, bool>>? ToExpression<TItem>(IEnumerable<StilFilterField<TItem>> fields) =>
        StilFilterQuery.ToExpression(this, StilFilterQuery.ByKey(fields));

    /// <summary>
    /// The query with the filter applied, or the query as it is when the filter has no complete
    /// rule. For items in memory, use <c>items.AsQueryable()</c>. Throws a
    /// <see cref="StilFilterException"/>, before the query is changed, when the filter is wrong.
    /// </summary>
    public IQueryable<TItem> ApplyTo<TItem>(IQueryable<TItem> query, IEnumerable<StilFilterField<TItem>> fields)
    {
        ArgumentNullException.ThrowIfNull(query);
        return ToExpression(fields) is { } predicate ? query.Where(predicate) : query;
    }
}

/// <summary>One step of a sort: a field's <see cref="StilFilterField{TItem}.Key"/> and its direction.</summary>
public sealed record StilSort(string Field, StilSortDirection Direction = StilSortDirection.Ascending)
{
    /// <summary>
    /// The query sorted by each sort in turn (the first, then the next for equal items). A sort
    /// with <see cref="StilSortDirection.None"/> is left out. Throws a
    /// <see cref="StilFilterException"/>, before the query is changed, when a sort names a field
    /// that is not among the fields.
    /// </summary>
    public static IQueryable<TItem> ApplyTo<TItem>(IQueryable<TItem> query, IEnumerable<StilSort> sorts, IEnumerable<StilFilterField<TItem>> fields)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(sorts);
        return StilFilterQuery.Sort(query, [.. sorts], StilFilterQuery.ByKey(fields));
    }

    /// <summary>The sorts that name a field that is not among the fields.</summary>
    public static IReadOnlyList<StilFilterIssue> Validate<TItem>(IEnumerable<StilSort> sorts, IEnumerable<StilFilterField<TItem>> fields)
    {
        ArgumentNullException.ThrowIfNull(sorts);
        return StilFilterQuery.ValidateSorts([.. sorts], StilFilterQuery.ByKey(fields));
    }
}

/// <summary>Why a filter or a sort cannot be applied.</summary>
public enum StilFilterIssueKind
{
    /// <summary>The field is not among the fields given.</summary>
    UnknownField,

    /// <summary>The field does not offer the operator, such as Contains on a number.</summary>
    OperatorNotAllowed,

    /// <summary>A value is not of the field's type, such as <c>abc</c> for a number, or is not one of a choice's options.</summary>
    InvalidValue,
}

/// <summary>
/// Something wrong with a filter or a sort: what kind, the field it names, a message in English
/// for logs, and the rule, if it is about one.
/// </summary>
public sealed record StilFilterIssue(StilFilterIssueKind Kind, string Field, string Message, StilFilterRule? Rule = null);

/// <summary>A filter or sort that cannot be applied, with everything that is wrong with it.</summary>
public sealed class StilFilterException(IReadOnlyList<StilFilterIssue> issues)
    : Exception(issues.Count == 1 ? issues[0].Message : $"The filter has {issues.Count} problems. {issues[0].Message}")
{
    public IReadOnlyList<StilFilterIssue> Issues { get; } = issues;
}
