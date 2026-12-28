using System.Globalization;
using System.Text;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;
using Stil.Blazor.Emails;

namespace Stil.Blazor.Tests;

public sealed class StilEmailTests
{
    /// <summary>An e-mail whose content a test writes.</summary>
    private sealed class Email : ComponentBase
    {
        [Parameter] public Action<RenderTreeBuilder> Body { get; set; } = _ => { };
        [Parameter] public Dictionary<string, object?> Frame { get; set; } = [];

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<StilEmail>(0);
            builder.AddAttribute(1, nameof(StilEmail.Subject), "Hello");
            builder.AddMultipleAttributes(2, Frame!);
            builder.AddAttribute(3, nameof(StilEmail.ChildContent), new RenderFragment(Body));
            builder.CloseComponent();
        }
    }

    private static async Task<StilEmailMessage> RenderAsync(Action<RenderTreeBuilder> body, Dictionary<string, object?>? frame = null,
        Action<StilOptions>? options = null, CultureInfo? culture = null)
    {
        await using var services = new ServiceCollection().AddStil(options).BuildServiceProvider(validateScopes: true);
        return await services.GetRequiredService<StilEmailRenderer>()
            .RenderAsync<Email>(new() { [nameof(Email.Body)] = body, [nameof(Email.Frame)] = frame ?? [] }, culture);
    }

    // Adds a component with parameters, and its content as text or as a fragment.
    private static void Add<T>(RenderTreeBuilder builder, object? content = null, params (string Name, object? Value)[] parameters) where T : IComponent
    {
        builder.OpenComponent<T>(0);
        builder.AddMultipleAttributes(1, parameters.Select(p => new KeyValuePair<string, object>(p.Name, p.Value!)));
        if (content is not null)
        {
            builder.AddAttribute(2, "ChildContent", content switch
            {
                RenderFragment fragment => fragment,
                _ => b => b.AddContent(0, (string)content),
            });
        }

        builder.CloseComponent();
    }

    private static AngleSharp.Html.Dom.IHtmlDocument Parse(StilEmailMessage message) => new HtmlParser().ParseDocument(message.Html);

    private static void SignIn(RenderTreeBuilder b)
    {
        Add<StilEmailHeading>(b, "Sign in");
        Add<StilEmailText>(b, "Write this code where you started.");
        Add<StilEmailCode>(b, null, ("Value", "482913"), ("Label", "Your code"));
        Add<StilEmailText>(b, "Not you? Ignore this e-mail.", ("Muted", true));
    }

    [Fact]
    public async Task AnEmailIsAWholeDocumentWithASubjectAndAText()
    {
        var message = await RenderAsync(SignIn, new() { ["Name"] = "Harbor", ["Preview"] = "Your code is 482913", ["Footer"] = (RenderFragment)(b => b.AddContent(0, "Harbor AB, Lund")) },
            culture: CultureInfo.GetCultureInfo("sv-SE"));

        Assert.Equal("Hello", message.Subject);
        Assert.StartsWith("<!DOCTYPE html>", message.Html);
        Assert.EndsWith("</html>", message.Html);
        var document = Parse(message);
        Assert.Equal("sv-SE", document.DocumentElement.GetAttribute("lang"));
        Assert.Equal("ltr", document.DocumentElement.GetAttribute("dir"));
        Assert.Equal("Hello", document.Title);
        Assert.Equal("""
            Harbor

            Sign in

            Write this code where you started.

            Your code
            482913

            Not you? Ignore this e-mail.

            Harbor AB, Lund
            """.ReplaceLineEndings("\n"), message.Text);
    }

    [Fact]
    public async Task ThePreviewIsHiddenAndNotInTheText()
    {
        var message = await RenderAsync(SignIn, new() { ["Preview"] = "Seen in the inbox" });

        var preview = Parse(message).Body!.FirstElementChild!;
        Assert.StartsWith("Seen in the inbox", preview.TextContent);
        Assert.StartsWith("display:none;", preview.GetAttribute("style"));
        Assert.DoesNotContain("inbox", message.Text);
        Assert.DoesNotContain("data-stil-text", message.Html);
    }

    [Fact]
    public async Task TheCodeIsOnePieceOfTextAndIsReadOutDigitByDigit()
    {
        var code = Parse(await RenderAsync(SignIn)).QuerySelector("[role=group]")!;

        Assert.Equal("482913", code.TextContent);
        Assert.Equal("4 8 2 9 1 3", code.GetAttribute("aria-label"));
        Assert.Equal("ltr", code.GetAttribute("dir"));
    }

    [Fact]
    public async Task AButtonShowsItsAddressInTheText()
    {
        const string url = "https://harbor.example/join?team=7&key=a+b";
        var message = await RenderAsync(b =>
        {
            Add<StilEmailText>(b, "Maja invites you.");
            Add<StilEmailButton>(b, "Join the team", ("Href", url));
            Add<StilEmailText>(b, "See you there.");
        });

        var link = Parse(message).QuerySelector("a")!;
        Assert.Equal(url, link.GetAttribute("href"));
        Assert.Equal("Join the team", link.TextContent);
        Assert.Equal($"Maja invites you.\n\nJoin the team:\n{url}\n\nSee you there.", message.Text);
    }

    [Fact]
    public async Task LinksInTheTextShowTheirAddressOnce()
    {
        var message = await RenderAsync(b => Add<StilEmailText>(b, (RenderFragment)(t =>
        {
            t.AddContent(0, "Read ");
            Add<StilEmailLink>(t, "the terms", ("Href", "https://harbor.example/terms"));
            t.AddContent(1, " at ");
            Add<StilEmailLink>(t, "harbor.example", ("Href", "https://harbor.example"));
            t.AddContent(2, " or write to ");
            Add<StilEmailLink>(t, null, ("Href", "mailto:hi@harbor.example?subject=Hi"));
            t.AddContent(3, ", call ");
            Add<StilEmailLink>(t, "046-12 34", ("Href", "tel:+46461234"));
            t.AddContent(4, " or ");
            Add<StilEmailLink>(t, "the harbor master", ("Href", "tel:+46465678"));
        })));

        Assert.Equal("Read the terms (https://harbor.example/terms) at harbor.example or write to hi@harbor.example, call 046-12 34 or the harbor master (+46465678)", message.Text);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData(" JaVaScRiPt:alert(1)")]
    [InlineData("java\nscript:alert(1)")]
    [InlineData("data:text/html,hi")]
    [InlineData("file:///etc/passwd")]
    [InlineData("/orders/7")]
    [InlineData("orders/7")]
    [InlineData("")]
    [InlineData(null)]
    public async Task ALinkThatIsNotAWholeSafeAddressIsRefused(string? url)
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync(b => Add<StilEmailButton>(b, "Go", ("Href", url))));
        await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync(b => Add<StilEmailLink>(b, "Go", ("Href", url))));
        await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync(b => Add<StilEmailImage>(b, null, ("Src", url), ("Alt", "x"))));
    }

    [Theory]
    [InlineData("<a href=\"javascript:alert(1)\">Go</a>")]
    [InlineData("<a href='&#106;avascript:alert(1)'>Go</a>")]
    [InlineData("<A HREF=javascript:alert(1)>Go</A>")]
    [InlineData("<img src=\"data:image/png;base64,AAAA\" alt=\"\">")]
    public async Task ALinkTheAppWritesItselfIsCheckedToo(string html) =>
        await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync(b => b.AddMarkupContent(0, html)));

    [Fact]
    public async Task WhatAPersonWroteIsEncoded()
    {
        const string name = "<script>alert(1)</script> & \"Åsa\"";
        var message = await RenderAsync(b =>
        {
            Add<StilEmailText>(b, name);
            Add<StilEmailCode>(b, null, ("Value", "<b>1</b>"), ("Label", name));
            Add<StilEmailTable>(b, (RenderFragment)(t => Add<StilEmailRow>(t, name, ("Value", name), ("Detail", name))));
        }, new() { ["Subject"] = name, ["Preview"] = name, ["Name"] = name });

        var document = Parse(message);
        Assert.Empty(document.QuerySelectorAll("script, b"));
        Assert.Equal(name, document.Title);
        Assert.Equal(name, message.Subject);
        Assert.Contains(name, message.Text);
    }

    [Fact]
    public async Task ASubjectIsOneLineSoItCannotAddAHeader()
    {
        var message = await RenderAsync(SignIn, new() { ["Subject"] = " Hi\r\nBcc: all@example.com\u0000 " });

        Assert.Equal("Hi Bcc: all@example.com", message.Subject);
    }

    [Fact]
    public async Task ARowsColumnsLineUpInTheText()
    {
        var message = await RenderAsync(b => Add<StilEmailTable>(b, (RenderFragment)(t =>
        {
            Add<StilEmailRow>(t, "Coffee", ("Value", "258 kr"), ("Detail", "2 × 129 kr"));
            Add<StilEmailRow>(t, "Total", ("Value", "1 258 kr"), ("Strong", true));
        }), ("Label", "Your order")));

        Assert.Equal("Coffee, 2 × 129 kr    258 kr\nTotal               1 258 kr", message.Text);
        var table = Parse(message).QuerySelector("table[aria-label='Your order']")!;
        Assert.Null(table.GetAttribute("role"));
        Assert.Equal(2, table.QuerySelectorAll("th[scope=row]").Length);
    }

    [Fact]
    public async Task ATableTooWideForColumnsHasOneLineForEachRow()
    {
        var name = new string('x', 80);
        var message = await RenderAsync(b => Add<StilEmailTable>(b, (RenderFragment)(t => Add<StilEmailRow>(t, name, ("Value", "1")))));

        Assert.Equal($"{name}: 1", message.Text);
    }

    [Fact]
    public async Task ListsImagesAndLineBreaksReadAsText()
    {
        var message = await RenderAsync(b =>
        {
            b.AddMarkupContent(0, "<p>One<br>two</p><ul><li>First</li><li><p>Second</p><p>more</p></li></ul><ol><li>A</li><li>B</li></ol><!-- not this -->");
            Add<StilEmailImage>(b, null, ("Src", "https://harbor.example/map.png"), ("Alt", "Map of the harbor"));
            Add<StilEmailDivider>(b);
            Add<StilEmailBox>(b, (RenderFragment)(t => Add<StilEmailText>(t, "Bring this.")), ("Variant", StilVariant.Warning));
        });

        Assert.Equal("One\ntwo\n\n- First\n- Second\n\n  more\n\n1. A\n2. B\n\nMap of the harbor\n\n--------------------\n\nBring this.", message.Text);
    }

    [Theory]
    [InlineData("#6741d9", "#ffffff")]
    [InlineData("#34dbbf", "#3d3d3d")]
    [InlineData("#FF0", "#3d3d3d")]
    [InlineData("rgb(0 0 0)", "#ffffff")]
    [InlineData("oklch(97% 0.02 90)", "#3d3d3d")]
    public async Task TheThemesColorIsWrittenOutWithTextThatCanBeRead(string primary, string text)
    {
        var message = await RenderAsync(b => Add<StilEmailButton>(b, "Go", ("Href", "https://harbor.example")), options: o => o.Theme.Primary = primary);

        var style = Parse(message).QuerySelector("a")!.GetAttribute("style")!;
        var fill = StilEmailColor.Parse(primary)!.Value;
        Assert.Contains($";color:{text};background-color:{fill};", style);
        Assert.True(StilEmailColor.Contrast(fill, StilEmailColor.Parse(text)!.Value) >= 4.5);
        Assert.DoesNotContain("var(", message.Html);
        Assert.DoesNotContain("light-dark(", message.Html);
    }

    [Fact]
    public void EveryColorGetsReadableTextAndLinks()
    {
        for (var rgb = 0; rgb < 0x1000; rgb++)
        {
            var color = StilEmailColor.Parse($"#{rgb:x3}")!.Value;
            // As written, so rounding to hex is part of it.
            var written = StilEmailColor.Parse(color.Text().ToString())!.Value;
            Assert.True(StilEmailColor.Contrast(color, written) >= 4.5, color.ToString());

            var palette = new StilEmailPalette(new StilTheme { Primary = color.ToString() });
            foreach (var (ink, paper) in new[] { (palette.Accent, palette.Surface), (palette.Accent, palette.Page), (palette.DarkAccent, palette.DarkSurface), (palette.DarkAccent, palette.DarkPage) })
            {
                Assert.True(StilEmailColor.Contrast(StilEmailColor.Parse(ink.ToString())!.Value, paper) >= 4.5, $"{color}: {ink} on {paper}");
            }
        }
    }

    [Theory]
    [InlineData("#abc", "#aabbcc")]
    [InlineData(" #A1B2C3 ", "#a1b2c3")]
    [InlineData("rgb(161, 178, 195)", "#a1b2c3")]
    [InlineData("rgb(100% 0% 50%)", "#ff0080")]
    [InlineData("hsl(210, 50%, 40%)", "#336699")]
    [InlineData("hsl(-150deg 50% 40%)", "#336699")]
    [InlineData("oklch(0.628 0.2577 29.23)", "#ff0000")]
    [InlineData("rebeccapurple", "#663399")]
    [InlineData("SlateGrey", "#708090")]
    [InlineData("var(--brand)", null)]
    [InlineData("rgb(0 0 0 / 0.5)", null)]
    [InlineData("#12345678", null)]
    [InlineData("transparent", null)]
    [InlineData("ButtonFace", null)]
    [InlineData("nonsense", null)]
    [InlineData("#+12345", null)]
    public void ColorsAreReadAsCssWritesThem(string css, string? hex) => Assert.Equal(hex, StilEmailColor.Parse(css)?.ToString());

    [Fact]
    public async Task AColorThatCannotBeWrittenOutSaysSo()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            RenderAsync(b => Add<StilEmailButton>(b, "Go", ("Href", "https://harbor.example")), options: o => o.Theme.Primary = "var(--brand)"));

        Assert.Contains("--stil-color-primary is 'var(--brand)'", error.Message);
        // Its own theme comes first.
        await RenderAsync(SignIn, new() { ["Theme"] = new StilTheme { Primary = "#123456" } }, o => o.Theme.Primary = "var(--brand)");
    }

    [Fact]
    public void ALightDarkTokenGivesBothAndASingleColorLeavesDarkModeReadable()
    {
        var theme = new StilTheme { Radius = "0.5rem" };
        theme.Tokens["--stil-color-surface"] = "light-dark(rgb(255, 250, 240), #101010)";
        theme.Tokens["--stil-color-text"] = "#331100";
        var palette = new StilEmailPalette(theme);

        Assert.Equal("#fffaf0", palette.Surface.ToString());
        Assert.Equal("#101010", palette.DarkSurface.ToString());
        Assert.Equal("#331100", palette.Text.ToString());
        Assert.Equal("#e6e8eb", palette.DarkText.ToString());
        Assert.Equal(8, palette.Radius);
    }

    [Fact]
    public async Task ARightToLeftEmailTurnsAround()
    {
        var message = await RenderAsync(b => Add<StilEmailBox>(b, "x", ("Variant", StilVariant.Info)), new() { ["Language"] = "ar" });

        var document = Parse(message);
        Assert.Equal("rtl", document.DocumentElement.GetAttribute("dir"));
        Assert.Equal("right", document.QuerySelector(".stil-email-card")!.GetAttribute("align"));
        Assert.Contains("border-right:4px solid", document.QuerySelector(".stil-email-box")!.GetAttribute("style"));
    }

    [Fact]
    public async Task TheCultureIsTheReadersOnlyWhileItRenders()
    {
        var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        var seen = "";

        await RenderAsync(_ => seen = CultureInfo.CurrentCulture.Name + CultureInfo.CurrentUICulture.Name, culture: CultureInfo.GetCultureInfo("fi-FI"));

        Assert.Equal("fi-FIfi-FI", seen);
        Assert.Equal(before, (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture));
    }

    [Fact]
    public async Task AComponentWithoutAFrameOrASubjectIsRefused()
    {
        await using var services = new ServiceCollection().AddStil().BuildServiceProvider();
        var renderer = services.GetRequiredService<StilEmailRenderer>();

        Assert.Contains("no StilEmail", (await Assert.ThrowsAsync<InvalidOperationException>(() => renderer.RenderAsync<StilEmailDivider>())).Message);
        Assert.Contains("no Subject", (await Assert.ThrowsAsync<InvalidOperationException>(() => renderer.RenderAsync<StilEmail>())).Message);
    }

    [Fact]
    public async Task TheHtmlHasNoScriptAndNoStylesheetAndIsSmall()
    {
        var message = await RenderAsync(b =>
        {
            SignIn(b);
            Add<StilEmailTable>(b, (RenderFragment)(t =>
            {
                for (var i = 0; i < 20; i++)
                {
                    Add<StilEmailRow>(t, "Article åäö", ("Value", "129,00 kr"), ("Detail", "2 × 64,50 kr"));
                }
            }));
        }, new() { ["Preview"] = "Preview" });

        Assert.Empty(Parse(message).QuerySelectorAll("script, link"));
        // Gmail cuts an e-mail off at 102 kB.
        Assert.InRange(Encoding.UTF8.GetByteCount(message.Html), 1, 40_000);
    }
}
