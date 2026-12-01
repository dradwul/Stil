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
        context.SetRendererInfo(new RendererInfo("Server", isInteractive: true));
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

    // ----- Changing files ------------------------------------------------------------------------

    private static IElement Button(IRenderedComponent<StilFileManager> cut, string text) =>
        cut.FindAll(".stil-file-manager-toolbar button").Single(button => button.TextContent.Trim() == text);

    private static string[] ToolbarActions(IRenderedComponent<StilFileManager> cut) =>
        [.. cut.FindAll(".stil-file-manager-actions button").Select(button => button.TextContent.Trim())];

    private static void Select(IRenderedComponent<StilFileManager> cut, string name) =>
        Row(cut, name).QuerySelector("input[type=checkbox]")!.Change(true);

    private static IElement Dialog(IRenderedComponent<StilFileManager> cut) => cut.Find("dialog.stil-file-manager-dialog");

    private static void Submit(IRenderedComponent<StilFileManager> cut) => Dialog(cut).QuerySelector("form")!.Submit();

    private static IRenderedComponent<StilFileManager> Ready(BunitContext context, IStilFileSource? source = null,
        Action<ComponentParameterCollectionBuilder<StilFileManager>>? configure = null)
    {
        var cut = Render(context, source, configure);
        cut.WaitForAssertion(() => Assert.NotEmpty(Rows(cut)));
        return cut;
    }

    [Fact]
    public void TheToolbarShowsWhatTheUserMayDo()
    {
        using var context = Context();

        var all = Ready(context);
        Assert.Equal(["New folder", "Upload"], ToolbarActions(all));
        Select(all, "readme.md");
        Assert.Equal("1 selected", all.Find(".stil-file-manager-selected").TextContent);
        Assert.Equal(["Rename", "Move to", "Download", "Delete"], ToolbarActions(all));
        Select(all, "Photos");
        Assert.Equal(["Move to", "Delete"], ToolbarActions(all));

        var readOnly = Ready(context, configure: parameters => parameters.Add(component => component.ReadOnly, true));
        Assert.Empty(readOnly.FindAll(".stil-file-manager-actions"));
        Select(readOnly, "readme.md");
        Assert.Equal(["Download"], ToolbarActions(readOnly));

        var browseOnly = Ready(context, configure: parameters => parameters.Add(component => component.Actions, StilFileActions.None));
        Assert.Empty(browseOnly.FindAll(".stil-file-manager-actions"));
        Assert.Empty(browseOnly.FindAll(".stil-file-manager-files input[type=checkbox]"));
    }

    [Fact]
    public void CreatesAFolder()
    {
        using var context = Context();
        var cut = Ready(context);

        Button(cut, "New folder").Click();
        Assert.Equal("New folder", Dialog(cut).QuerySelector(".stil-dialog-title")!.TextContent.Trim());
        Dialog(cut).QuerySelector("input")!.Change("Reports");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Contains("Reports", Rows(cut)));
        Assert.Equal("“Reports” created.", cut.Find(".stil-file-manager-files [role=status]").TextContent);
        cut.WaitForAssertion(() => Assert.Contains("Reports", TreeNames(cut)));
    }

    [Fact]
    public void ANameThatIsTakenOrNotValidKeepsTheDialogOpen()
    {
        using var context = Context();
        var cut = Ready(context);

        Button(cut, "New folder").Click();
        Dialog(cut).QuerySelector("input")!.Change("invoices");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal("Something with that name is already here.", Dialog(cut).QuerySelector("[role=alert]")!.TextContent));
        Assert.Equal("true", Dialog(cut).QuerySelector("input")!.GetAttribute("aria-invalid"));

        Dialog(cut).QuerySelector("input")!.Change("a/b");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal("That name is not allowed.", Dialog(cut).QuerySelector("[role=alert]")!.TextContent));
        Assert.Equal(["Empty", "Invoices", "Photos", "readme.md"], Rows(cut));
    }

    [Fact]
    public void RenamesTheSelectedFile()
    {
        using var context = Context();
        var cut = Ready(context);
        Select(cut, "readme.md");

        Button(cut, "Rename").Click();
        Assert.Equal("readme.md", Dialog(cut).QuerySelector("input")!.GetAttribute("value"));
        Dialog(cut).QuerySelector("input")!.Change("notes.md");
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal(["Empty", "Invoices", "Photos", "notes.md"], Rows(cut)));
        Assert.Equal("Renamed to “notes.md”.", cut.Find(".stil-file-manager-files [role=status]").TextContent);
        // The selection is cleared, so the toolbar offers New folder and Upload again.
        Assert.Equal(["New folder", "Upload"], ToolbarActions(cut));
    }

    [Fact]
    public void DeletesTheSelectionAfterAConfirmation()
    {
        using var context = Context();
        var cut = Ready(context);
        Select(cut, "readme.md");
        Select(cut, "Empty");

        cut.Find(".stil-file-manager-files").KeyDown(new KeyboardEventArgs { Key = "Delete" });

        Assert.Equal("2 items will be deleted.", Dialog(cut).QuerySelector("p")!.TextContent);
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal(["Invoices", "Photos"], Rows(cut)));
        Assert.Equal("2 deleted.", cut.Find(".stil-file-manager-files [role=status]").TextContent);
    }

    [Fact]
    public void TheDeleteConfirmationNamesAFolder()
    {
        using var context = Context();
        var cut = Ready(context);
        Select(cut, "Invoices");

        Button(cut, "Delete").Click();

        Assert.Equal("The folder “Invoices” and everything in it will be deleted.", Dialog(cut).QuerySelector("p")!.TextContent);
        Assert.Contains("stil-btn-danger", Dialog(cut).QuerySelector("button[type=submit]")!.ClassList);
    }

    [Fact]
    public void MovesWithTheMoveToDialog()
    {
        using var context = Context();
        var cut = Ready(context);
        Select(cut, "readme.md");

        Button(cut, "Move to").Click();
        Assert.True(Dialog(cut).QuerySelector("button[type=submit]")!.HasAttribute("disabled"));
        cut.WaitForAssertion(() => Assert.NotNull(Dialog(cut).QuerySelectorAll(".stil-tree-row").SingleOrDefault(row => row.TextContent.Trim() == "Photos")));
        Dialog(cut).QuerySelectorAll(".stil-tree-row").Single(row => row.TextContent.Trim() == "Photos").Click();
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal(["Empty", "Invoices", "Photos"], Rows(cut)));
        Assert.Equal("Moved to Photos.", cut.Find(".stil-file-manager-files [role=status]").TextContent);
    }

    [Fact]
    public async Task MovesByDraggingOntoAFolderInTheTree()
    {
        using var context = Context();
        var source = Sample();
        var cut = Ready(context, source);
        cut.WaitForAssertion(() => Assert.Contains("Photos", TreeNames(cut)));

        var name = Row(cut, "readme.md").QuerySelector(".stil-file-manager-name")!;
        Assert.Equal("true", name.GetAttribute("draggable"));
        Assert.Equal("/readme.md", name.GetAttribute("data-stil-drag"));
        name.DragStart();
        var photos = cut.FindAll(".stil-file-manager-tree .stil-tree-label > span").Single(label => label.TextContent == "Photos");
        photos.DragEnter();
        Assert.Contains("stil-file-manager-drop-target", cut.FindAll(".stil-file-manager-tree .stil-tree-label > span").Single(label => label.TextContent == "Photos").ClassList);
        cut.FindAll(".stil-file-manager-tree .stil-tree-label > span").Single(label => label.TextContent == "Photos").Drop();

        cut.WaitForAssertion(() => Assert.DoesNotContain("readme.md", Rows(cut)));
        Assert.Contains("readme.md", (await source.ListAsync("/Photos")).Value!.Select(entry => entry.Name));
    }

    [Fact]
    public void ARefusedChangeIsListedInTheFiles()
    {
        using var context = Context();
        var source = Sample();
        source.ReadOnly = true;
        var cut = Ready(context, source);
        Select(cut, "readme.md");
        Select(cut, "Empty");

        Button(cut, "Delete").Click();
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal(
            ["Empty: That is not allowed here.", "readme.md: That is not allowed here."],
            cut.FindAll(".stil-file-manager-files .stil-alert div").Select(line => line.TextContent).Order()));
        Assert.Equal(["Empty", "Invoices", "Photos", "readme.md"], Rows(cut));
    }

    [Fact]
    public void UploadsWithTheUploadDialog()
    {
        using var context = Context();
        var cut = Render(context, configure: parameters => parameters.Add(component => component.Folder, "/Empty"));
        cut.WaitForAssertion(() => Assert.Equal("This folder is empty.", cut.Find(".stil-file-manager-state").TextContent));

        Button(cut, "Upload").Click();
        Assert.True(Dialog(cut).QuerySelector("button[type=submit]")!.HasAttribute("disabled"));
        cut.FindComponent<Microsoft.AspNetCore.Components.Forms.InputFile>().UploadFiles(
            InputFileContent.CreateFromText("Hello", "hello.txt", contentType: "text/plain"),
            InputFileContent.CreateFromText("World", "world.txt", contentType: "text/plain"));
        Submit(cut);

        cut.WaitForAssertion(() => Assert.Equal(["hello.txt", "world.txt"], Rows(cut)));
        Assert.Equal("2 uploaded.", cut.Find(".stil-file-manager-files [role=status]").TextContent);
    }

    [Fact]
    public void UploadsFilesDroppedOnTheFiles()
    {
        using var context = Context();
        var cut = Ready(context);

        cut.Find(".stil-file-manager-files").DragEnter(new DragEventArgs { DataTransfer = new DataTransfer { Types = ["Files"] } });

        Assert.Equal("Drop the files to upload them here.", cut.Find(".stil-file-manager-drop span").TextContent);
        cut.FindComponents<Microsoft.AspNetCore.Components.Forms.InputFile>().Single().UploadFiles(
            InputFileContent.CreateFromText("Hello", "dropped.txt", contentType: "text/plain"));

        cut.WaitForAssertion(() => Assert.Contains("dropped.txt", Rows(cut)));
        Assert.Empty(cut.FindAll(".stil-file-manager-drop"));
        Assert.Equal("dropped.txt uploaded.", cut.Find(".stil-file-manager-files [role=status]").TextContent);
    }

    [Fact]
    public void DraggingAFileDoesNotOfferTheUploadDrop()
    {
        using var context = Context();
        var cut = Ready(context);

        cut.Find(".stil-file-manager-files").DragEnter(new DragEventArgs { DataTransfer = new DataTransfer { Types = ["text/plain"] } });

        Assert.Empty(cut.FindAll(".stil-file-manager-drop"));
    }

    [Fact]
    public void DownloadsTheSelectedFile()
    {
        using var context = Context();
        var module = context.JSInterop.SetupModule("./_content/Stil/stil.js");
        module.SetupVoid("downloadFile", _ => true);
        var cut = Ready(context);
        Select(cut, "readme.md");

        Button(cut, "Download").Click();

        cut.WaitForState(() => module.Invocations["downloadFile"].Count == 1);
        var arguments = module.Invocations["downloadFile"][0].Arguments;
        Assert.Equal("readme.md", arguments[0]);
        Assert.Equal("text/markdown", arguments[1]);
        Assert.Equal("# Files"u8.ToArray(), (byte[])arguments[2]!);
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
