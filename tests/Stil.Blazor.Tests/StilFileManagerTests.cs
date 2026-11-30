using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Stil.Blazor.Components;

namespace Stil.Blazor.Tests;

public class StilFileManagerTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47];

    private static StilMemoryFileSource Sample() => new StilMemoryFileSource()
        .AddFolder("/Invoices/2026")
        .AddFolder("/Empty")
        .AddTextFile("/Invoices/2026/March.txt", "Order 1043")
        .AddFile("/Photos/shop.png", Png)
        .AddFile("/Photos/big.bin", new byte[2048])
        .AddTextFile("/readme.md", "# Files");

    private static BunitContext Context()
    {
        var context = new BunitContext();
        context.JSInterop.Mode = JSRuntimeMode.Loose;
        context.Services.AddStil();
        return context;
    }

    private static IRenderedComponent<StilFileManager> Render(
        BunitContext context,
        IStilFileSource? source = null,
        Action<ComponentParameterCollectionBuilder<StilFileManager>>? configure = null) =>
        context.Render<StilFileManager>(parameters =>
        {
            parameters.Add(component => component.Source, source ?? Sample());
            configure?.Invoke(parameters);
        });

    private static string[] Rows(IRenderedComponent<StilFileManager> cut) =>
        [.. cut.FindAll(".stil-file-manager-files tbody tr").Select(row => row.QuerySelector(".stil-file-manager-name")!.TextContent.Trim())];

    private static IElement Row(IRenderedComponent<StilFileManager> cut, string name) =>
        cut.FindAll(".stil-file-manager-files tbody tr").Single(row => row.QuerySelector(".stil-file-manager-name")!.TextContent.Trim() == name);

    private static string[] Crumbs(IRenderedComponent<StilFileManager> cut) =>
        [.. cut.FindAll(".stil-file-manager-path li").Select(item => item.TextContent.Trim())];

    private static string[] TreeNames(IRenderedComponent<StilFileManager> cut) =>
        [.. cut.FindAll(".stil-file-manager-tree .stil-tree-label").Select(label => label.TextContent.Trim())];

    [Fact]
    public void ShowsTheTopFolder()
    {
        using var context = Context();

        var cut = Render(context);

        cut.WaitForAssertion(() => Assert.Equal(["Empty", "Invoices", "Photos", "readme.md"], Rows(cut)));
        var manager = cut.Find("section.stil-file-manager");
        Assert.Equal("Files", manager.GetAttribute("aria-label"));
        Assert.Equal(["Files"], Crumbs(cut));
        Assert.Equal("page", cut.Find(".stil-file-manager-path [aria-current]").GetAttribute("aria-current"));
        // The tree starts at the top folder, expanded, with the folders only.
        cut.WaitForAssertion(() => Assert.Equal(["Files", "Empty", "Invoices", "Photos"], TreeNames(cut)));
        Assert.Equal("true", cut.Find(".stil-file-manager-tree [role=treeitem]").GetAttribute("aria-selected"));
    }

    [Fact]
    public void ShowsSizesInBytesAndKilobytes()
    {
        using var context = Context();

        var cut = Render(context, configure: parameters => parameters.Add(component => component.Folder, "/Photos"));

        cut.WaitForAssertion(() => Assert.Equal(["big.bin", "shop.png"], Rows(cut)));
        Assert.Contains("2 KB", Row(cut, "big.bin").TextContent);
        Assert.Contains("4 B", Row(cut, "shop.png").TextContent);
    }

    [Fact]
    public void OpeningAFolderGoesIntoItAndRaisesFolderChanged()
    {
        using var context = Context();
        var folders = new List<string>();
        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.FolderChanged, folder => folders.Add(folder)));
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));

        Row(cut, "Invoices").Click();

        cut.WaitForAssertion(() => Assert.Equal(["2026"], Rows(cut)));
        Assert.Equal(["Files", "Invoices"], Crumbs(cut));
        Assert.Equal(["/Invoices"], folders);
        Assert.Equal("true", cut.FindAll(".stil-file-manager-tree [role=treeitem]")
            .Single(item => item.QuerySelector(".stil-tree-label")!.TextContent.Trim() == "Invoices").GetAttribute("aria-selected"));

        Row(cut, "2026").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        cut.WaitForAssertion(() => Assert.Equal(["March.txt"], Rows(cut)));
        Assert.Equal(["Files", "Invoices", "2026"], Crumbs(cut));
        // The tree opens down to the folder.
        cut.WaitForAssertion(() => Assert.Equal(["Files", "Empty", "Invoices", "2026", "Photos"], TreeNames(cut)));
    }

    [Fact]
    public void TheBreadcrumbsAndBackspaceGoUp()
    {
        using var context = Context();
        var cut = Render(context, configure: parameters => parameters.Add(component => component.Folder, "/Invoices/2026"));
        cut.WaitForAssertion(() => Assert.Equal(["March.txt"], Rows(cut)));

        cut.Find(".stil-file-manager-files").KeyDown(new KeyboardEventArgs { Key = "Backspace" });
        cut.WaitForAssertion(() => Assert.Equal(["2026"], Rows(cut)));

        cut.Find(".stil-file-manager-files").KeyDown(new KeyboardEventArgs { Key = "ArrowUp", AltKey = true });
        cut.WaitForAssertion(() => Assert.Equal(["Empty", "Invoices", "Photos", "readme.md"], Rows(cut)));

        Row(cut, "Invoices").Click();
        cut.WaitForAssertion(() => Assert.Equal(["Files", "Invoices"], Crumbs(cut)));
        cut.FindAll(".stil-file-manager-crumb").Single(crumb => crumb.TextContent == "Files").Click();
        cut.WaitForAssertion(() => Assert.Equal(["Files"], Crumbs(cut)));
    }

    [Fact]
    public void TheTreeOpensAFolder()
    {
        using var context = Context();
        var cut = Render(context);
        cut.WaitForAssertion(() => Assert.Contains("Photos", TreeNames(cut)));

        cut.FindAll(".stil-file-manager-tree .stil-tree-row").Single(row => row.TextContent.Trim() == "Photos").Click();

        cut.WaitForAssertion(() => Assert.Equal(["big.bin", "shop.png"], Rows(cut)));
        Assert.Equal(["Files", "Photos"], Crumbs(cut));
    }

    [Fact]
    public void AnotherRenderKeepsTheFolderWhenItIsNotBound()
    {
        using var context = Context();
        var source = Sample();
        var cut = Render(context, source);
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));
        Row(cut, "Photos").Click();
        cut.WaitForAssertion(() => Assert.Equal(["big.bin", "shop.png"], Rows(cut)));

        cut.Render(parameters => parameters.Add(component => component.Source, source));

        Assert.Equal(["big.bin", "shop.png"], Rows(cut));
    }

    [Fact]
    public void TheSearchFiltersTheFolder()
    {
        using var context = Context();
        var cut = Render(context);
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));

        cut.Find("input[type=search]").Input("READ");
        Assert.Equal(["readme.md"], Rows(cut));
        Assert.Equal("Search this folder", cut.Find("input[type=search]").GetAttribute("aria-label"));

        cut.Find("input[type=search]").Input("nothing");
        Assert.Equal("Nothing in this folder matches “nothing”.", cut.Find(".stil-file-manager-state").TextContent);
    }

    [Fact]
    public void AnEmptyFolderSaysSo()
    {
        using var context = Context();

        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.Folder, "/Empty")
            .Add(component => component.EmptyText, "No files yet."));

        cut.WaitForAssertion(() => Assert.Equal("No files yet.", cut.Find(".stil-file-manager-state").TextContent));
    }

    [Fact]
    public void AFolderThatFailsShowsTheErrorAndCanBeTriedAgain()
    {
        using var context = Context();
        var source = new FlakySource(Sample()) { FailLists = 1 };
        var cut = Render(context, source, parameters => parameters.Add(component => component.Folder, "/Invoices"));

        cut.WaitForAssertion(() => Assert.Contains("The folder could not be opened.", cut.Find(".stil-alert").TextContent));
        Assert.Contains("Something went wrong.", cut.Find(".stil-alert").TextContent);

        cut.FindAll(".stil-alert button").Single(button => button.TextContent == "Try again").Click();

        cut.WaitForAssertion(() => Assert.Equal(["2026"], Rows(cut)));
    }

    [Fact]
    public void AMissingFolderSaysSo()
    {
        using var context = Context();

        var cut = Render(context, configure: parameters => parameters.Add(component => component.Folder, "/Gone"));

        cut.WaitForAssertion(() => Assert.Contains("The file or folder is not there anymore.", cut.Find(".stil-alert").TextContent));
    }

    [Fact]
    public void TheTilesShowThumbnailsAndMoveWithTheArrowKeys()
    {
        using var context = Context();
        var views = new List<StilFileView>();
        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.Folder, "/Photos")
            .Add(component => component.ViewChanged, view => views.Add(view)));
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));

        cut.FindAll(".stil-file-manager-toolbar button").Single(button => button.TextContent == "Tiles").Click();

        Assert.Equal([StilFileView.Tiles], views);
        cut.WaitForAssertion(() => Assert.StartsWith("data:image/png;base64,", cut.Find(".stil-file-tile img").GetAttribute("src")));
        var tiles = cut.FindAll(".stil-file-tile");
        Assert.Equal(["big.bin", "shop.png"], tiles.Select(tile => tile.QuerySelector(".stil-file-tile-name")!.TextContent));
        Assert.Equal(["0", "-1"], tiles.Select(tile => tile.GetAttribute("tabindex")));

        tiles[0].KeyDown(new KeyboardEventArgs { Key = "ArrowRight" });

        Assert.Equal(["-1", "0"], cut.FindAll(".stil-file-tile").Select(tile => tile.GetAttribute("tabindex")));
    }

    [Fact]
    public void OpeningAFileRaisesOnOpenAndShowsAPreview()
    {
        using var context = Context();
        var opened = new List<StilFileEntry>();
        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.OnOpen, entry => opened.Add(entry)));
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));

        Row(cut, "readme.md").Click();

        Assert.Equal("/readme.md", Assert.Single(opened).Path);
        cut.WaitForAssertion(() => Assert.Equal("# Files", cut.Find(".stil-file-preview-text").TextContent));
        var download = cut.Find("dialog.stil-file-preview a[download]");
        Assert.Equal("readme.md", download.GetAttribute("download"));
        Assert.StartsWith("data:text/markdown;base64,", download.GetAttribute("href"));
    }

    [Fact]
    public void AnImageIsShownAndALargeFileIsNotRead()
    {
        using var context = Context();
        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.Folder, "/Photos")
            .Add(component => component.MaxPreviewSize, 1024));
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));

        Row(cut, "shop.png").Click();
        cut.WaitForAssertion(() => Assert.Equal("shop.png", cut.Find("img.stil-file-preview-image").GetAttribute("alt")));

        Row(cut, "big.bin").Click();
        cut.WaitForAssertion(() => Assert.Contains("This file is too large to preview.", cut.Find("dialog.stil-file-preview").TextContent));
        Assert.Empty(cut.FindAll("dialog.stil-file-preview a[download]"));
    }

    [Fact]
    public void WithoutPreviewOnlyOnOpenIsRaised()
    {
        using var context = Context();
        var opened = 0;
        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.Preview, false)
            .Add(component => component.OnOpen, _ => opened++));
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));

        Row(cut, "readme.md").Click();

        Assert.Equal(1, opened);
        Assert.Empty(cut.FindAll(".stil-file-preview-text"));
    }

    [Fact]
    public void TextsCanBeSet()
    {
        using var context = Context();

        var cut = Render(context, configure: parameters => parameters
            .Add(component => component.Label, "Documents")
            .Add(component => component.RootText, "Shared")
            .Add(component => component.SearchText, "Find"));

        Assert.Equal("Documents", cut.Find("section").GetAttribute("aria-label"));
        Assert.Equal(["Shared"], Crumbs(cut));
        Assert.Equal("Find", cut.Find("input[type=search]").GetAttribute("placeholder"));
    }

    /// <summary>A source whose first lists fail, to show the error and the retry.</summary>
    private sealed class FlakySource(IStilFileSource inner) : IStilFileSource
    {
        public int FailLists { get; set; }

        public Task<StilFileResult<IReadOnlyList<StilFileEntry>>> ListAsync(string folder, CancellationToken cancellationToken = default) =>
            FailLists-- > 0
                ? Task.FromResult(StilFileResult.Fail<IReadOnlyList<StilFileEntry>>(StilFileProblem.Failed, "Timeout"))
                : inner.ListAsync(folder, cancellationToken);

        public Task<StilFileResult<Stream>> OpenReadAsync(string path, CancellationToken cancellationToken = default) => inner.OpenReadAsync(path, cancellationToken);

        public Task<StilFileResult<StilFileEntry>> CreateFolderAsync(string folder, string name, CancellationToken cancellationToken = default) =>
            inner.CreateFolderAsync(folder, name, cancellationToken);

        public Task<StilFileResult<StilFileEntry>> RenameAsync(string path, string name, CancellationToken cancellationToken = default) =>
            inner.RenameAsync(path, name, cancellationToken);

        public Task<StilFileResult<StilFileEntry>> MoveAsync(string path, string folder, CancellationToken cancellationToken = default) =>
            inner.MoveAsync(path, folder, cancellationToken);

        public Task<StilFileResult> DeleteAsync(string path, CancellationToken cancellationToken = default) => inner.DeleteAsync(path, cancellationToken);

        public Task<StilFileResult<StilFileEntry>> UploadAsync(
            string folder, string name, Stream content, string? contentType = null, CancellationToken cancellationToken = default) =>
            inner.UploadAsync(folder, name, content, contentType, cancellationToken);
    }
}
