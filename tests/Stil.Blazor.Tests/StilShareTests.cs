using System.Globalization;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilShareTests
{
    private const string Link = "https://harbor.example/trips/7?day=1&boat=2";

    private static IElement Item(IRenderedComponent<StilShare> cut, string text) =>
        cut.FindAll(".stil-dropdown-item").Single(item => item.TextContent.Contains(text));

    [Fact]
    public void TheButtonOpensThePanelAndCarriesTheLinkForStilJs()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters
            .Add(component => component.Url, Link)
            .Add(component => component.Title, "A trip")
            .Add(component => component.Text, "Come along"));

        var button = cut.Find("button");
        var panel = cut.Find(".stil-popover");
        Assert.Equal("Share", button.TextContent.Trim());
        Assert.False(button.HasAttribute("aria-label"));
        Assert.Equal(panel.Id, button.GetAttribute("popovertarget"));
        Assert.Equal(Link, button.GetAttribute("data-stil-share"));
        Assert.Equal("A trip", button.GetAttribute("data-stil-title"));
        Assert.Equal("Come along", button.GetAttribute("data-stil-text"));
        Assert.Equal("auto", panel.GetAttribute("popover"));
        Assert.Equal("dialog", panel.GetAttribute("role"));
        Assert.Equal("Share", panel.GetAttribute("aria-label"));
    }

    [Fact]
    public void TheMenuCopiesMailsAndShowsAQrCode()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters
            .Add(component => component.Url, Link)
            .Add(component => component.Title, "Boats & trips")
            .Add(component => component.Text, "Come along"));

        var copy = Item(cut, "Copy link");
        Assert.Equal(Link, copy.GetAttribute("data-stil-copy"));
        Assert.DoesNotContain("stil-btn", copy.ClassList);
        // As wide as the other choices, not only its text.
        Assert.Contains("stil-d-flex", copy.ParentElement!.ClassList);
        Assert.Equal(
            "mailto:?subject=Boats%20%26%20trips&body=Come%20along%0D%0A%0D%0Ahttps%3A%2F%2Fharbor.example%2Ftrips%2F7%3Fday%3D1%26boat%3D2",
            Item(cut, "E-mail").GetAttribute("href"));
        Assert.Equal("QR code for the link", cut.Find(".stil-qr-code").GetAttribute("aria-label"));

        cut.Render(parameters => parameters.Add(component => component.ShowQrCode, false));
        Assert.Empty(cut.FindAll(".stil-qr-code"));
    }

    [Fact]
    public void TheDevicesOwnMenuIsAChoiceThatIsHiddenUntilTheBrowserCanShare()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters.Add(component => component.Url, Link));

        var more = cut.Find("[data-stil-share-more]");
        Assert.True(more.HasAttribute("hidden"));
        var button = more.QuerySelector("button")!;
        Assert.Equal(Link, button.GetAttribute("data-stil-share"));
        // Without a popovertarget, stil.js opens the device's menu on a computer too.
        Assert.False(button.HasAttribute("popovertarget"));
    }

    [Fact]
    public void AnEmailWithoutATitleHasNoSubject()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters.Add(component => component.Url, "https://harbor.example/"));

        Assert.Equal("mailto:?body=https%3A%2F%2Fharbor.example%2F", Item(cut, "E-mail").GetAttribute("href"));
        Assert.False(cut.Find("button").HasAttribute("data-stil-title"));
    }

    [Fact]
    public void AnAddressWithinTheAppIsMadeWhole()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters.Add(component => component.Url, "/orders/5"));

        Assert.Equal("http://localhost/orders/5", cut.Find("button").GetAttribute("data-stil-share"));
        Assert.Equal("http://localhost/orders/5", Item(cut, "Copy link").GetAttribute("data-stil-copy"));
    }

    [Fact]
    public void WithoutAUrlItSharesThePageAndFollowsNavigation()
    {
        using var context = new BunitContext();
        var navigation = context.Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("/orders/5");

        var cut = context.Render<StilShare>();
        Assert.Equal("http://localhost/orders/5", cut.Find("button").GetAttribute("data-stil-share"));

        navigation.NavigateTo("/orders/6");
        cut.WaitForAssertion(() => Assert.Equal("http://localhost/orders/6", cut.Find("button").GetAttribute("data-stil-share")));
        Assert.Equal("http://localhost/orders/6", Item(cut, "Copy link").GetAttribute("data-stil-copy"));
    }

    [Fact]
    public void TheAppsOwnLinksGetTheWholeAddress()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters
            .Add(component => component.Url, "/orders/5")
            .Add(component => component.Links, url => $"<a class=\"stil-dropdown-item\" href=\"https://social.example/?u={Uri.EscapeDataString(url)}\">Social</a>"));

        Assert.Equal("https://social.example/?u=http%3A%2F%2Flocalhost%2Forders%2F5", Item(cut, "Social").GetAttribute("href"));
    }

    [Fact]
    public void AnIconOnlyButtonIsNamedAndTheLookGoesToTheButton()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilShare>(parameters => parameters
            .Add(component => component.Url, Link)
            .Add(component => component.IconOnly, true)
            .Add(component => component.Size, StilSize.Small)
            .Add(component => component.Appearance, StilButtonAppearance.Ghost)
            .Add(component => component.Disabled, true)
            .AddUnmatched("class", "mine"));

        var button = cut.Find("button");
        Assert.Equal("Share", button.GetAttribute("aria-label"));
        Assert.Equal("", button.TextContent.Trim());
        Assert.True(button.HasAttribute("disabled"));
        foreach (var name in new[] { "stil-btn-icon", "stil-btn-sm", "stil-btn-ghost", "mine" })
        {
            Assert.Contains(name, button.ClassList);
        }

        cut.Render(parameters => parameters.Add(component => component.Label, "Share the order"));
        Assert.Equal("Share the order", cut.Find("button").GetAttribute("aria-label"));
        Assert.Equal("Share the order", cut.Find(".stil-popover").GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData("sv", "Dela", "Kopiera länk", "Fler sätt att dela…")]
    [InlineData("nb", "Del", "Kopier lenke", "Flere måter å dele på…")]
    [InlineData("da", "Del", "Kopiér link", "Flere måder at dele på…")]
    [InlineData("fi", "Jaa", "Kopioi linkki", "Lisää jakotapoja…")]
    public void TheTextsFollowTheLanguage(string culture, string share, string copy, string more)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using var context = new BunitContext();
            var cut = context.Render<StilShare>(parameters => parameters.Add(component => component.Url, Link));

            Assert.Equal(share, cut.Find("button").TextContent.Trim());
            Assert.NotNull(Item(cut, copy));
            Assert.NotNull(Item(cut, more));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}
