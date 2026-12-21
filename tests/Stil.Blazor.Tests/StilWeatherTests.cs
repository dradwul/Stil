using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilWeatherTests
{
    private static IRenderedComponent<StilWeather> Render(BunitContext context, Action<ComponentParameterCollectionBuilder<StilWeather>> parameters)
    {
        context.Services.AddStil();
        return context.Render(parameters);
    }

    private static string PathOf(string icon) => System.Text.RegularExpressions.Regex.Match(StilIcons.BuiltIn[icon], "d='([^']*)'").Groups[1].Value;

    [Fact]
    public void ShowsTheIconAndTheTemperatureAndSaysThemInOneText()
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p
            .Add(c => c.Condition, StilWeatherCondition.Rain)
            .Add(c => c.Temperature, 4.4)
            .AddUnmatched("class", "stil-fs-sm"));

        var weather = cut.Find("span.stil-weather");
        Assert.Equal(["stil-weather", "stil-fs-sm"], weather.ClassList);
        var icon = weather.QuerySelector("svg.stil-icon")!;
        Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        Assert.Equal(PathOf(StilIcons.Rain), icon.QuerySelector("path")!.GetAttribute("d"));
        var temperature = cut.Find(".stil-weather-temp");
        Assert.Equal("4\u00a0°C", temperature.TextContent);
        Assert.Equal("true", temperature.GetAttribute("aria-hidden"));
        Assert.Equal("Rain, 4 degrees", cut.Find(".stil-visually-hidden").TextContent);
        Assert.Empty(cut.FindAll(".stil-weather-time"));
    }

    [Theory]
    [InlineData(-2.5, "\u22123")]
    [InlineData(-0.4, "0")]
    [InlineData(0.5, "1")]
    [InlineData(21.49, "21")]
    public void TemperaturesAreWholeDegreesWithARealMinusSign(double value, string shown)
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p.Add(c => c.Temperature, value));

        Assert.Equal(shown + "\u00a0°C", cut.Find(".stil-weather-temp").TextContent);
    }

    [Fact]
    public void ATimeAndARangeComeFirstAndAreRead()
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p
            .Add(c => c.Time, "08")
            .Add(c => c.Condition, StilWeatherCondition.Cloudy)
            .Add(c => c.Low, -2)
            .Add(c => c.Temperature, 4));

        Assert.Equal("08", cut.Find(".stil-weather-time").TextContent);
        Assert.Equal("true", cut.Find(".stil-weather-time").GetAttribute("aria-hidden"));
        Assert.Equal("\u22122 / 4\u00a0°C", cut.Find(".stil-weather-temp").TextContent);
        Assert.Equal("\u22122", cut.Find(".stil-weather-low").TextContent);
        Assert.Equal("08: Cloudy, -2 to 4 degrees", cut.Find(".stil-visually-hidden").TextContent);
    }

    [Theory]
    [InlineData(1.2, "1 degree")]
    [InlineData(-0.6, "-1 degree")]
    [InlineData(0, "0 degrees")]
    public void OneDegreeIsSaidInTheSingular(double value, string said)
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p.Add(c => c.Temperature, value));

        Assert.Equal(said, cut.Find(".stil-visually-hidden").TextContent);
    }

    [Fact]
    public void CompactShowsOnlyTheDegreeSign()
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p
            .Add(c => c.Low, -2)
            .Add(c => c.Temperature, 4)
            .Add(c => c.Compact, true));

        Assert.Equal("\u22122° / 4°", cut.Find(".stil-weather-temp").TextContent);
        Assert.Equal("-2 to 4 degrees", cut.Find(".stil-visually-hidden").TextContent);
    }

    [Fact]
    public void FahrenheitIsShownAndSaid()
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p
            .Add(c => c.Temperature, 39.6)
            .Add(c => c.Unit, StilTemperatureUnit.Fahrenheit));

        Assert.Equal("40\u00a0°F", cut.Find(".stil-weather-temp").TextContent);
        Assert.Equal("40 degrees Fahrenheit", cut.Find(".stil-visually-hidden").TextContent);
    }

    [Theory]
    [InlineData(StilWeatherCondition.Clear, false, StilIcons.Sun)]
    [InlineData(StilWeatherCondition.Clear, true, StilIcons.Moon)]
    [InlineData(StilWeatherCondition.PartlyCloudy, false, StilIcons.CloudSun)]
    [InlineData(StilWeatherCondition.PartlyCloudy, true, StilIcons.CloudMoon)]
    [InlineData(StilWeatherCondition.Cloudy, true, StilIcons.Cloud)]
    [InlineData(StilWeatherCondition.Fog, false, StilIcons.Fog)]
    [InlineData(StilWeatherCondition.Drizzle, false, StilIcons.Drizzle)]
    [InlineData(StilWeatherCondition.Rain, true, StilIcons.Rain)]
    [InlineData(StilWeatherCondition.Sleet, false, StilIcons.Sleet)]
    [InlineData(StilWeatherCondition.Snow, false, StilIcons.Snow)]
    [InlineData(StilWeatherCondition.Thunder, false, StilIcons.Thunder)]
    public void EachConditionHasItsIconByDayAndByNight(StilWeatherCondition condition, bool night, string icon)
    {
        Assert.Equal(icon, StilIcons.ForWeather(condition, night));

        using var context = new BunitContext();
        var cut = Render(context, p => p.Add(c => c.Condition, condition).Add(c => c.Night, night));

        Assert.Equal(PathOf(icon), cut.Find("svg path").GetAttribute("d"));
    }

    [Fact]
    public void AConditionWithoutATemperatureIsTheIconAndItsName()
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p.Add(c => c.Condition, StilWeatherCondition.Snow));

        Assert.Empty(cut.FindAll(".stil-weather-temp"));
        Assert.Equal("Snow", cut.Find(".stil-visually-hidden").TextContent);
    }

    [Fact]
    public void ALabelReplacesTheConditionsName()
    {
        using var context = new BunitContext();

        var cut = Render(context, p => p
            .Add(c => c.Condition, StilWeatherCondition.Rain)
            .Add(c => c.Temperature, 12)
            .Add(c => c.Label, "Light rain"));

        Assert.Equal("Light rain, 12 degrees", cut.Find(".stil-visually-hidden").TextContent);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("sv-SE")]
    [InlineData("nb-NO")]
    [InlineData("da-DK")]
    [InlineData("fi-FI")]
    public void EveryConditionHasANameInEveryLanguage(string language)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            using var context = new BunitContext();
            context.Services.AddStil();
            var names = Enum.GetValues<StilWeatherCondition>()
                .Select(condition => context.Render<StilWeather>(p => p.Add(c => c.Condition, condition)).Find(".stil-visually-hidden").TextContent)
                .ToList();

            Assert.DoesNotContain(names, name => name.StartsWith("Weather.", StringComparison.Ordinal) || name.Length == 0);
            Assert.Equal(names.Count, names.Distinct().Count());
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void TheTextFollowsTheCulture()
    {
        var previous = CultureInfo.CurrentUICulture;
        var swedish = CultureInfo.GetCultureInfo("sv-SE");
        CultureInfo.CurrentUICulture = swedish;
        try
        {
            using var context = new BunitContext();
            var cut = Render(context, p => p
                .Add(c => c.Time, "15")
                .Add(c => c.Condition, StilWeatherCondition.Sleet)
                .Add(c => c.Low, -2)
                .Add(c => c.Temperature, 1));

            Assert.Equal($"15: Snöblandat regn, {(-2).ToString(swedish)} till 1 grader", cut.Find(".stil-visually-hidden").TextContent);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void EverySmhiSymbolHasACondition()
    {
        StilWeatherCondition?[] expected =
        [
            null,
            StilWeatherCondition.Clear, StilWeatherCondition.Clear, StilWeatherCondition.PartlyCloudy, StilWeatherCondition.PartlyCloudy, // 1–4
            StilWeatherCondition.Cloudy, StilWeatherCondition.Cloudy, StilWeatherCondition.Fog, // 5–7
            StilWeatherCondition.Rain, StilWeatherCondition.Rain, StilWeatherCondition.Rain, StilWeatherCondition.Thunder, // 8–11
            StilWeatherCondition.Sleet, StilWeatherCondition.Sleet, StilWeatherCondition.Sleet, // 12–14
            StilWeatherCondition.Snow, StilWeatherCondition.Snow, StilWeatherCondition.Snow, // 15–17
            StilWeatherCondition.Rain, StilWeatherCondition.Rain, StilWeatherCondition.Rain, StilWeatherCondition.Thunder, // 18–21
            StilWeatherCondition.Sleet, StilWeatherCondition.Sleet, StilWeatherCondition.Sleet, // 22–24
            StilWeatherCondition.Snow, StilWeatherCondition.Snow, StilWeatherCondition.Snow, // 25–27
            null,
        ];

        Assert.Equal(expected, Enumerable.Range(0, 29).Select(StilWeatherCodes.FromSmhi));
        Assert.Null(StilWeatherCodes.FromSmhi(-1));
    }

    [Theory]
    [InlineData(0, StilWeatherCondition.Clear)]
    [InlineData(1, StilWeatherCondition.Clear)]
    [InlineData(2, StilWeatherCondition.PartlyCloudy)]
    [InlineData(3, StilWeatherCondition.Cloudy)]
    [InlineData(45, StilWeatherCondition.Fog)]
    [InlineData(48, StilWeatherCondition.Fog)]
    [InlineData(51, StilWeatherCondition.Drizzle)]
    [InlineData(53, StilWeatherCondition.Drizzle)]
    [InlineData(55, StilWeatherCondition.Drizzle)]
    [InlineData(56, StilWeatherCondition.Drizzle)]
    [InlineData(57, StilWeatherCondition.Drizzle)]
    [InlineData(61, StilWeatherCondition.Rain)]
    [InlineData(63, StilWeatherCondition.Rain)]
    [InlineData(65, StilWeatherCondition.Rain)]
    [InlineData(66, StilWeatherCondition.Rain)]
    [InlineData(67, StilWeatherCondition.Rain)]
    [InlineData(71, StilWeatherCondition.Snow)]
    [InlineData(73, StilWeatherCondition.Snow)]
    [InlineData(75, StilWeatherCondition.Snow)]
    [InlineData(77, StilWeatherCondition.Snow)]
    [InlineData(80, StilWeatherCondition.Rain)]
    [InlineData(81, StilWeatherCondition.Rain)]
    [InlineData(82, StilWeatherCondition.Rain)]
    [InlineData(85, StilWeatherCondition.Snow)]
    [InlineData(86, StilWeatherCondition.Snow)]
    [InlineData(95, StilWeatherCondition.Thunder)]
    [InlineData(96, StilWeatherCondition.Thunder)]
    [InlineData(99, StilWeatherCondition.Thunder)]
    public void EveryWmoCodeHasACondition(int code, StilWeatherCondition condition) =>
        Assert.Equal(condition, StilWeatherCodes.FromWmo(code));

    [Fact]
    public void ACodeOutsideTheWmoTableHasNone()
    {
        int[] known = [0, 1, 2, 3, 45, 48, 51, 53, 55, 56, 57, 61, 63, 65, 66, 67, 71, 73, 75, 77, 80, 81, 82, 85, 86, 95, 96, 99];

        Assert.All(Enumerable.Range(-1, 102).Except(known), code => Assert.Null(StilWeatherCodes.FromWmo(code)));
    }

    [Theory]
    [InlineData("clearsky_day", StilWeatherCondition.Clear)]
    [InlineData("fair_night", StilWeatherCondition.Clear)]
    [InlineData("partlycloudy_polartwilight", StilWeatherCondition.PartlyCloudy)]
    [InlineData("cloudy", StilWeatherCondition.Cloudy)]
    [InlineData("fog", StilWeatherCondition.Fog)]
    [InlineData("lightrainshowers_day", StilWeatherCondition.Rain)]
    [InlineData("heavyrain", StilWeatherCondition.Rain)]
    [InlineData("rainandthunder", StilWeatherCondition.Thunder)]
    [InlineData("lightssleetshowersandthunder_day", StilWeatherCondition.Thunder)]
    [InlineData("sleetshowers_night", StilWeatherCondition.Sleet)]
    [InlineData("lightsnow", StilWeatherCondition.Snow)]
    [InlineData(" Snow ", StilWeatherCondition.Snow)]
    public void MetNorwaySymbolCodesHaveACondition(string code, StilWeatherCondition condition) =>
        Assert.Equal(condition, StilWeatherCodes.FromMetNorway(code));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hail")]
    public void AnUnknownMetNorwayCodeHasNone(string? code) => Assert.Null(StilWeatherCodes.FromMetNorway(code));
}
