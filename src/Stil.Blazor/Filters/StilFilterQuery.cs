using System.Linq.Expressions;
using System.Reflection;

namespace Stil.Blazor.Components;

/// <summary>
/// Turns filters and sorts into expression trees. It uses only what EF Core translates: comparisons,
/// null checks, <c>string.ToLower</c>, <c>Contains</c>, <c>StartsWith</c> and <c>EndsWith</c>, with
/// AND and OR, so the same filter runs in memory and in a database and gives the same rows.
/// </summary>
internal static class StilFilterQuery
{
    private static readonly MethodInfo ToLower = typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;
    private static readonly MethodInfo Contains = typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;
    private static readonly MethodInfo StartsWith = typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;
    private static readonly MethodInfo EndsWith = typeof(string).GetMethod(nameof(string.EndsWith), [typeof(string)])!;

    public static Dictionary<string, StilFilterField<TItem>> ByKey<TItem>(IEnumerable<StilFilterField<TItem>> fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        var byKey = new Dictionary<string, StilFilterField<TItem>>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            if (!byKey.TryAdd(field.Key, field))
            {
                throw new ArgumentException($"Two fields have the key '{field.Key}'.", nameof(fields));
            }
        }

        return byKey;
    }

    public static IReadOnlyList<StilFilterIssue> Validate<TItem>(StilFilter filter, Dictionary<string, StilFilterField<TItem>> fields)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var issues = new List<StilFilterIssue>();
        Visit(filter);
        return issues;

        void Visit(StilFilter group)
        {
            foreach (var rule in group.Rules ?? [])
            {
                if (Check(rule, fields) is { } issue)
                {
                    issues.Add(issue);
                }
            }

            foreach (var inner in group.Groups ?? [])
            {
                Visit(inner);
            }
        }
    }

    public static IReadOnlyList<StilFilterIssue> ValidateSorts<TItem>(IReadOnlyList<StilSort> sorts, Dictionary<string, StilFilterField<TItem>> fields) =>
        [.. sorts
            .Where(sort => sort.Direction != StilSortDirection.None && !fields.ContainsKey(sort.Field ?? ""))
            .Select(sort => new StilFilterIssue(StilFilterIssueKind.UnknownField, sort.Field ?? "",
                $"There is no field '{sort.Field}' to sort by."))];

    private static StilFilterIssue? Check<TItem>(StilFilterRule rule, Dictionary<string, StilFilterField<TItem>> fields)
    {
        if (string.IsNullOrWhiteSpace(rule.Field))
        {
            return null;
        }

        if (!fields.TryGetValue(rule.Field, out var field))
        {
            return new StilFilterIssue(StilFilterIssueKind.UnknownField, rule.Field, $"There is no field '{rule.Field}' to filter on.", rule);
        }

        if (!field.Operators.Contains(rule.Operator))
        {
            return new StilFilterIssue(StilFilterIssueKind.OperatorNotAllowed, rule.Field,
                $"The field '{rule.Field}' ({field.Type}) does not offer the operator {rule.Operator}.", rule);
        }

        if (!rule.IsComplete)
        {
            return null;
        }

        var bad = ValuesOf(rule).FirstOrDefault(value => !field.TryParse(value, out _));
        return bad is null
            ? null
            : new StilFilterIssue(StilFilterIssueKind.InvalidValue, rule.Field, $"'{bad}' is not a value of the field '{rule.Field}' ({field.Type}).", rule);
    }

    // The values a complete rule compares with; blank ones in Values are left out.
    private static IEnumerable<string> ValuesOf(StilFilterRule rule) => rule.Operator switch
    {
        StilFilterOperator.IsEmpty or StilFilterOperator.IsNotEmpty => [],
        StilFilterOperator.Between => [rule.Value!, rule.Value2!],
        StilFilterOperator.IsOneOf or StilFilterOperator.IsNotOneOf => rule.Values.Where(value => !string.IsNullOrWhiteSpace(value)),
        _ => [rule.Value!],
    };

    public static Expression<Func<TItem, bool>>? ToExpression<TItem>(StilFilter filter, Dictionary<string, StilFilterField<TItem>> fields)
    {
        var issues = Validate(filter, fields);
        if (issues.Count > 0)
        {
            throw new StilFilterException(issues);
        }

        var item = Expression.Parameter(typeof(TItem), "item");
        return Group(filter, fields, item) is { } body ? Expression.Lambda<Func<TItem, bool>>(body, item) : null;
    }

    private static Expression? Group<TItem>(StilFilter group, Dictionary<string, StilFilterField<TItem>> fields, ParameterExpression item)
    {
        var parts = (group.Rules ?? [])
            .Where(rule => rule.IsComplete)
            .Select(rule => Rule(rule, fields[rule.Field], item))
            .Concat((group.Groups ?? []).Select(inner => Group(inner, fields, item)).OfType<Expression>())
            .ToList();

        return parts.Count == 0
            ? null
            : parts.Aggregate((left, right) => group.Logic == StilFilterLogic.Or ? Expression.OrElse(left, right) : Expression.AndAlso(left, right));
    }

    private static Expression Rule<TItem>(StilFilterRule rule, StilFilterField<TItem> field, ParameterExpression item)
    {
        var value = new Rebinder(field.Property.Parameters[0], item).Visit(field.Property.Body);
        var values = ValuesOf(rule).Select(text => field.TryParse(text, out var parsed) ? parsed : null).ToList();
        Expression? isNull = field.AllowsEmpty ? Expression.Equal(value, Expression.Constant(null, value.Type)) : null;

        return field.Type switch
        {
            StilFilterType.Text => TextRule(rule.Operator, value, values, isNull!),
            StilFilterType.Date => DateRule(rule.Operator, value, field.ValueType, values, isNull),
            _ => ValueRule(rule.Operator, value, values, isNull),
        };
    }

    // Text ignores case, as the data grid's column filter does: x.Name.ToLower() compared with the
    // value in lower case, which EF Core translates to LOWER(...).
    private static Expression TextRule(StilFilterOperator op, Expression value, List<object?> values, Expression isNull)
    {
        var isEmpty = Expression.OrElse(isNull, Expression.Equal(value, Expression.Constant("")));
        if (op is StilFilterOperator.IsEmpty or StilFilterOperator.IsNotEmpty)
        {
            return op == StilFilterOperator.IsEmpty ? isEmpty : Expression.Not(isEmpty);
        }

        var lower = Expression.Call(value, ToLower);
        var text = Expression.Constant(((string)values[0]!).ToLowerInvariant());
        Expression match = op switch
        {
            StilFilterOperator.Is or StilFilterOperator.IsNot => Expression.Equal(lower, text),
            StilFilterOperator.StartsWith => Expression.Call(lower, StartsWith, text),
            StilFilterOperator.EndsWith => Expression.Call(lower, EndsWith, text),
            _ => Expression.Call(lower, Contains, text),
        };

        return op is StilFilterOperator.IsNot or StilFilterOperator.DoesNotContain
            ? Expression.OrElse(isNull, Expression.Not(match))
            : Expression.AndAlso(Expression.Not(isNull), match);
    }

    // Numbers, yes and no, and choices. A negation also lets items with no value through, the same
    // in memory as in SQL, where NULL <> 1 is not true.
    private static Expression ValueRule(StilFilterOperator op, Expression value, List<object?> values, Expression? isNull)
    {
        Expression Constant(int index) => Expression.Constant(values[index], value.Type);
        Expression OrNull(Expression match) => isNull is null ? match : Expression.OrElse(isNull, match);

        return op switch
        {
            StilFilterOperator.IsEmpty => isNull!,
            StilFilterOperator.IsNotEmpty => Expression.Not(isNull!),
            StilFilterOperator.Is => Expression.Equal(value, Constant(0)),
            StilFilterOperator.IsNot => OrNull(Expression.NotEqual(value, Constant(0))),
            StilFilterOperator.GreaterThan => Expression.GreaterThan(value, Constant(0)),
            StilFilterOperator.AtLeast => Expression.GreaterThanOrEqual(value, Constant(0)),
            StilFilterOperator.LessThan => Expression.LessThan(value, Constant(0)),
            StilFilterOperator.AtMost => Expression.LessThanOrEqual(value, Constant(0)),
            StilFilterOperator.Between => Expression.AndAlso(
                Expression.GreaterThanOrEqual(value, Constant(0)), Expression.LessThanOrEqual(value, Constant(1))),
            StilFilterOperator.IsOneOf => Enumerable.Range(0, values.Count)
                .Select(index => (Expression)Expression.Equal(value, Constant(index)))
                .Aggregate(Expression.OrElse),
            _ => OrNull(Enumerable.Range(0, values.Count)
                .Select(index => (Expression)Expression.NotEqual(value, Constant(index)))
                .Aggregate(Expression.AndAlso)),
        };
    }

    // Dates compare whole days: "is 10 December" is from its start up to the start of the next day,
    // so a DateTime with a time of day matches too. A DateTimeOffset's days are in UTC.
    private static Expression DateRule(StilFilterOperator op, Expression value, Type type, List<object?> values, Expression? isNull)
    {
        if (op is StilFilterOperator.IsEmpty or StilFilterOperator.IsNotEmpty)
        {
            return op == StilFilterOperator.IsEmpty ? isNull! : Expression.Not(isNull!);
        }

        Expression Day(int index, int days)
        {
            var date = ((DateOnly)values[index]!).AddDays(days);
            // Each branch is cast to object; otherwise C# would make the DateTime a DateTimeOffset.
            var start = type == typeof(DateOnly)
                ? (object)date
                : type == typeof(DateTime)
                    ? (object)date.ToDateTime(TimeOnly.MinValue)
                    : (object)new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            return Expression.Constant(start, value.Type);
        }

        Expression From(int index) => Expression.GreaterThanOrEqual(value, Day(index, 0));
        Expression Before(int index) => Expression.LessThan(value, Day(index, 0));
        Expression AfterDay(int index) => Expression.GreaterThanOrEqual(value, Day(index, 1));
        Expression ByEndOf(int index) => Expression.LessThan(value, Day(index, 1));

        return op switch
        {
            StilFilterOperator.Is => Expression.AndAlso(From(0), ByEndOf(0)),
            StilFilterOperator.IsNot => isNull is null
                ? Expression.OrElse(Before(0), AfterDay(0))
                : Expression.OrElse(isNull, Expression.OrElse(Before(0), AfterDay(0))),
            StilFilterOperator.GreaterThan => AfterDay(0),
            StilFilterOperator.AtLeast => From(0),
            StilFilterOperator.LessThan => Before(0),
            StilFilterOperator.AtMost => ByEndOf(0),
            _ => Expression.AndAlso(From(0), ByEndOf(1)),
        };
    }

    public static IQueryable<TItem> Sort<TItem>(IQueryable<TItem> query, IReadOnlyList<StilSort> sorts, Dictionary<string, StilFilterField<TItem>> fields)
    {
        var issues = ValidateSorts(sorts, fields);
        if (issues.Count > 0)
        {
            throw new StilFilterException(issues);
        }

        var first = true;
        foreach (var sort in sorts.Where(sort => sort.Direction != StilSortDirection.None))
        {
            query = SortBy(query, fields[sort.Field], sort.Direction == StilSortDirection.Descending, thenBy: !first);
            first = false;
        }

        return query;
    }

    // One step of a sort: OrderBy, or ThenBy after an earlier step.
    public static IQueryable<TItem> SortBy<TItem>(IQueryable<TItem> query, StilFilterField<TItem> field, bool descending, bool thenBy)
    {
        var method = (thenBy ? "ThenBy" : "OrderBy") + (descending ? "Descending" : "");
        return query.Provider.CreateQuery<TItem>(Expression.Call(
            typeof(Queryable), method, [typeof(TItem), field.Property.ReturnType], query.Expression, Expression.Quote(field.Property)));
    }

    private sealed class Rebinder(ParameterExpression parameter, Expression replacement) : ExpressionVisitor
    {
        protected override Expression VisitParameter(ParameterExpression node) => node == parameter ? replacement : node;
    }
}
