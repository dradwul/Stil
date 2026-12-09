using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;
using Op = Stil.Blazor.Components.StilFilterOperator;

namespace Stil.Blazor.Tests;

public class StilFilterBuilderTests
{
    public enum Stage { Lead, Won, Lost }

    public sealed record Deal(string? Customer, decimal Amount, DateOnly Closed, bool Signed, Stage Stage, int? Seats);

    private static readonly StilFilterField<Deal>[] Fields =
    [
        StilFilterField<Deal>.For("customer", "Customer", deal => deal.Customer),
        StilFilterField<Deal>.For("amount", "Amount", deal => deal.Amount),
        StilFilterField<Deal>.For("closed", "Closed", deal => deal.Closed),
        StilFilterField<Deal>.For("signed", "Signed", deal => deal.Signed),
        StilFilterField<Deal>.For("stage", "Stage", deal => deal.Stage,
            [new("Lead", "New lead"), new("Won", "Won"), new("Lost", "Lost")]),
        StilFilterField<Deal>.For("seats", "Seats", deal => deal.Seats),
    ];

    private static BunitContext Context()
    {
        var context = new BunitContext();
        context.Services.AddStil();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    private static IRenderedComponent<StilFilterBuilder<Deal>> Render(BunitContext context, StilFilter? filter, Action<StilFilter> changed,
        int maxDepth = 3) =>
        context.Render<StilFilterBuilder<Deal>>(parameters => parameters
            .Add(component => component.Fields, Fields)
            .Add(component => component.Filter, filter)
            .Add(component => component.MaxDepth, maxDepth)
            .Add(component => component.FilterChanged, changed));

    private static StilFilter Rule(string field, Op op, string? value = null) =>
        new() { Rules = [new StilFilterRule { Field = field, Operator = op, Value = value }] };

    private static IElement Button(IRenderedComponent<StilFilterBuilder<Deal>> cut, string text) =>
        cut.FindAll("button").Last(button => button.TextContent.Trim() == text);

    private static string? Focused(BunitContext context) =>
        context.JSInterop.Invocations.LastOrDefault(invocation => invocation.Identifier.EndsWith("focus", StringComparison.Ordinal))
            .Arguments is [ElementReference element, ..] ? element.Id : null;

    private static string Summary(IRenderedComponent<StilFilterBuilder<Deal>> cut) => cut.Find(".stil-filter-summary").TextContent.Trim();

    [Fact]
    public void EmptyFilterHasOneGroupAndSaysSo()
    {
        using var context = Context();
        var cut = Render(context, null, _ => { });

        Assert.Equal("Filter", cut.Find("fieldset.stil-filter-group > legend").TextContent.Trim());
        Assert.Equal("No filter: everything is shown.", Summary(cut));
        Assert.Empty(cut.FindAll(".stil-filter-rule"));
        Assert.Equal("And", cut.Find("fieldset select").GetAttribute("value"));
        Assert.Equal("Match", cut.Find($"label[for='{cut.Find("fieldset select").Id}']").TextContent.Trim());
    }

    [Fact]
    public void AddingARuleFocusesItsField()
    {
        using var context = Context();
        StilFilter? raised = null;
        var cut = Render(context, null, filter => raised = filter);

        Button(cut, "Add a rule").Click();

        var row = cut.Find(".stil-filter-rule");
        Assert.Equal("group", row.GetAttribute("role"));
        Assert.Equal("Rule 1", row.GetAttribute("aria-label"));
        var field = row.QuerySelector("select")!;
        Assert.Equal("Field", field.GetAttribute("aria-label"));
        Assert.Equal("Choose a field…", field.QuerySelector("option")!.TextContent);
        Assert.Equal(field.GetAttribute("blazor:elementreference"), Focused(context));
        Assert.Equal("Rule added", cut.Find("[role=status]").TextContent);
        Assert.False(Assert.Single(raised!.Rules).IsComplete);
    }

    [Fact]
    public void ChoosingAFieldOffersItsOperatorsAndInput()
    {
        using var context = Context();
        StilFilter? raised = null;
        var cut = Render(context, Rule("", Op.Is), filter => raised = filter);

        cut.Find(".stil-filter-rule select").Change("amount");

        var selects = cut.FindAll(".stil-filter-rule select");
        Assert.Equal(
            ["is", "is not", "is greater than", "is at least", "is less than", "is at most", "is between"],
            selects[1].QuerySelectorAll("option").Select(option => option.TextContent));
        var input = cut.Find(".stil-filter-rule input");
        Assert.Equal("number", input.GetAttribute("type"));
        Assert.Equal("any", input.GetAttribute("step"));
        Assert.Equal("Value", input.GetAttribute("aria-label"));

        input.Change("1200.5");

        var rule = Assert.Single(raised!.Rules);
        Assert.Equal(("amount", Op.Is, "1200.5"), (rule.Field, rule.Operator, rule.Value));
        Assert.Equal("Amount is 1200.5", Summary(cut));
    }

    [Theory]
    [InlineData("customer", "input[type=text]")]
    [InlineData("closed", "input[type=date]")]
    [InlineData("signed", "select[aria-label=Value]")]
    [InlineData("stage", "select[aria-label=Value]")]
    public void EachTypeHasItsInput(string field, string selector)
    {
        using var context = Context();
        var cut = Render(context, Rule(field, Fields.First(f => f.Key == field).Operators[0]), _ => { });

        Assert.Single(cut.FindAll($".stil-filter-rule {selector}"));
    }

    [Fact]
    public void DatesUseWordsForTime()
    {
        using var context = Context();
        var cut = Render(context, Rule("closed", Op.GreaterThan, "2026-12-10"), _ => { });

        Assert.Contains("is after", cut.FindAll(".stil-filter-rule select")[1].TextContent);
        Assert.Equal("Closed is after 12/10/2026", Summary(cut));
    }

    [Fact]
    public void ChoicesAndYesNoShowTheirText()
    {
        using var context = Context();
        var cut = Render(context, Rule("signed", Op.Is), _ => { });

        Assert.Equal(["Choose…", "Yes", "No"], cut.Find("select[aria-label=Value]").QuerySelectorAll("option").Select(o => o.TextContent));
        cut.Find("select[aria-label=Value]").Change("false");
        Assert.Equal("Signed is No", Summary(cut));

        cut.Render(parameters => parameters.Add(component => component.Filter, Rule("stage", Op.Is, "Lead")));
        Assert.Equal("Stage is New lead", Summary(cut));
    }

    [Fact]
    public void OneOfIsCheckboxesInTheOptionsOrder()
    {
        using var context = Context();
        StilFilter? raised = null;
        var cut = Render(context, Rule("stage", Op.Is, "Lost"), filter => raised = filter);

        cut.FindAll(".stil-filter-rule select")[1].Change("IsOneOf");
        var boxes = cut.FindAll(".stil-filter-rule input[type=checkbox]");
        Assert.Equal(3, boxes.Count);
        Assert.Equal("Values", cut.Find(".stil-filter-rule [role=group]").GetAttribute("aria-label"));
        Assert.True(boxes[2].HasAttribute("checked"));

        boxes[0].Change(true);

        Assert.Equal(["Lead", "Lost"], raised!.Rules[0].Values);
        Assert.Equal("Stage is one of New lead, Lost", Summary(cut));

        cut.FindAll(".stil-filter-rule input[type=checkbox]")[2].Change(false);
        Assert.Equal(["Lead"], raised.Rules[0].Values);
    }

    [Fact]
    public void BetweenHasTwoInputsAndEmptyHasNone()
    {
        using var context = Context();
        var cut = Render(context, Rule("seats", Op.Between), _ => { });

        Assert.Equal(["From", "To"], cut.FindAll(".stil-filter-rule input").Select(input => input.GetAttribute("aria-label")));
        cut.FindAll(".stil-filter-rule input")[0].Change("2");
        cut.FindAll(".stil-filter-rule input")[1].Change("10");
        Assert.Equal("Seats is between 2 and 10", Summary(cut));

        cut.FindAll(".stil-filter-rule select")[1].Change("IsEmpty");
        Assert.Empty(cut.FindAll(".stil-filter-rule input"));
        Assert.Equal("Seats is empty", Summary(cut));
    }

    [Fact]
    public void ANewFieldStartsAgain()
    {
        using var context = Context();
        StilFilter? raised = null;
        var cut = Render(context, Rule("amount", Op.GreaterThan, "5"), filter => raised = filter);

        cut.Find(".stil-filter-rule select").Change("customer");

        var rule = raised!.Rules[0];
        Assert.Equal((Op.Contains, null), (rule.Operator, rule.Value));
        Assert.Equal("", cut.Find(".stil-filter-rule input").GetAttribute("value") ?? "");
    }

    [Fact]
    public void LogicAndGroups()
    {
        using var context = Context();
        StilFilter? raised = null;
        var start = new StilFilter
        {
            Rules =
            [
                new() { Field = "customer", Operator = Op.Contains, Value = "ab" },
                new() { Field = "signed", Operator = Op.Is, Value = "true" },
            ],
        };
        var cut = Render(context, start, filter => raised = filter);

        Button(cut, "Add a group").Click();

        var nested = cut.Find("fieldset.stil-filter-group-nested");
        Assert.Equal("Group 1", nested.QuerySelector("legend")!.TextContent.Trim());
        Assert.Equal("Or", nested.QuerySelector("select")!.GetAttribute("value"));
        Assert.Equal(nested.QuerySelector(".stil-filter-rule select")!.GetAttribute("blazor:elementreference"), Focused(context));
        Assert.Equal("Group added", cut.Find(".stil-filter-builder > [role=status]").TextContent);

        nested.QuerySelector(".stil-filter-rule select")!.Change("amount");
        cut.Find("fieldset.stil-filter-group-nested .stil-filter-rule input").Change("1000");
        cut.Find("fieldset.stil-filter-group-nested").QuerySelectorAll("button").Single(b => b.TextContent.Trim() == "Add a rule").Click();
        var rows = cut.FindAll("fieldset.stil-filter-group-nested .stil-filter-rule");
        Assert.Equal("Rule 2", rows[1].GetAttribute("aria-label"));
        rows[1].QuerySelector("select")!.Change("stage");
        cut.FindAll("fieldset.stil-filter-group-nested .stil-filter-rule")[1].QuerySelector("select[aria-label=Value]")!.Change("Won");

        Assert.Equal("Customer contains “ab” and Signed is Yes and (Amount is 1000 or Stage is Won)", Summary(cut));
        Assert.Equal(StilFilterLogic.Or, raised!.Groups[0].Logic);

        cut.Find("fieldset select").Change("Or");
        Assert.Equal(StilFilterLogic.Or, raised.Logic);
        Assert.Equal("Customer contains “ab” or Signed is Yes or (Amount is 1000 or Stage is Won)", Summary(cut));
    }

    [Fact]
    public void RemovingMovesTheFocusToTheGroup()
    {
        using var context = Context();
        StilFilter? raised = null;
        var start = new StilFilter
        {
            Rules = [new() { Field = "amount", Operator = Op.Is, Value = "1" }, new() { Field = "seats", Operator = Op.IsEmpty }],
            Groups = [Rule("signed", Op.Is, "true")],
        };
        var cut = Render(context, start, filter => raised = filter);

        var addRule = cut.Find("fieldset").Children.Last(c => c.ClassList.Contains("stil-cluster")).QuerySelectorAll("button")
            .First(b => b.TextContent.Trim() == "Add a rule").GetAttribute("blazor:elementreference");
        var remove = cut.FindAll(".stil-filter-rule")[0].QuerySelector("button")!;
        Assert.Equal("Remove rule 1", remove.GetAttribute("aria-label"));
        remove.Click();

        Assert.Equal("Seats is empty and Signed is Yes", Summary(cut));
        Assert.Equal("Rule removed", cut.Find(".stil-filter-builder > [role=status]").TextContent);
        Assert.Equal(addRule, Focused(context));

        Button(cut, "Remove group 1").Click();
        Assert.Empty(raised!.Groups);
        Assert.Empty(cut.FindAll("fieldset.stil-filter-group-nested"));
        Assert.Equal("Group removed", cut.Find(".stil-filter-builder > [role=status]").TextContent);
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    public void MaxDepthLimitsGroups(int maxDepth, int levels)
    {
        using var context = Context();
        var cut = Render(context, null, _ => { }, maxDepth);

        // Each new group goes inside the one before, so the last fieldset is the deepest.
        for (var level = 0; level < levels; level++)
        {
            cut.FindAll("fieldset").Last().QuerySelectorAll("button").Single(button => button.TextContent.Trim() == "Add a group").Click();
        }

        Assert.Equal(levels, cut.FindAll("fieldset.stil-filter-group-nested").Count);
        Assert.DoesNotContain(cut.FindAll("fieldset").Last().QuerySelectorAll("button"), button => button.TextContent.Trim() == "Add a group");
    }

    [Fact]
    public void TheFilterIsCopiedNotChanged()
    {
        using var context = Context();
        var given = Rule("amount", Op.Is, "1");
        StilFilter? raised = null;
        var cut = Render(context, given, filter => raised = filter);

        cut.Find(".stil-filter-rule input").Change("2");

        Assert.Equal("1", given.Rules[0].Value);
        Assert.Equal("2", raised!.Rules[0].Value);
        Assert.NotSame(given, raised);

        // The parent sends the raised filter back: the builder keeps its rows.
        var field = cut.Find(".stil-filter-rule select").GetAttribute("blazor:elementreference");
        cut.Render(parameters => parameters.Add(component => component.Filter, raised));
        Assert.Equal(field, cut.Find(".stil-filter-rule select").GetAttribute("blazor:elementreference"));

        // A different filter from the parent replaces it.
        cut.Render(parameters => parameters.Add(component => component.Filter, Rule("seats", Op.IsNotEmpty)));
        Assert.Equal("Seats is not empty", Summary(cut));
    }

    [Fact]
    public void OneValueCarriesIntoOneOf()
    {
        using var context = Context();
        StilFilter? raised = null;
        var cut = Render(context, Rule("customer", Op.Is, "Acme"), filter => raised = filter);

        cut.FindAll(".stil-filter-rule select")[1].Change("IsNot");

        Assert.Equal((Op.IsNot, "Acme"), (raised!.Rules[0].Operator, raised.Rules[0].Value));
    }

    [Fact]
    public void IncompleteAndUnknownRulesAreNotInTheSummary()
    {
        using var context = Context();
        var filter = new StilFilter
        {
            Rules =
            [
                new() { Field = "amount", Operator = Op.GreaterThan },
                new() { Field = "gone", Operator = Op.Is, Value = "1" },
                new() { Field = "signed", Operator = Op.Is, Value = "true" },
            ],
        };
        var cut = Render(context, filter, _ => { });

        Assert.Equal("Signed is Yes", Summary(cut));
        Assert.Equal("Signed is Yes", cut.Instance.Summary);
        // The unknown field shows as one to choose.
        Assert.Equal("Choose a field…", cut.FindAll(".stil-filter-rule")[1].QuerySelector("option")!.TextContent);
    }

    [Fact]
    public void LabelAndSummaryCanBeChanged()
    {
        using var context = Context();
        var cut = context.Render<StilFilterBuilder<Deal>>(parameters => parameters
            .Add(component => component.Fields, Fields)
            .Add(component => component.Label, "Show deals where")
            .Add(component => component.ShowSummary, false));

        Assert.Equal("Show deals where", cut.Find("legend").TextContent.Trim());
        Assert.Empty(cut.FindAll(".stil-filter-summary"));
    }

    [Fact]
    public void SwedishTexts()
    {
        var culture = CultureInfo.CurrentUICulture;
        var formatting = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("sv-SE");
            using var context = Context();
            var cut = Render(context, Rule("amount", Op.AtLeast, "1500.5"), _ => { });

            Assert.Equal("Amount är minst 1500,5", Summary(cut));
            Assert.Contains(cut.FindAll("button"), button => button.TextContent.Trim() == "Lägg till ett villkor");
        }
        finally
        {
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.CurrentCulture = formatting;
        }
    }
}
