using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilSortBuilderTests
{
    public sealed record Deal(string Customer, decimal Amount, DateOnly Closed, bool Signed);

    private static readonly StilFilterField<Deal>[] Fields =
    [
        StilFilterField<Deal>.For("customer", "Customer", deal => deal.Customer),
        StilFilterField<Deal>.For("amount", "Amount", deal => deal.Amount),
        StilFilterField<Deal>.For("closed", "Closed", deal => deal.Closed),
        StilFilterField<Deal>.For("signed", "Signed", deal => deal.Signed),
    ];

    private static BunitContext Context()
    {
        var context = new BunitContext();
        context.Services.AddStil();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    private static IRenderedComponent<StilSortBuilder<Deal>> Render(BunitContext context, IReadOnlyList<StilSort>? sorts,
        Action<IReadOnlyList<StilSort>> changed) =>
        context.Render<StilSortBuilder<Deal>>(parameters => parameters
            .Add(component => component.Fields, Fields)
            .Add(component => component.Sorts, sorts)
            .Add(component => component.SortsChanged, changed));

    private static IReadOnlyList<IElement> Rows(IRenderedComponent<StilSortBuilder<Deal>> cut) => cut.FindAll(".stil-sort-list > li");

    private static IElement ButtonIn(IElement row, string label) =>
        row.QuerySelectorAll("button").Single(button => button.GetAttribute("aria-label") == label);

    private static string? Focused(BunitContext context) =>
        context.JSInterop.Invocations.LastOrDefault(invocation => invocation.Identifier.EndsWith("focus", StringComparison.Ordinal))
            .Arguments is [ElementReference element, ..] ? element.Id : null;

    private static string Status(IRenderedComponent<StilSortBuilder<Deal>> cut) => cut.Find("[role=status]").TextContent;

    [Fact]
    public void EmptyIsAFieldsetThatSaysSo()
    {
        using var context = Context();
        var cut = Render(context, null, _ => { });

        Assert.Equal("Sort", cut.Find("fieldset.stil-sort-builder > legend").TextContent.Trim());
        Assert.Equal("Not sorted.", cut.Find(".stil-filter-summary").TextContent.Trim());
        Assert.Empty(Rows(cut));
    }

    [Fact]
    public void RowsHaveWordsForTheirType()
    {
        using var context = Context();
        var cut = Render(context,
            [new("customer"), new("amount", StilSortDirection.Descending), new("closed"), new("signed")], _ => { });

        var rows = Rows(cut);
        Assert.Equal(["Sort by", "then by", "then by", "then by"], rows.Select(row => row.QuerySelector("label")!.TextContent.Trim()));
        Assert.Equal(rows[0].QuerySelector("select")!.Id, rows[0].QuerySelector("label")!.GetAttribute("for"));
        string[] Directions(int row) => [.. rows[row].QuerySelectorAll("select")[1].QuerySelectorAll("option").Select(option => option.TextContent)];
        Assert.Equal(["A to Z", "Z to A"], Directions(0));
        Assert.Equal(["Smallest first", "Largest first"], Directions(1));
        Assert.Equal(["Oldest first", "Newest first"], Directions(2));
        Assert.Equal(["Ascending", "Descending"], Directions(3));
        Assert.Equal("Descending", rows[1].QuerySelectorAll("select")[1].GetAttribute("value"));
        Assert.Equal("Order of Amount", rows[1].QuerySelectorAll("select")[1].GetAttribute("aria-label"));
    }

    [Fact]
    public void EachFieldIsUsedOnce()
    {
        using var context = Context();
        var cut = Render(context, [new("customer"), new("amount")], _ => { });

        Assert.Equal(["customer", "closed", "signed"], Rows(cut)[0].QuerySelector("select")!.QuerySelectorAll("option").Select(o => o.GetAttribute("value")));
        Assert.Equal(["amount", "closed", "signed"], Rows(cut)[1].QuerySelector("select")!.QuerySelectorAll("option").Select(o => o.GetAttribute("value")));
    }

    [Fact]
    public void AddingUsesTheNextFreeFieldAndFocusesIt()
    {
        using var context = Context();
        IReadOnlyList<StilSort>? raised = null;
        var cut = Render(context, [new("customer")], sorts => raised = sorts);

        cut.Find("button.stil-btn-outline").Click();

        Assert.Equal([new StilSort("customer"), new StilSort("amount")], raised);
        Assert.Equal(Rows(cut)[1].QuerySelector("select")!.GetAttribute("blazor:elementreference"), Focused(context));
        Assert.Equal("Sort by Amount added", Status(cut));
    }

    [Fact]
    public void AddingStopsWhenEveryFieldIsUsed()
    {
        using var context = Context();
        var cut = Render(context, [new("customer"), new("amount"), new("closed"), new("signed")], _ => { });

        Assert.True(cut.Find("button.stil-btn-outline").HasAttribute("disabled"));
    }

    [Fact]
    public void ChangingFieldAndDirection()
    {
        using var context = Context();
        IReadOnlyList<StilSort>? raised = null;
        var cut = Render(context, [new("customer"), new("amount")], sorts => raised = sorts);

        Rows(cut)[1].QuerySelector("select")!.Change("closed");
        Rows(cut)[1].QuerySelectorAll("select")[1].Change("Descending");

        Assert.Equal([new StilSort("customer"), new StilSort("closed", StilSortDirection.Descending)], raised);
        Assert.Equal("Newest first", Rows(cut)[1].QuerySelectorAll("select")[1].QuerySelectorAll("option")[1].TextContent);
    }

    [Fact]
    public void MovingWithButtonsKeepsTheFocus()
    {
        using var context = Context();
        IReadOnlyList<StilSort>? raised = null;
        var cut = Render(context, [new("customer"), new("amount"), new("closed")], sorts => raised = sorts);

        var rows = Rows(cut);
        Assert.True(ButtonIn(rows[0], "Move Customer up").HasAttribute("disabled"));
        Assert.True(ButtonIn(rows[2], "Move Closed down").HasAttribute("disabled"));
        var down = ButtonIn(rows[0], "Move Customer down").GetAttribute("blazor:elementreference");
        var up = ButtonIn(rows[0], "Move Customer up").GetAttribute("blazor:elementreference");

        ButtonIn(rows[0], "Move Customer down").Click();
        Assert.Equal(["amount", "customer", "closed"], raised!.Select(sort => sort.Field));
        Assert.Equal("Customer moved to place 2 of 3", Status(cut));
        Assert.Equal(down, Focused(context));
        Assert.Equal(["Sort by", "then by", "then by"], Rows(cut).Select(row => row.QuerySelector("label")!.TextContent.Trim()));

        // At the last place the down button is disabled, so the focus goes to the up button.
        ButtonIn(Rows(cut)[1], "Move Customer down").Click();
        Assert.Equal(["amount", "closed", "customer"], raised!.Select(sort => sort.Field));
        Assert.Equal(up, Focused(context));

        ButtonIn(Rows(cut)[2], "Move Customer up").Click();
        Assert.Equal(["amount", "customer", "closed"], raised!.Select(sort => sort.Field));
        Assert.Equal(up, Focused(context));
    }

    [Fact]
    public void RemovingFocusesTheNextRowOrTheAddButton()
    {
        using var context = Context();
        IReadOnlyList<StilSort>? raised = null;
        var cut = Render(context, [new("customer"), new("amount")], sorts => raised = sorts);
        var next = Rows(cut)[1].QuerySelector("select")!.GetAttribute("blazor:elementreference");
        var add = cut.Find("button.stil-btn-outline").GetAttribute("blazor:elementreference");

        ButtonIn(Rows(cut)[0], "Remove the sort by Customer").Click();
        Assert.Equal([new StilSort("amount")], raised);
        Assert.Equal("Sort by Customer removed", Status(cut));
        Assert.Equal(next, Focused(context));

        ButtonIn(Rows(cut)[0], "Remove the sort by Amount").Click();
        Assert.Empty(raised!);
        Assert.Equal(add, Focused(context));
        Assert.Equal("Not sorted.", cut.Find(".stil-filter-summary").TextContent.Trim());
    }

    [Fact]
    public void RepeatedAndUnsortedEntriesAreLeftOut()
    {
        using var context = Context();
        var cut = Render(context,
            [new("amount"), new("customer", StilSortDirection.None), new("amount", StilSortDirection.Descending), new("")], _ => { });

        Assert.Single(Rows(cut));
    }

    [Fact]
    public void TheParentsListIsNotChanged()
    {
        using var context = Context();
        List<StilSort> given = [new("customer"), new("amount")];
        IReadOnlyList<StilSort>? raised = null;
        var cut = Render(context, given, sorts => raised = sorts);

        ButtonIn(Rows(cut)[0], "Move Customer down").Click();

        Assert.Equal("customer", given[0].Field);
        Assert.NotSame(given, raised);
    }

    [Fact]
    public void LabelCanBeChanged()
    {
        using var context = Context();
        var cut = context.Render<StilSortBuilder<Deal>>(parameters => parameters
            .Add(component => component.Fields, Fields)
            .Add(component => component.Label, "Order deals"));

        Assert.Equal("Order deals", cut.Find("legend").TextContent.Trim());
    }
}
