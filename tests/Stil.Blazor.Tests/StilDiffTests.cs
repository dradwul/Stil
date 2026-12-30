using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilDiffTests
{
    private const string Before = "Trip to Ven\nWe leave on Friday.\nBring lunch.";
    private const string After = "Trip to Ven\nWe leave on Saturday.\nBring lunch.\nBring a towel.";

    private static string[] Rows(IRenderedComponent<StilDiff> cut) =>
        [.. cut.FindAll("tbody:not(.stil-diff-fold) tr").Select(row => string.Join("|", row.Children.Select(cell => cell.TextContent)))];

    [Fact]
    public void SideBySideShowsBothVersionsWithTheirLineNumbers()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilDiff>(parameters => parameters
            .Add(component => component.Before, Before)
            .Add(component => component.After, After));

        Assert.Contains("stil-diff-split", cut.Find(".stil-diff").ClassList);
        Assert.Equal(["Before", "After"], cut.FindAll("th").Select(th => th.TextContent));
        Assert.Equal("Changes", cut.Find("table").GetAttribute("aria-label"));
        Assert.Equal(
            ["1|Trip to Ven|1|Trip to Ven", "2|We leave on Friday.|2|We leave on Saturday.", "3|Bring lunch.|3|Bring lunch.", "||4|Bring a towel."],
            Rows(cut));
        Assert.Equal("Friday", cut.Find("td.stil-diff-removed del").TextContent);
        Assert.Equal("Saturday", cut.Find("td.stil-diff-added ins").TextContent);
        // The added line has an empty place beside it.
        Assert.Equal(2, cut.FindAll("tr:last-child .stil-diff-blank").Count);
    }

    [Fact]
    public void InlineShowsTheRemovedLinesOfAChangeBeforeTheAdded()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilDiff>(parameters => parameters
            .Add(component => component.Before, "a\nprice 10 euro\nweight 5 kilo\nb")
            .Add(component => component.After, "a\nprice 12 euro\nweight 6 kilo\nb")
            .Add(component => component.View, StilDiffView.Inline)
            .Add(component => component.BeforeLabel, "Version 1")
            .Add(component => component.AfterLabel, "Version 2"));

        Assert.DoesNotContain("stil-diff-split", cut.Find(".stil-diff").ClassList);
        Assert.Equal("Version 1 → Version 2", cut.Find("th").TextContent);
        Assert.Equal("3", cut.Find("th").GetAttribute("colspan"));
        Assert.Equal(["1|1|a", "2||price 10 euro", "3||weight 5 kilo", "|2|price 12 euro", "|3|weight 6 kilo", "4|4|b"], Rows(cut));
    }

    [Theory]
    [InlineData(StilDiffView.SideBySide, 2)]
    [InlineData(StilDiffView.Inline, 1)]
    public void WithoutLineNumbersOnlyTheTextIsLeft(StilDiffView view, int cells)
    {
        using var context = new BunitContext();

        var cut = context.Render<StilDiff>(parameters => parameters
            .Add(component => component.Before, Before)
            .Add(component => component.After, After)
            .Add(component => component.View, view)
            .Add(component => component.ShowLineNumbers, false));

        Assert.Empty(cut.FindAll(".stil-diff-number"));
        Assert.All(cut.FindAll("tbody tr"), row => Assert.Equal(cells, row.Children.Length));
        Assert.All(cut.FindAll("th"), th => Assert.Equal("1", th.GetAttribute("colspan")));
    }

    [Fact]
    public void FoldedLinesAreInThePageBehindADetailsElement()
    {
        using var context = new BunitContext();
        var lines = Enumerable.Range(1, 30).Select(i => $"Line {i}").ToArray();
        var before = string.Join('\n', lines);
        lines[14] = "Line fifteen";

        var cut = context.Render<StilDiff>(parameters => parameters
            .Add(component => component.Before, before)
            .Add(component => component.After, string.Join('\n', lines)));

        Assert.Equal(["11 unchanged lines", "12 unchanged lines"], cut.FindAll(".stil-diff-fold summary").Select(s => s.TextContent));
        Assert.Equal([11, 12], cut.FindAll(".stil-diff-folded").Select(body => body.Children.Length));
        // The CSS shows the rows right after the fold that is open.
        Assert.All(cut.FindAll(".stil-diff-fold"), fold => Assert.Contains("stil-diff-folded", fold.NextElementSibling!.ClassList));
        Assert.All(cut.FindAll(".stil-diff-fold td"), td => Assert.Equal("4", td.GetAttribute("colspan")));

        cut.Render(parameters => parameters.Add(component => component.ContextLines, null));
        Assert.Empty(cut.FindAll(".stil-diff-fold"));
        Assert.Equal(30, Rows(cut).Length);
    }

    [Fact]
    public void WhiteSpaceAndMarkupInTheTextAreShownAsTheyAre()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilDiff>(parameters => parameters
            .Add(component => component.Before, "    <b>one</b>")
            .Add(component => component.After, "    <b>two</b>")
            .Add(component => component.ShowLineNumbers, false));

        Assert.Equal(["    <b>one</b>|    <b>two</b>"], Rows(cut));
        Assert.Empty(cut.FindAll("b"));
    }

    [Fact]
    public void TheSameTextHasNoTable()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilDiff>(parameters => parameters
            .Add(component => component.Before, "a\r\nb")
            .Add(component => component.After, "a\nb"));

        Assert.Equal("Nothing has changed.", cut.Find(".stil-diff-empty").TextContent);
        Assert.Empty(cut.FindAll("table"));

        cut.Render(parameters => parameters.Add(component => component.After, "a\nc"));
        Assert.Empty(cut.FindAll(".stil-diff-empty"));
        Assert.Equal(["1|a|1|a", "2|b|2|c"], Rows(cut));
    }

    [Theory]
    [InlineData("sv", "Före", "Efter", "Ändringar", "3 oförändrade rader")]
    [InlineData("nb", "Før", "Etter", "Endringer", "3 uendrede linjer")]
    [InlineData("da", "Før", "Efter", "Ændringer", "3 uændrede linjer")]
    [InlineData("fi", "Ennen", "Jälkeen", "Muutokset", "3 muuttumatonta riviä")]
    public void TheTextsFollowTheLanguage(string culture, string before, string after, string label, string unchanged)
    {
        var was = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using var context = new BunitContext();
            var cut = context.Render<StilDiff>(parameters => parameters
                .Add(component => component.Before, "1\n2\n3\n4")
                .Add(component => component.After, "1\n2\n3\n5")
                .Add(component => component.ContextLines, 0));

            Assert.Equal([before, after], cut.FindAll("th").Select(th => th.TextContent));
            Assert.Equal(label, cut.Find("table").GetAttribute("aria-label"));
            Assert.Equal(unchanged, cut.Find("summary").TextContent);
        }
        finally
        {
            CultureInfo.CurrentUICulture = was;
        }
    }
}
