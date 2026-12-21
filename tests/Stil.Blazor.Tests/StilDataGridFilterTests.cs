using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;
using Stil.Blazor.Tests.TestComponents;
using Op = Stil.Blazor.Components.StilFilterOperator;

namespace Stil.Blazor.Tests;

/// <summary>The data grid's Filter and Sorts, the sort on several columns, and the builders in its toolbar.</summary>
public class StilDataGridFilterTests
{
    private static readonly string[] Customers = ["Fjällbacka Café", "Berglund Outdoor", "Norrsken AB", "Ek & Lind", "Solvik Bageri"];

    /// <summary>25 orders, 1001–1025. Status cycles Shipped, Cancelled, New; every other order is paid; order i is i × 100.</summary>
    private static List<GridOrder> Orders() =>
        Enumerable.Range(1, 25)
            .Select(i => new GridOrder(1000 + i, Customers[i % Customers.Length], (GridOrderStatus)(i % 3), i % 2 == 0, i * 100m))
            .ToList();

    private static BunitContext Context()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var context = new BunitContext();
        context.Services.AddStil();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        return context;
    }

    private static IRenderedComponent<FilterGridHost> Render(BunitContext context,
        Action<ComponentParameterCollectionBuilder<FilterGridHost>>? configure = null, bool withItems = true) =>
        context.Render<FilterGridHost>(parameters =>
        {
            if (withItems)
            {
                parameters.Add(host => host.Items, Orders());
            }

            configure?.Invoke(parameters);
        });

    private static StilFilter Where(StilFilterLogic logic, params StilFilterRule[] rules) => new() { Logic = logic, Rules = [.. rules] };

    private static StilFilterRule Rule(string field, Op op, string? value = null) => new() { Field = field, Operator = op, Value = value };

    private static IReadOnlyList<string> Column(IRenderedComponent<FilterGridHost> cut, int index) =>
        cut.FindAll("tbody tr").Select(row => row.QuerySelectorAll("td")[index].TextContent).ToList();

    // A select's options, without the empty "Choose a field…".
    private static IEnumerable<string> Choices(IElement select) =>
        select.QuerySelectorAll("option").Where(o => o.GetAttribute("value") is { Length: > 0 }).Select(o => o.TextContent);

    private static IElement Header(IRenderedComponent<FilterGridHost> cut, string key) => cut.Find($"th[data-stil-column={key}]");

    private static void Sort(IRenderedComponent<FilterGridHost> cut, string key, bool shift = false) =>
        Header(cut, key).QuerySelector("button")!.Click(new MouseEventArgs { ShiftKey = shift });

    [Fact]
    public void AClickSortsByOneColumnAndShiftAddsAnother()
    {
        using var context = Context();
        var cut = Render(context);

        Sort(cut, "Status");
        Sort(cut, "Amount", shift: true);
        Sort(cut, "Amount", shift: true);

        Assert.Equal([new StilSort("Status"), new StilSort("Amount", StilSortDirection.Descending)], cut.Instance.Sorts);
        // New orders first (3, 6 … 24), the largest first.
        Assert.Equal(["2400.00", "2100.00", "1800.00"], Column(cut, 4).Take(3));

        // Only the first step's column has aria-sort; each sorted column says its place in its button.
        Assert.Equal("ascending", Header(cut, "Status").GetAttribute("aria-sort"));
        Assert.Equal("none", Header(cut, "Amount").GetAttribute("aria-sort"));
        Assert.True(Header(cut, "Amount").HasAttribute("data-stil-sorted"));
        Assert.Equal("2", Header(cut, "Amount").QuerySelector(".stil-data-grid-sort-order")!.TextContent);
        Assert.Equal("sort 2, descending", Header(cut, "Amount").QuerySelector(".stil-visually-hidden")!.TextContent);
        Assert.Equal("sort 1, ascending", Header(cut, "Status").QuerySelector(".stil-visually-hidden")!.TextContent);
        Assert.False(Header(cut, "Customer").HasAttribute("data-stil-sorted"));

        // A third Shift and click takes the step out, and one step shows no places.
        Sort(cut, "Amount", shift: true);
        Assert.Equal([new StilSort("Status")], cut.Instance.Sorts);
        Assert.Empty(cut.FindAll(".stil-data-grid-sort-order"));

        // A click without Shift sorts by that column alone: ascending, descending, then unsorted.
        Sort(cut, "Customer");
        Assert.Equal([new StilSort("Customer")], cut.Instance.Sorts);
        Sort(cut, "Customer");
        Assert.Equal([new StilSort("Customer", StilSortDirection.Descending)], cut.Instance.Sorts);
        Sort(cut, "Customer");
        Assert.Empty(cut.Instance.Sorts!);
        Assert.Equal("1001", Column(cut, 0)[0]);
    }

    [Fact]
    public void BoundSortsWinOverInitialSort()
    {
        using var context = Context();
        var cut = Render(context, p => p
            .Add(host => host.InitialSort, StilSortDirection.Ascending)
            .Add(host => host.Sorts, [new StilSort("Status", StilSortDirection.Descending), new StilSort("Id", StilSortDirection.Descending)]));

        // Cancelled orders (2, 5 … 23) first, the newest first.
        Assert.Equal(["1023", "1020", "1017"], Column(cut, 0).Take(3));

        cut.Render(p => p.Add(host => host.Sorts, [new StilSort("Amount")]));
        Assert.Equal(["1001", "1002"], Column(cut, 0).Take(2));
    }

    [Fact]
    public void InitialSortIsReportedToBoundSorts()
    {
        using var context = Context();
        var cut = Render(context, p => p.Add(host => host.InitialSort, StilSortDirection.Descending));

        Assert.Equal([new StilSort("Id", StilSortDirection.Descending)], cut.Instance.Sorts);
        Assert.Equal("1025", Column(cut, 0)[0]);
        Assert.Equal("descending", Header(cut, "Id").GetAttribute("aria-sort"));
    }

    [Fact]
    public void TheFilterAppliesWithTheColumnFilters()
    {
        using var context = Context();
        // Cancelled (2, 5 … 23) or from 1020 on: 12 orders.
        var cut = Render(context, p => p
            .Add(host => host.Filterable, true)
            .Add(host => host.Filter, Where(StilFilterLogic.Or, Rule("Status", Op.Is, "Cancelled"), Rule("Id", Op.AtLeast, "1020"))));

        cut.WaitForAssertion(() => Assert.Equal(12, cut.FindAll("tbody tr").Count));

        // A row must match the column filters too: Fjällbacka Café has orders 5, 10, 15, 20 and 25.
        cut.Find(".stil-data-grid-filters input").Input("Fjäll");
        cut.WaitForAssertion(() => Assert.Equal(["1005", "1020", "1025"], Column(cut, 0)));
    }

    [Fact]
    public void AFilterOnAFieldTheGridDoesNotHaveIsReported()
    {
        using var context = Context();
        // Amount is Filterable="false", so it is not a field of the filter.
        var cut = Render(context, p => p.Add(host => host.Filter, Where(StilFilterLogic.And, Rule("Amount", Op.AtLeast, "2000"))));

        var error = Assert.Throws<StilFilterException>(() => cut.WaitForAssertion(() => Assert.Fail("Not shown"), TimeSpan.FromSeconds(1)));
        Assert.Equal("There is no field 'Amount' to filter on.", error.Message);
    }

    [Fact]
    public void AnItemsProviderGetsTheFilterAndTheSortFromTheFirstRequest()
    {
        using var context = Context();
        var requests = new List<StilDataGridRequest<GridOrder>>();
        var source = Orders();
        Task<StilDataGridResult<GridOrder>> Provide(StilDataGridRequest<GridOrder> request)
        {
            requests.Add(request);
            var query = request.ApplyFiltersAndSorting(source.AsQueryable());
            return Task.FromResult(new StilDataGridResult<GridOrder>(request.ApplyPaging(query).ToList(), query.Count()));
        }

        var cut = Render(context, p => p
            .Add(host => host.ItemsProvider, Provide)
            .Add(host => host.Filter, Where(StilFilterLogic.And, Rule("Status", Op.Is, "New")))
            .Add(host => host.Sorts, [new StilSort("Amount", StilSortDirection.Descending)]), withItems: false);

        cut.WaitForAssertion(() => Assert.Equal(["2400.00", "2100.00"], Column(cut, 4).Take(2)));
        Assert.Equal(8, cut.FindAll("tbody tr").Count);
        // No request went out before the columns, and so the filter's fields, were there.
        Assert.All(requests, request =>
        {
            Assert.NotNull(request.Filter);
            Assert.Equal("Amount", request.SortBy);
            Assert.Equal(StilSortDirection.Descending, request.SortDirection);
            Assert.Equal([new StilSort("Amount", StilSortDirection.Descending)], request.Sorts);
        });
    }

    [Fact]
    public void AFilterAndASortOnTheColumnsLoadTheItems()
    {
        using var context = Context();
        // New (3, 6 … 24), the largest first: both name columns, which register after the first render.
        var cut = Render(context, p => p
            .Add(host => host.Filter, Where(StilFilterLogic.And, Rule("Status", Op.Is, "New")))
            .Add(host => host.Sorts, [new StilSort("Amount", StilSortDirection.Descending)]));

        cut.WaitForAssertion(() => Assert.Equal(["1024", "1021", "1018"], Column(cut, 0).Take(3)));
        Assert.Equal(8, cut.FindAll("tbody tr").Count);
    }

    [Fact]
    public void FilterFieldsCanBeOtherThanTheColumns()
    {
        using var context = Context();
        var cut = Render(context, p => p
            .Add(host => host.FilterFields, [StilFilterField<GridOrder>.For("cents", "Cents", o => o.Amount * 100)])
            .Add(host => host.Filter, Where(StilFilterLogic.And, Rule("cents", Op.AtLeast, "230000")))
            .Add(host => host.Sorts, [new StilSort("cents", StilSortDirection.Descending)]));

        Assert.Equal(["1025", "1024", "1023"], Column(cut, 0));
    }

    [Fact]
    public void TheToolbarOpensTheBuildersOnTheColumns()
    {
        using var context = Context();
        var cut = Render(context);

        var button = cut.Find(".stil-data-grid-filter");
        Assert.Equal("Filter and sort", button.TextContent.Trim());
        Assert.Equal("dialog", button.GetAttribute("aria-haspopup"));
        button.Click();
        Assert.Equal("Filter and sort", cut.Find(".stil-data-grid-builders .stil-dialog-title").TextContent);

        // The filter offers the columns bound to a property, but not Amount (Filterable="false");
        // the sort offers the sortable ones, but not Paid.
        cut.FindAll(".stil-data-grid-builders button").First(b => b.TextContent.Trim() == "Add a rule").Click();
        var field = cut.Find(".stil-filter-rule select");
        Assert.Equal(["Order", "Customer", "Status", "Paid"], Choices(field));
        cut.FindAll(".stil-data-grid-builders button").First(b => b.TextContent.Trim() == "Add a sort").Click();
        Assert.Equal(["Order", "Customer", "Status", "Amount"], Choices(cut.Find(".stil-sort-builder select")));

        // A rule in the builder filters the rows at once, and the button counts it.
        cut.Find(".stil-filter-rule select").Change("Status");
        cut.FindAll(".stil-filter-rule select")[2].Change("Cancelled");
        Assert.Equal(8, cut.FindAll("tbody tr").Count);
        Assert.Equal("Status is Cancelled", cut.Find(".stil-filter-summary").TextContent.Trim());
        Assert.NotNull(cut.Instance.Filter);
        Assert.Equal("1", cut.Find(".stil-data-grid-filter .stil-badge").TextContent);
        Assert.Equal("1 rules in use", cut.Find(".stil-data-grid-filter .stil-visually-hidden").TextContent);

        // Clearing takes away the filter and the sort.
        cut.FindAll(".stil-data-grid-builders button").First(b => b.TextContent.Trim() == "Clear filter and sort").Click();
        Assert.Null(cut.Instance.Filter);
        Assert.Empty(cut.Instance.Sorts!);
        Assert.Equal(25, cut.FindAll("tbody tr").Count);
        Assert.Empty(cut.FindAll(".stil-data-grid-filter .stil-badge"));
    }

    [Fact]
    public void TheLayoutKeepsTheSortAndTheFilter()
    {
        using var context = Context();
        var cut = Render(context);
        Sort(cut, "Status");
        Sort(cut, "Amount", shift: true);

        var layout = cut.Instance.Layout!;
        Assert.Equal("Status", layout.SortBy);
        Assert.Equal(StilSortDirection.Ascending, layout.SortDirection);
        Assert.Equal([new StilSort("Status"), new StilSort("Amount")], layout.Sorts);
        Assert.Null(layout.Filter);

        // A saved layout restores both, and reports them to the bound Filter and Sorts.
        using var other = Context();
        var filter = Where(StilFilterLogic.And, Rule("Status", Op.Is, "New"));
        var restored = Render(other, p => p.Add(host => host.Layout, new StilDataGridLayout(layout.Order, layout.Widths, layout.Hidden)
        {
            Sorts = [new StilSort("Amount", StilSortDirection.Descending)],
            Filter = filter,
        }));

        restored.WaitForAssertion(() => Assert.Equal(["2400.00", "2100.00"], Column(restored, 4).Take(2)));
        Assert.Equal(8, restored.FindAll("tbody tr").Count);
        Assert.Same(filter, restored.Instance.Filter);
        Assert.Equal([new StilSort("Amount", StilSortDirection.Descending)], restored.Instance.Sorts);
    }
}
