using System.Text;
using System.Text.Json;
using Stil.Blazor.Components;
using Op = Stil.Blazor.Components.StilFilterOperator;

namespace Stil.Blazor.Tests;

public class StilFilterLinkTests
{
    private static StilFilter Sample() => new()
    {
        Rules =
        [
            new() { Field = "status", Operator = Op.IsOneOf, Values = ["Pending", "Shipped"] },
            new() { Field = "customer", Operator = Op.StartsWith, Value = "Åhlén & Co" },
        ],
        Groups =
        [
            new()
            {
                Logic = StilFilterLogic.Or,
                Rules =
                [
                    new() { Field = "amount", Operator = Op.Between, Value = "1000", Value2 = "5000.5" },
                    new() { Field = "express", Value = "true" },
                ],
            },
        ],
    };

    [Fact]
    public void AFilterGoesThroughALinkUnchanged()
    {
        var filter = Sample();

        var text = StilFilterLink.Encode(filter)!;

        Assert.Matches("^[A-Za-z0-9_-]+$", text);
        Assert.Equal(StilFilterJson.Serialize(filter), StilFilterJson.Serialize(StilFilterLink.Decode(text)));
    }

    [Fact]
    public void TheLinkLeavesOutDefaultsAndIsShorterThanTheJson()
    {
        var filter = Sample();

        var json = Encoding.UTF8.GetString(System.Buffers.Text.Base64Url.DecodeFromChars(StilFilterLink.Encode(filter)));

        Assert.DoesNotContain("\"logic\":\"And\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("\"operator\":\"Is\"", json, StringComparison.Ordinal);
        Assert.Contains("\"logic\":\"Or\"", json, StringComparison.Ordinal);
        Assert.True(json.Length < StilFilterJson.Serialize(filter).Length);
    }

    [Fact]
    public void UnfinishedRulesEmptyGroupsAndUnusedValuesAreLeftOut()
    {
        var filter = new StilFilter
        {
            Rules =
            [
                new() { Field = "amount", Operator = Op.GreaterThan, Value = "100", Value2 = "900", Values = ["1", "2"] },
                new() { Field = "customer", Operator = Op.Contains },
                new() { Field = "status", Operator = Op.IsOneOf, Value = "Open", Values = ["", "Closed"] },
                new() { Field = "due", Operator = Op.IsEmpty, Value = "2026-12-10" },
            ],
            Groups = [new() { Logic = StilFilterLogic.Or, Rules = [new() { Field = "", Value = "x" }] }],
        };

        var read = StilFilterLink.Decode(StilFilterLink.Encode(filter)!);

        Assert.Empty(read.Groups);
        Assert.Collection(
            read.Rules,
            rule => Assert.Equal(("amount", Op.GreaterThan, "100", (string?)null, 0), (rule.Field, rule.Operator, rule.Value, rule.Value2, rule.Values.Count)),
            rule => Assert.Equal(("status", Op.IsOneOf, (string?)null, "Closed"), (rule.Field, rule.Operator, rule.Value, string.Join('|', rule.Values))),
            rule => Assert.Equal(("due", Op.IsEmpty, (string?)null), (rule.Field, rule.Operator, rule.Value)));
    }

    [Fact]
    public void AFilterWithoutACompleteRuleHasNoLink()
    {
        Assert.Null(StilFilterLink.Encode(null));
        Assert.Null(StilFilterLink.Encode(new StilFilter()));
        Assert.Null(StilFilterLink.Encode(new StilFilter { Rules = [new() { Field = "amount", Operator = Op.Between, Value = "1" }] }));
    }

    [Fact]
    public void ALinkDoesNotChangeTheFilterItCameFrom()
    {
        var filter = Sample();
        filter.Rules.Add(new() { Field = "customer" });
        var before = StilFilterJson.Serialize(filter);

        StilFilterLink.Encode(filter);

        Assert.Equal(before, StilFilterJson.Serialize(filter));
    }

    [Theory]
    [InlineData("not base64!")]
    [InlineData("W10")] // [] is JSON, but not a filter
    [InlineData("eyJydWxlcyI6")] // {"rules": cut short
    public void ABrokenLinkIsRefused(string text)
    {
        Assert.False(StilFilterLink.TryDecode(text, out var filter));
        Assert.Null(filter);
        Assert.ThrowsAny<Exception>(() => StilFilterLink.Decode(text));
    }

