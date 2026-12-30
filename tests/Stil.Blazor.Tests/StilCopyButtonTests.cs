using System.Globalization;
using Bunit;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilCopyButtonTests
{
    [Fact]
    public void TheButtonCarriesTheTextToCopyForStilJs()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilCopyButton>(parameters => parameters
            .Add(component => component.Value, "line \"one\"\n<line two>"));

        var button = cut.Find("button");
        Assert.Equal("line \"one\"\n<line two>", button.GetAttribute("data-stil-copy"));
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Contains("stil-btn-outline", button.ClassList);
        Assert.Contains("stil-btn-secondary", button.ClassList);
        Assert.False(button.HasAttribute("aria-label"));
        Assert.Equal("stil-copy", button.ParentElement!.ClassName);
        // stil.js handles the click, so there is nothing for .NET to wait for.
        Assert.DoesNotContain("blazor:onclick", cut.Markup);
    }

    [Fact]
    public void ItAnnouncesTheCopyInALiveRegionThatStartsEmpty()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilCopyButton>(parameters => parameters.Add(component => component.Value, "x"));

        var status = cut.Find("[role=status]");
        Assert.Equal("", status.TextContent);
        Assert.Equal("Copied", status.GetAttribute("data-stil-text"));
        Assert.Equal("Copied", cut.Find(".stil-copy-done").TextContent.Trim());
    }

    [Fact]
    public void ThePanelForCopyingByHandHasALabelledFieldAndOnlyPhrasingContent()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilCopyButton>(parameters => parameters.Add(component => component.Value, "x"));

        var panel = cut.Find(".stil-popover");
        var field = panel.QuerySelector("textarea")!;
        Assert.Equal("auto", panel.GetAttribute("popover"));
        Assert.True(field.HasAttribute("readonly"));
        Assert.Equal(field.Id, panel.QuerySelector("label")!.GetAttribute("for"));
        // The button can be in a paragraph, which a div or p would end.
        Assert.Empty(cut.FindAll("div, p"));
    }

    [Fact]
    public void AnIconOnlyButtonIsNamed()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilCopyButton>(parameters => parameters
            .Add(component => component.Value, "x")
            .Add(component => component.IconOnly, true));

        var button = cut.Find("button");
        Assert.Contains("stil-btn-icon", button.ClassList);
        Assert.Equal("Copy", button.GetAttribute("aria-label"));
        Assert.Equal("", button.TextContent.Trim());

        cut.Render(parameters => parameters.Add(component => component.Label, "Copy the order number"));
        Assert.Equal("Copy the order number", cut.Find("button").GetAttribute("aria-label"));
    }

    [Fact]
    public void TextLookAndAttributesGoToTheButton()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilCopyButton>(parameters => parameters
            .Add(component => component.Value, "x")
            .Add(component => component.Text, "Copy link")
            .Add(component => component.Variant, StilVariant.Primary)
            .Add(component => component.Appearance, StilButtonAppearance.Solid)
            .Add(component => component.Size, StilSize.Small)
            .Add(component => component.Disabled, true)
            .AddUnmatched("class", "mine")
            .AddUnmatched("id", "copy-link"));

        var button = cut.Find("button#copy-link");
        Assert.StartsWith("Copy link", button.TextContent.Trim());
        Assert.True(button.HasAttribute("disabled"));
        Assert.Contains("mine", button.ClassList);
        Assert.Contains("stil-btn-primary", button.ClassList);
        Assert.Contains("stil-btn-sm", button.ClassList);
        Assert.DoesNotContain("stil-btn-outline", button.ClassList);
    }

    [Theory]
    [InlineData("sv", "Kopiera", "Kopierad")]
    [InlineData("nb", "Kopier", "Kopiert")]
    [InlineData("da", "Kopiér", "Kopieret")]
    [InlineData("fi", "Kopioi", "Kopioitu")]
    public void TheTextsFollowTheLanguage(string culture, string copy, string copied)
    {
        var before = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            using var context = new BunitContext();
            var cut = context.Render<StilCopyButton>(parameters => parameters
                .Add(component => component.Value, "x")
                .Add(component => component.IconOnly, true));

            Assert.Equal(copy, cut.Find("button").GetAttribute("aria-label"));
            Assert.Equal(copied, cut.Find("[role=status]").GetAttribute("data-stil-text"));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    public void AWizardCanEndWithACopyButton()
    {
        using var context = new BunitContext();

        var cut = context.Render<StilWizard>(parameters => parameters
            .AddChildContent<StilWizardStep>(step => step.Add(component => component.Title, "Commands"))
            .Add<StilCopyButton>(component => component.FinishContent!, copy => copy.Add(component => component.Value, "dotnet run")));

        var button = Assert.Single(cut.FindAll(".stil-wizard-actions button"));
        Assert.Equal("dotnet run", button.GetAttribute("data-stil-copy"));
    }
}
