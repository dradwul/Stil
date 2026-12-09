using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using Stil.Blazor.Components;
using Op = Stil.Blazor.Components.StilFilterOperator;

namespace Stil.Blazor.Tests;

public class StilFilterTests
{
    public enum OrderStatus { Open, Closed, Cancelled }

    public sealed record Order(
        int Id,
        string? Customer,
        decimal Amount,
        int? Quantity,
        double Weight,
        DateTime Created,
        DateOnly? Due,
        DateTimeOffset Paid,
        bool Urgent,
        bool? Approved,
        OrderStatus Status,
        OrderStatus? Priority,
        string Region);

    private static readonly Order[] Orders =
    [
        new(1, "Acme AB", 1200m, 3, 1.5, new(2026, 12, 10, 14, 30, 0), new(2026, 12, 20), new(2026, 12, 10, 23, 30, 0, TimeSpan.Zero),
            true, true, OrderStatus.Open, OrderStatus.Closed, "North"),
        new(2, "Beta Oy", 800m, null, 2.0, new(2026, 12, 9, 8, 0, 0), null, new(2026, 12, 11, 0, 30, 0, TimeSpan.Zero),
            false, null, OrderStatus.Closed, null, "South"),
        new(3, "acorn", 1500.50m, 10, 0.5, new(2026, 12, 11), new(2026, 12, 10), new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero),
            false, false, OrderStatus.Open, OrderStatus.Cancelled, "North"),
        new(4, null, 0m, 1, 3.25, new(2026, 11, 30, 23, 59, 0), null, new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero),
            true, true, OrderStatus.Cancelled, OrderStatus.Closed, "East"),
        new(5, "", 950m, 0, 1.0, new(2026, 12, 10), new(2026, 12, 31), new(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
            false, null, OrderStatus.Closed, OrderStatus.Cancelled, "South"),
    ];

    private static readonly StilFilterOption[] Regions = [new("North", "North"), new("South", "South"), new("East", "East"), new("West", "West")];

    private static readonly StilFilterField<Order>[] Fields =
    [
        StilFilterField<Order>.For("customer", "Customer", order => order.Customer),
        StilFilterField<Order>.For("amount", "Amount", order => order.Amount),
        StilFilterField<Order>.For("quantity", "Quantity", order => order.Quantity),
        StilFilterField<Order>.For("weight", "Weight", order => order.Weight),
        StilFilterField<Order>.For("created", "Created", order => order.Created),
        StilFilterField<Order>.For("due", "Due", order => order.Due),
        StilFilterField<Order>.For("paid", "Paid", order => order.Paid),
        StilFilterField<Order>.For("urgent", "Urgent", order => order.Urgent),
        StilFilterField<Order>.For("approved", "Approved", order => order.Approved),
        StilFilterField<Order>.For("status", "Status", order => order.Status),
        StilFilterField<Order>.For("priority", "Priority", order => order.Priority),
        StilFilterField<Order>.For("region", "Region", order => order.Region, Regions),
    ];

    private static StilFilter Where(string field, Op op, string? value = null, string? value2 = null, params string[] values) => new()
    {
        Rules = [new StilFilterRule { Field = field, Operator = op, Value = value, Value2 = value2, Values = [.. values] }],
    };

    private static int[] Ids(StilFilter filter) =>
        [.. filter.ApplyTo(Orders.AsQueryable(), Fields).Select(order => order.Id).OrderBy(id => id)];

    private static int[] Ids(string field, Op op, string? value = null, string? value2 = null, params string[] values) =>
        Ids(Where(field, op, value, value2, values));

    // ----- Each type and operator ------------------------------------------------------------------

    [Theory]
    [InlineData(Op.Contains, "ac", new[] { 1, 3 })]
    [InlineData(Op.DoesNotContain, "ac", new[] { 2, 4, 5 })]
    [InlineData(Op.Is, "ACME AB", new[] { 1 })]
    [InlineData(Op.IsNot, "acme ab", new[] { 2, 3, 4, 5 })]
    [InlineData(Op.StartsWith, "be", new[] { 2 })]
    [InlineData(Op.EndsWith, "OY", new[] { 2 })]
    [InlineData(Op.IsEmpty, null, new[] { 4, 5 })]
    [InlineData(Op.IsNotEmpty, null, new[] { 1, 2, 3 })]
    public void TextIgnoresCaseAndNull(Op op, string? value, int[] expected) => Assert.Equal(expected, Ids("customer", op, value));

    [Theory]
    [InlineData("amount", Op.Is, "1200", null, new[] { 1 })]
    [InlineData("amount", Op.IsNot, "1200", null, new[] { 2, 3, 4, 5 })]
    [InlineData("amount", Op.GreaterThan, "950", null, new[] { 1, 3 })]
    [InlineData("amount", Op.AtLeast, "950", null, new[] { 1, 3, 5 })]
    [InlineData("amount", Op.LessThan, "800", null, new[] { 4 })]
    [InlineData("amount", Op.AtMost, "800", null, new[] { 2, 4 })]
    [InlineData("amount", Op.Between, "800", "1200", new[] { 1, 2, 5 })]
    [InlineData("amount", Op.Is, "1500.5", null, new[] { 3 })]
    [InlineData("quantity", Op.IsNot, "3", null, new[] { 2, 3, 4, 5 })]
    [InlineData("quantity", Op.GreaterThan, "1", null, new[] { 1, 3 })]
    [InlineData("quantity", Op.IsEmpty, null, null, new[] { 2 })]
    [InlineData("quantity", Op.IsNotEmpty, null, null, new[] { 1, 3, 4, 5 })]
    [InlineData("weight", Op.AtLeast, "1.5", null, new[] { 1, 2, 4 })]
    [InlineData("weight", Op.Between, "1e0", "2", new[] { 1, 2, 5 })]
    public void Numbers(string field, Op op, string? value, string? value2, int[] expected) =>
        Assert.Equal(expected, Ids(field, op, value, value2));

    [Theory]
    [InlineData("created", Op.Is, "2026-12-10", null, new[] { 1, 5 })]
    [InlineData("created", Op.IsNot, "2026-12-10", null, new[] { 2, 3, 4 })]
    [InlineData("created", Op.GreaterThan, "2026-12-10", null, new[] { 3 })]
    [InlineData("created", Op.AtLeast, "2026-12-10", null, new[] { 1, 3, 5 })]
    [InlineData("created", Op.LessThan, "2026-12-10", null, new[] { 2, 4 })]
    [InlineData("created", Op.AtMost, "2026-12-10", null, new[] { 1, 2, 4, 5 })]
    [InlineData("created", Op.Between, "2026-12-01", "2026-12-10", new[] { 1, 2, 5 })]
    [InlineData("due", Op.Is, "2026-12-10", null, new[] { 3 })]
    [InlineData("due", Op.IsNot, "2026-12-10", null, new[] { 1, 2, 4, 5 })]
    [InlineData("due", Op.LessThan, "2026-12-20", null, new[] { 3 })]
    [InlineData("due", Op.IsEmpty, null, null, new[] { 2, 4 })]
    [InlineData("paid", Op.Is, "2026-12-10", null, new[] { 1, 5 })]
    [InlineData("paid", Op.AtLeast, "2026-12-10", null, new[] { 1, 2, 5 })]
    public void DatesAreWholeDays(string field, Op op, string? value, string? value2, int[] expected) =>
        Assert.Equal(expected, Ids(field, op, value, value2));

    [Theory]
    [InlineData("urgent", Op.Is, "true", new[] { 1, 4 })]
    [InlineData("urgent", Op.Is, "False", new[] { 2, 3, 5 })]
    [InlineData("approved", Op.Is, "false", new[] { 3 })]
    [InlineData("approved", Op.IsEmpty, null, new[] { 2, 5 })]
    [InlineData("status", Op.Is, "Open", new[] { 1, 3 })]
    [InlineData("status", Op.Is, "open", new[] { 1, 3 })]
    [InlineData("status", Op.IsNot, "Open", new[] { 2, 4, 5 })]
    [InlineData("priority", Op.IsNot, "Closed", new[] { 2, 3, 5 })]
    [InlineData("priority", Op.IsEmpty, null, new[] { 2 })]
    [InlineData("region", Op.Is, "North", new[] { 1, 3 })]
    [InlineData("region", Op.IsNot, "North", new[] { 2, 4, 5 })]
    public void YesNoAndChoices(string field, Op op, string? value, int[] expected) => Assert.Equal(expected, Ids(field, op, value));

    [Fact]
    public void OneOfAndNoneOf()
    {
        Assert.Equal([2, 4, 5], Ids("status", Op.IsOneOf, values: ["Closed", "Cancelled"]));
        Assert.Equal([2, 4, 5], Ids("status", Op.IsNotOneOf, values: ["Open"]));
        Assert.Equal([3, 5], Ids("priority", Op.IsOneOf, values: ["Cancelled", " "]));
        Assert.Equal([2], Ids("priority", Op.IsNotOneOf, values: ["Closed", "Cancelled"]));
        Assert.Equal([2, 4, 5], Ids("region", Op.IsOneOf, values: ["South", "East"]));
    }

    // ----- Groups ------------------------------------------------------------------------------------

    [Fact]
    public void OrGroup()
    {
        var filter = new StilFilter
        {
            Logic = StilFilterLogic.Or,
            Rules =
            [
                new() { Field = "status", Operator = Op.Is, Value = "Closed" },
                new() { Field = "amount", Operator = Op.GreaterThan, Value = "1200" },
            ],
        };

        Assert.Equal([2, 3, 5], Ids(filter));
    }

    [Fact]
    public void NestedGroups()
    {
        // Urgent, and (in the East or at least 1000).
        var filter = new StilFilter
        {
            Rules = [new() { Field = "urgent", Operator = Op.Is, Value = "true" }],
            Groups =
            [
                new()
                {
                    Logic = StilFilterLogic.Or,
                    Rules =
                    [
                        new() { Field = "region", Operator = Op.Is, Value = "East" },
                        new() { Field = "amount", Operator = Op.AtLeast, Value = "1000" },
                    ],
                },
            ],
        };

        Assert.Equal([1, 4], Ids(filter));
        Assert.Equal([2, 3, 5], Ids(new StilFilter { Rules = [new() { Field = "urgent", Operator = Op.Is, Value = "false" }], Groups = [new()] }));
    }

    [Fact]
    public void IncompleteRulesAreLeftOut()
    {
        var query = Orders.AsQueryable();
        var filter = new StilFilter
        {
            Rules =
            [
                new() { Field = "amount", Operator = Op.GreaterThan },
                new() { Field = "", Operator = Op.Is, Value = "1" },
                new() { Field = "amount", Operator = Op.Between, Value = "1" },
                new() { Field = "status", Operator = Op.IsOneOf, Values = ["", " "] },
            ],
            Groups = [new() { Logic = StilFilterLogic.Or }],
        };

        Assert.True(filter.IsEmpty);
        Assert.Empty(filter.Validate(Fields));
        Assert.Null(filter.ToExpression(Fields));
        Assert.Same(query, filter.ApplyTo(query, Fields));
        Assert.True(new StilFilter().IsEmpty);

        filter.Rules.Add(new() { Field = "customer", Operator = Op.IsEmpty });
        Assert.False(filter.IsEmpty);
        Assert.Equal([4, 5], Ids(filter));
    }

    // ----- What is wrong is reported -------------------------------------------------------------------

    [Theory]
    [InlineData("missing", Op.Is, "1", StilFilterIssueKind.UnknownField)]
    [InlineData("amount", Op.Contains, "1", StilFilterIssueKind.OperatorNotAllowed)]
    [InlineData("amount", Op.IsEmpty, null, StilFilterIssueKind.OperatorNotAllowed)]
    [InlineData("urgent", Op.IsNot, "true", StilFilterIssueKind.OperatorNotAllowed)]
    [InlineData("amount", Op.Is, "abc", StilFilterIssueKind.InvalidValue)]
    [InlineData("amount", Op.Is, "1,5", StilFilterIssueKind.InvalidValue)]
    [InlineData("quantity", Op.Is, "1.5", StilFilterIssueKind.InvalidValue)]
    [InlineData("quantity", Op.Is, "99999999999", StilFilterIssueKind.InvalidValue)]
    [InlineData("weight", Op.Is, "NaN", StilFilterIssueKind.InvalidValue)]
    [InlineData("created", Op.Is, "10/12/2026", StilFilterIssueKind.InvalidValue)]
    [InlineData("urgent", Op.Is, "yes", StilFilterIssueKind.InvalidValue)]
    [InlineData("status", Op.Is, "Pending", StilFilterIssueKind.InvalidValue)]
    [InlineData("status", Op.Is, "1", StilFilterIssueKind.InvalidValue)]
    [InlineData("region", Op.Is, "north", StilFilterIssueKind.InvalidValue)]
    public void ProblemsAreReported(string field, Op op, string? value, StilFilterIssueKind kind)
    {
        var filter = Where(field, op, value);

        var issue = Assert.Single(filter.Validate(Fields));
        Assert.Equal(kind, issue.Kind);
        Assert.Equal(field, issue.Field);
        Assert.Same(filter.Rules[0], issue.Rule);

        var error = Assert.Throws<StilFilterException>(() => filter.ApplyTo(Orders.AsQueryable(), Fields));
        Assert.Equal(issue, Assert.Single(error.Issues));
    }

    [Fact]
    public void EveryProblemInEveryGroupIsListed()
    {
        var filter = new StilFilter
        {
            Rules = [new() { Field = "amount", Operator = Op.Is, Value = "x" }],
            Groups = [new() { Groups = [new() { Rules = [new() { Field = "nope", Operator = Op.Is, Value = "1" }] }] }],
        };

        Assert.Equal(
            [StilFilterIssueKind.InvalidValue, StilFilterIssueKind.UnknownField],
            filter.Validate(Fields).Select(issue => issue.Kind));
        Assert.Equal(2, Assert.Throws<StilFilterException>(() => filter.ToExpression(Fields)).Issues.Count);
    }

    // ----- Fields ----------------------------------------------------------------------------------------

    [Fact]
    public void FieldsFollowTheirType()
    {
        var byKey = Fields.ToDictionary(field => field.Key);

        Assert.Equal(StilFilterType.Text, byKey["customer"].Type);
        Assert.Equal(StilFilterType.Number, byKey["amount"].Type);
        Assert.Equal(StilFilterType.Date, byKey["paid"].Type);
        Assert.Equal(StilFilterType.Boolean, byKey["urgent"].Type);
        Assert.Equal(StilFilterType.Choice, byKey["status"].Type);
        Assert.Equal(StilFilterType.Choice, byKey["region"].Type);

        Assert.Equal(typeof(int), byKey["quantity"].ValueType);
        Assert.True(byKey["quantity"].AllowsEmpty);
        Assert.False(byKey["amount"].AllowsEmpty);
        Assert.True(byKey["customer"].AllowsEmpty);

        Assert.DoesNotContain(Op.IsEmpty, byKey["amount"].Operators);
        Assert.Contains(Op.IsEmpty, byKey["quantity"].Operators);
        Assert.Equal([Op.Is], byKey["urgent"].Operators);
        Assert.Equal(["Open", "Closed", "Cancelled"], byKey["status"].Options!.Select(option => option.Value));
        Assert.Null(byKey["amount"].Options);
    }

    [Fact]
    public void FieldsThatCannotBeFiltered()
    {
        Assert.Throws<ArgumentException>(() => StilFilterField<Order>.For("id", "Id", order => Guid.Empty));
        Assert.Throws<ArgumentException>(() => StilFilterField<Order>.For("amount", "Amount", order => order.Amount, Regions));
        Assert.Throws<ArgumentException>(() => StilFilterField<Order>.For(" ", "Amount", order => order.Amount));

        StilFilterField<Order>[] twice = [Fields[1], StilFilterField<Order>.For("amount", "Sum", order => order.Amount)];
        Assert.Throws<ArgumentException>(() => Where("amount", Op.Is, "1").ApplyTo(Orders.AsQueryable(), twice));
    }

    // ----- Expressions a database can run ----------------------------------------------------------------

    [Fact]
    public void ExpressionsUseOnlyWhatEfCoreTranslates()
    {
        var filter = new StilFilter
        {
            Logic = StilFilterLogic.Or,
            Rules =
            [
                .. Enum.GetValues<Op>()
                    .SelectMany(op => Fields.Where(field => field.Operators.Contains(op)).Select(field => new StilFilterRule
                    {
                        Field = field.Key,
                        Operator = op,
                        Value = SampleValue(field),
                        Value2 = SampleValue(field),
                        Values = [SampleValue(field)],
                    })),
            ],
        };

        var expression = filter.ToExpression(Fields)!;
        var calls = new CallCollector();
        calls.Visit(expression);

        Assert.All(calls.Methods, method => Assert.Contains(method.Name, new[] { "ToLower", "Contains", "StartsWith", "EndsWith" }));
        Assert.All(calls.Methods, method => Assert.Equal(typeof(string), method.DeclaringType));
        Assert.Equal(5, Orders.AsQueryable().Count(expression));
    }

    private static string SampleValue(StilFilterField<Order> field) => field.Type switch
    {
        StilFilterType.Number => "1",
        StilFilterType.Date => "2026-12-10",
        StilFilterType.Boolean => "true",
        StilFilterType.Choice => field.Options![0].Value,
        _ => "a",
    };

    private sealed class CallCollector : ExpressionVisitor
    {
        public List<MethodInfo> Methods { get; } = [];

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            Methods.Add(node.Method);
            return base.VisitMethodCall(node);
        }

        protected override Expression VisitInvocation(InvocationExpression node) =>
            throw new InvalidOperationException("An invocation cannot be translated to SQL.");
    }

    // ----- Sorting ---------------------------------------------------------------------------------------------

    [Fact]
    public void SortsOnSeveralFields()
    {
        StilSort[] sorts = [new("status"), new("customer", StilSortDirection.None), new("amount", StilSortDirection.Descending)];

        var sorted = StilSort.ApplyTo(Orders.AsQueryable(), sorts, Fields).Select(order => order.Id);

        Assert.Equal([3, 1, 5, 2, 4], sorted);
        Assert.Empty(StilSort.Validate(sorts, Fields));
        var query = Orders.AsQueryable();
        Assert.Same(query, StilSort.ApplyTo(query, [], Fields));
    }

    [Fact]
    public void SortingByAMissingFieldIsReported()
    {
        StilSort[] sorts = [new("status"), new("nope", StilSortDirection.Descending), new("gone", StilSortDirection.None)];

        var issue = Assert.Single(StilSort.Validate(sorts, Fields));
        Assert.Equal(StilFilterIssueKind.UnknownField, issue.Kind);
        Assert.Equal("nope", issue.Field);
        Assert.Throws<StilFilterException>(() => StilSort.ApplyTo(Orders.AsQueryable(), sorts, Fields));
    }

    // ----- JSON --------------------------------------------------------------------------------------------------

    [Fact]
    public void JsonIsShort()
    {
        Assert.Equal(
            """{"logic":"And","rules":[{"field":"amount","operator":"GreaterThan","value":"1000"}]}""",
            StilFilterJson.Serialize(Where("amount", Op.GreaterThan, "1000")));
        Assert.Equal(
            """[{"field":"status","direction":"Descending"}]""",
            StilFilterJson.SerializeSorts([new StilSort("status", StilSortDirection.Descending)]));
    }

    [Fact]
    public void JsonRoundTrip()
    {
        var filter = new StilFilter
        {
            Logic = StilFilterLogic.Or,
            Rules = [new() { Field = "amount", Operator = Op.Between, Value = "800", Value2 = "1200" }],
            Groups = [new() { Rules = [new() { Field = "status", Operator = Op.IsOneOf, Values = ["Closed", "Cancelled"] }] }],
        };

        var read = StilFilterJson.Deserialize(StilFilterJson.Serialize(filter, indented: true));

        Assert.Equal(StilFilterJson.Serialize(filter), StilFilterJson.Serialize(read));
        Assert.Equal(Ids(filter), Ids(read));
        Assert.Equal([new StilSort("a"), new StilSort("b", StilSortDirection.Descending)],
            StilFilterJson.DeserializeSorts(StilFilterJson.SerializeSorts([new StilSort("a"), new StilSort("b", StilSortDirection.Descending)])));
    }

    [Fact]
    public void JsonWithNullsAndCommentsIsRead()
    {
        var filter = StilFilterJson.Deserialize("""
            // Saved by a user
            {
              "rules": null,
              "groups": [{ "rules": [{ "field": "status", "operator": "IsOneOf", "values": ["Open", null] }], "groups": null }],
            }
            """);

        Assert.Empty(filter.Rules);
        Assert.Equal(["Open"], filter.Groups[0].Rules[0].Values);
        Assert.Equal([1, 3], Ids(filter));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("""{"rules":[{"field":"amount","operator":"Resembles","value":"1"}]}""")]
    [InlineData("[]")]
    public void JsonThatIsNotAFilterIsRefused(string json) => Assert.ThrowsAny<JsonException>(() => StilFilterJson.Deserialize(json));

    [Fact]
    public void DeepJsonIsRefused()
    {
        var json = string.Concat(Enumerable.Repeat("""{"groups":[""", 40)) + "{}" + string.Concat(Enumerable.Repeat("]}", 40));

        Assert.ThrowsAny<JsonException>(() => StilFilterJson.Deserialize(json));
    }

    [Theory]
    [InlineData("""[{"direction":"Ascending"}]""")]
    [InlineData("""[null]""")]
    [InlineData("""{}""")]
    public void SortsThatAreNotSortsAreRefused(string json) => Assert.ThrowsAny<JsonException>(() => StilFilterJson.DeserializeSorts(json));

    [Fact]
    public void ClonesShareNothing()
    {
        var filter = new StilFilter
        {
            Rules = [new() { Field = "status", Operator = Op.IsOneOf, Values = ["Open"] }],
            Groups = [new() { Rules = [new() { Field = "amount", Operator = Op.Is, Value = "1" }] }],
        };

        var copy = filter.Clone();
        copy.Rules[0].Values.Add("Closed");
        copy.Groups[0].Rules[0].Value = "2";
        copy.Groups.Add(new());

        Assert.Equal(["Open"], filter.Rules[0].Values);
        Assert.Equal("1", filter.Groups[0].Rules[0].Value);
        Assert.Single(filter.Groups);
    }
}