    [Fact]
    public void AnEmptyObjectIsAnEmptyFilter()
    {
        Assert.True(StilFilterLink.TryDecode("e30", out var filter)); // {}
        Assert.True(filter.IsEmpty);
    }

    [Fact]
    public void BadBase64IsAFormatErrorAndBadJsonAJsonError()
    {
        Assert.Throws<FormatException>(() => StilFilterLink.Decode("@@@"));
        Assert.ThrowsAny<JsonException>(() => StilFilterLink.Decode("W10"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NoTextIsNoFilter(string? text)
    {
        Assert.False(StilFilterLink.TryDecode(text, out var filter));
        Assert.Null(filter);
    }

    [Fact]
    public void ATooLongLinkIsRefused()
    {
        var text = new string('A', StilFilterLink.MaxLength + 4);

        Assert.Throws<FormatException>(() => StilFilterLink.Decode(text));
        Assert.False(StilFilterLink.TryDecode(text, out _));
    }

    [Fact]
    public void ALinkThatNestsTooDeepIsRefused()
    {
        var json = string.Concat(Enumerable.Repeat("{\"groups\":[", 40)) + "{}" + string.Concat(Enumerable.Repeat("]}", 40));
        var text = System.Buffers.Text.Base64Url.EncodeToString(Encoding.UTF8.GetBytes(json));

        Assert.False(StilFilterLink.TryDecode(text, out _));
    }

    [Fact]
    public void SortsAreReadableAndGoBackUnchanged()
    {
        StilSort[] sorts = [new("amount", StilSortDirection.Descending), new("customer"), new("order.date", StilSortDirection.Descending)];

        var text = StilFilterLink.EncodeSorts(sorts);

        Assert.Equal("-amount,customer,-order.date", text);
        Assert.Equal(sorts, StilFilterLink.DecodeSorts(text));
    }

    [Fact]
    public void ASortKeyWithACommaOrALeadingMinusIsEscaped()
    {
        StilSort[] sorts = [new("-odd,key"), new("50%", StilSortDirection.Descending)];

        var text = StilFilterLink.EncodeSorts(sorts);

        Assert.Equal("%2Dodd%2Ckey,-50%25", text);
        Assert.Equal(sorts, StilFilterLink.DecodeSorts(text));
    }

    [Fact]
    public void NoSortsHaveNoLinkAndUnsortedOnesAreLeftOut()
    {
        Assert.Null(StilFilterLink.EncodeSorts(null));
        Assert.Null(StilFilterLink.EncodeSorts([]));
        Assert.Equal("b", StilFilterLink.EncodeSorts([new StilSort("a", StilSortDirection.None), new StilSort("b")]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" , ,- ,")]
    public void NoOrEmptySortTextGivesNoSorts(string? text) => Assert.Empty(StilFilterLink.DecodeSorts(text));

    [Fact]
    public void ReadingSortsSkipsRepeatsAndStopsAtTwenty()
    {
        Assert.Equal([new StilSort("a"), new StilSort("b", StilSortDirection.Descending)], StilFilterLink.DecodeSorts(" a , -b, -a ,b"));
        Assert.Equal(20, StilFilterLink.DecodeSorts(string.Join(',', Enumerable.Range(0, 30).Select(i => $"f{i}"))).Count);
    }

    [Fact]
    public void ALinkedFilterIsCheckedAgainstTheFields()
    {
        StilFilterField<Person>[] fields = [StilFilterField<Person>.For("age", "Age", p => p.Age)];
        var filter = new StilFilter { Rules = [new() { Field = "name", Value = "x" }, new() { Field = "age", Operator = Op.GreaterThan, Value = "abc" }] };

        var read = StilFilterLink.Decode(StilFilterLink.Encode(filter)!);

        Assert.Equal([StilFilterIssueKind.UnknownField, StilFilterIssueKind.InvalidValue], read.Validate(fields).Select(issue => issue.Kind));
    }

    public sealed record Person(string Name, int Age);
}
