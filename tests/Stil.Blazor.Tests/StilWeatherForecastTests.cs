using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilWeatherForecastTests
{
    private static readonly CultureInfo English = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Swedish = CultureInfo.GetCultureInfo("sv-SE");

    // A Monday morning.
    private static readonly DateTime Monday = new(2027, 1, 11, 10, 30, 0);

    private static IRenderedComponent<StilWeatherForecast> Render(
        BunitContext context, IEnumerable<StilForecastItem> items, Action<ComponentParameterCollectionBuilder<StilWeatherForecast>>? more = null,
        DateTime? now = null, CultureInfo? culture = null)
    {
        context.Services.AddStil();
        return context.Render<StilWeatherForecast>(p =>
        {
            p.Add(c => c.Items, items).Add(c => c.Now, now ?? Monday).Add(c => c.Culture, culture ?? English);
            more?.Invoke(p);
        });
    }

    // A time as the culture writes it: on Linux, en-US puts a narrow no-break space before AM and PM.
    private static string Time(int hour) => new DateTime(2027, 1, 11, hour, 0, 0).ToString("t", English);

    private static string PathOf(string icon) => System.Text.RegularExpressions.Regex.Match(StilIcons.BuiltIn[icon], "d='([^']*)'").Groups[1].Value;

    private static StilForecastItem Day(int day, StilWeatherCondition condition, double high) =>
        new(new DateTime(2027, 1, day), condition, high);

    [Fact]
    public void DaysAreNamedAndTodayIsCurrent()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Clear, 2), Day(12, StilWeatherCondition.Rain, 4), Day(13, StilWeatherCondition.Snow, -1)]);

        var items = cut.FindAll("li.stil-forecast-item");
        Assert.Equal(["Today", "Tue", "Wed"], items.Select(item => item.QuerySelector(".stil-forecast-time")!.TextContent));
        Assert.Equal("date", items[0].GetAttribute("aria-current"));
        Assert.Null(items[1].GetAttribute("aria-current"));
        Assert.Equal("Tuesday: Rain, 4 degrees", items[1].QuerySelector(".stil-visually-hidden")!.TextContent);
        Assert.Equal("Wednesday: Snow, -1 degree", items[2].QuerySelector(".stil-visually-hidden")!.TextContent);
        Assert.Equal(PathOf(StilIcons.Snow), items[2].QuerySelector("svg.stil-icon path")!.GetAttribute("d"));
    }

    [Fact]
    public void AnItemShowsItsRangeRainAndWindAndSaysThemInOneText()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Rain, 4.2) with { Low = -2.4, Rain = 0.44, Wind = 4.6 }]);

        var item = cut.Find("li.stil-forecast-item");
        Assert.Equal("\u22122° / 4°", item.QuerySelector(".stil-forecast-temp")!.TextContent);
        Assert.Equal("\u22122°", item.QuerySelector(".stil-weather-low")!.TextContent);
        Assert.Equal("0.4\u00a0mm", item.QuerySelector(".stil-forecast-rain")!.TextContent);
        Assert.Equal("5\u00a0m/s", item.QuerySelector(".stil-forecast-wind")!.TextContent);
        Assert.All(item.QuerySelectorAll(".stil-forecast-time, .stil-forecast-temp, .stil-forecast-rain, .stil-forecast-wind, svg.stil-icon"),
            part => Assert.Equal("true", part.GetAttribute("aria-hidden")));
        Assert.Equal(
            "Today: Rain, -2 to 4 degrees, 0.4 millimeters of precipitation, wind 5 meters per second",
            item.QuerySelector(".stil-visually-hidden")!.TextContent);
    }

    [Fact]
    public void HoursShowTheTimeAndTheDayWhenANewDayStarts()
    {
        using var context = new BunitContext();
        var evening = new DateTime(2027, 1, 11, 22, 0, 0);

        var cut = Render(
            context,
            [new(evening, StilWeatherCondition.Clear, -3) { Night = true }, new(evening.AddHours(1), StilWeatherCondition.Cloudy, -3), new(evening.AddHours(2), StilWeatherCondition.Snow, -4)],
            p => p.Add(c => c.Hourly, true),
            now: evening.AddMinutes(20));

        var items = cut.FindAll("li.stil-forecast-item");
        Assert.Equal([Time(22), Time(23), "Tue " + Time(0)], items.Select(item => item.QuerySelector(".stil-forecast-time")!.TextContent));
        Assert.Equal("time", items[0].GetAttribute("aria-current"));
        Assert.Equal("Tue ", items[2].QuerySelector(".stil-forecast-day")!.TextContent);
        Assert.Null(items[1].QuerySelector(".stil-forecast-day"));
        Assert.Null(items[1].GetAttribute("aria-current"));
        Assert.Equal(PathOf(StilIcons.Moon), items[0].QuerySelector("svg.stil-icon path")!.GetAttribute("d"));
        Assert.Equal($"Tuesday {Time(0)}: Snow, -4 degrees", items[2].QuerySelector(".stil-visually-hidden")!.TextContent);
    }

    [Fact]
    public void AnHourOfAnotherDayFirstHasItsDay()
    {
        using var context = new BunitContext();

        var cut = Render(
            context,
            [new(new DateTime(2027, 1, 12, 8, 0, 0), StilWeatherCondition.Rain, 3), new(new DateTime(2027, 1, 12, 9, 0, 0), StilWeatherCondition.Rain, 4)],
            p => p.Add(c => c.Hourly, true));

        Assert.Equal(["Tue " + Time(8), Time(9)], cut.FindAll(".stil-forecast-time").Select(time => time.TextContent));
        Assert.Empty(cut.FindAll("[aria-current]"));
    }

    [Fact]
    public void NightShowsTheMoon()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.PartlyCloudy, 1) with { Night = true }]);

        Assert.Equal(PathOf(StilIcons.CloudMoon), cut.Find("svg.stil-icon path").GetAttribute("d"));
    }

    [Fact]
    public void TheRowIsARegionThatScrollsWithTheKeyboard()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Clear, 2)], p => p.AddUnmatched("class", "stil-mb-4"));

        Assert.Equal(["stil-forecast", "stil-mb-4"], cut.Find("div.stil-forecast").ClassList);
        var region = cut.Find(".stil-forecast-scroll");
        Assert.Equal("region", region.GetAttribute("role"));
        Assert.Equal("0", region.GetAttribute("tabindex"));
        Assert.Equal("Weather forecast", region.GetAttribute("aria-label"));
        Assert.Null(cut.Find("ul.stil-forecast-items").GetAttribute("aria-label"));
    }

    [Fact]
    public void TheListIsALabelledList()
    {
        using var context = new BunitContext();

        var cut = Render(
            context,
            [Day(11, StilWeatherCondition.Clear, 2)],
            p => p.Add(c => c.Layout, StilForecastLayout.List).Add(c => c.Label, "The week at school"));

        Assert.Equal(["stil-forecast", "stil-forecast-list"], cut.Find("div.stil-forecast").ClassList);
        Assert.Empty(cut.FindAll(".stil-forecast-scroll"));
        Assert.Equal("The week at school", cut.Find("ul.stil-forecast-items").GetAttribute("aria-label"));
    }

    [Fact]
    public void NoPrecipitationIsShownButNotSaid()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Clear, 2) with { Rain = 0.02, Wind = 1 }]);

        Assert.Equal("0\u00a0mm", cut.Find(".stil-forecast-rain").TextContent);
        Assert.Equal("Today: Clear, 2 degrees, wind 1 meter per second", cut.Find(".stil-visually-hidden").TextContent);
    }

    [Fact]
    public void MissingValuesKeepTheColumnsAndValuesNoItemHasAreLeftOut()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Rain, 4) with { Rain = 3 }, new(new DateTime(2027, 1, 12), null, 5)]);

        var items = cut.FindAll("li.stil-forecast-item");
        Assert.Equal("", items[1].QuerySelector(".stil-forecast-rain")!.TextContent);
        Assert.NotNull(items[1].QuerySelector(".stil-forecast-no-icon"));
        Assert.Empty(cut.FindAll(".stil-forecast-wind"));
        Assert.Equal("Tuesday: 5 degrees", items[1].QuerySelector(".stil-visually-hidden")!.TextContent);
    }

    [Fact]
    public void NoItemsShowNothing()
    {
        using var context = new BunitContext();

        var cut = Render(context, [], p => p.Add(c => c.Source, "SMHI"));

        Assert.Empty(cut.Markup.Trim());
    }

    [Fact]
    public void TheSourceIsNamedAndLinked()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Clear, 2)], p => p.Add(c => c.Source, "SMHI").Add(c => c.SourceUrl, "https://www.smhi.se/"));

        var source = cut.Find("p.stil-forecast-source");
        Assert.Equal("Source: SMHI", source.TextContent.Trim());
        Assert.Equal("https://www.smhi.se/", source.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public void TheSourcesTextCanBeChanged()
    {
        using var context = new BunitContext();

        var cut = Render(context, [Day(11, StilWeatherCondition.Clear, 2)], p => p.Add(c => c.Source, "MET Norway").Add(c => c.SourceFormat, "Data from {0}."));

        var source = cut.Find("p.stil-forecast-source");
        Assert.Equal("Data from MET Norway.", source.TextContent.Trim());
        Assert.Null(source.QuerySelector("a"));
    }

    [Fact]
    public void AnItemsLabelReplacesTheConditionsNameAndFahrenheitIsSaid()
    {
        using var context = new BunitContext();

        var cut = Render(
            context,
            [Day(12, StilWeatherCondition.Rain, 41) with { Label = "Light rain" }],
            p => p.Add(c => c.Unit, StilTemperatureUnit.Fahrenheit).Add(c => c.TodayText, "Now"));

        Assert.Equal("Tuesday: Light rain, 41 degrees Fahrenheit", cut.Find(".stil-visually-hidden").TextContent);
        Assert.Equal("41°", cut.Find(".stil-forecast-temp").TextContent);
    }

    [Fact]
    public void TheTextsAndNumbersFollowTheCulture()
    {
        using var context = new BunitContext();

        var cut = Render(
            context,
            [Day(11, StilWeatherCondition.Rain, 4) with { Rain = 0.44, Wind = 5 }, Day(12, StilWeatherCondition.Sleet, 1)],
            p => p.Add(c => c.Source, "SMHI"),
            culture: Swedish);

        Assert.Equal("Väderprognos", cut.Find(".stil-forecast-scroll").GetAttribute("aria-label"));
        var items = cut.FindAll("li.stil-forecast-item");
        Assert.Equal(["I dag", "Tis"], items.Select(item => item.QuerySelector(".stil-forecast-time")!.TextContent));
        Assert.Equal("0,4\u00a0mm", items[0].QuerySelector(".stil-forecast-rain")!.TextContent);
        Assert.Equal("I dag: Regn, 4 grader, 0,4 millimeter nederbörd, vind 5 meter per sekund", items[0].QuerySelector(".stil-visually-hidden")!.TextContent);
        Assert.Equal("Tisdag: Snöblandat regn, 1 grad", items[1].QuerySelector(".stil-visually-hidden")!.TextContent);
        Assert.Equal("Källa: SMHI", cut.Find(".stil-forecast-source").TextContent.Trim());
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("nb-NO")]
    [InlineData("da-DK")]
    [InlineData("fi-FI")]
    public void EveryLanguageHasTheForecastsTexts(string language)
    {
        using var context = new BunitContext();

        var cut = Render(
            context,
            [Day(11, StilWeatherCondition.Rain, 4) with { Rain = 1, Wind = 3 }],
            p => p.Add(c => c.Source, "SMHI"),
            culture: CultureInfo.GetCultureInfo(language));

        var texts = new[]
        {
            cut.Find(".stil-forecast-scroll").GetAttribute("aria-label")!,
            cut.Find(".stil-visually-hidden").TextContent,
            cut.Find(".stil-forecast-source").TextContent,
        };
        Assert.DoesNotContain(texts, text => text.Contains("Weather.", StringComparison.Ordinal) || text.Contains("{0}", StringComparison.Ordinal));
    }
}
