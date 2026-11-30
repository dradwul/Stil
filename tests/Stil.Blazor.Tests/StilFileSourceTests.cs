using System.Text;

namespace Stil.Blazor.Tests;

public class StilFileSourceTests
{
    private static readonly DateTimeOffset March = new(2026, 3, 14, 9, 30, 0, TimeSpan.Zero);

    private static StilMemoryFileSource Sample() => new StilMemoryFileSource()
        .AddFolder("/Invoices/2026")
        .AddTextFile("/Invoices/2026/March.txt", "Order 1043", modified: March)
        .AddFile("/Photos/shop.png", [1, 2, 3])
        .AddTextFile("/readme.md", "# Files");

    private static async Task<string[]> Names(IStilFileSource source, string folder) =>
        [.. (await source.ListAsync(folder)).Value!.Select(entry => entry.Name)];

    private static async Task<string> Read(IStilFileSource source, string path)
    {
        var result = await source.OpenReadAsync(path);
        Assert.True(result.Succeeded, result.Message);
        using var reader = new StreamReader(result.Value!, Encoding.UTF8);
        return await reader.ReadToEndAsync();
    }

    // ----- Paths and names ---------------------------------------------------------------------

    [Theory]
    [InlineData("March.pdf")]
    [InlineData("a..b")]
    [InlineData(".hidden")]
    [InlineData("Faktura för mars")]
    public void ValidNames(string name) => Assert.True(StilFilePath.IsValidName(name));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("tab\there")]
    [InlineData("line\nbreak")]
    public void InvalidNames(string? name) => Assert.False(StilFilePath.IsValidName(name));

    [Fact]
    public void ANameMayBeAtMost255Characters()
    {
        Assert.True(StilFilePath.IsValidName(new string('a', 255)));
        Assert.False(StilFilePath.IsValidName(new string('a', 256)));
    }

    [Theory]
    [InlineData(null, "/")]
    [InlineData("", "/")]
    [InlineData("/", "/")]
    [InlineData("/Invoices", "/Invoices")]
    [InlineData("Invoices/2026", "/Invoices/2026")]
    [InlineData("/a..b/c", "/a..b/c")]
    [InlineData("/Invoices/", null)]
    [InlineData("//Invoices", null)]
    [InlineData("/Invoices/../secret", null)]
    [InlineData("/Invoices/./2026", null)]
    [InlineData("/Invoices\\2026", null)]
    public void PathsHaveOneForm(string? path, string? normalized) => Assert.Equal(normalized, StilFilePath.Normalize(path));

    [Fact]
    public void PathParts()
    {
        Assert.Equal("/Invoices/March.pdf", StilFilePath.Combine("/Invoices", "March.pdf"));
        Assert.Equal("/March.pdf", StilFilePath.Combine("/", "March.pdf"));
        Assert.Equal("March.pdf", StilFilePath.NameOf("/Invoices/March.pdf"));
        Assert.Equal("", StilFilePath.NameOf("/"));
        Assert.Equal("/Invoices", StilFilePath.FolderOf("/Invoices/March.pdf"));
        Assert.Equal("/", StilFilePath.FolderOf("/Invoices"));
        Assert.Equal("/", StilFilePath.FolderOf("/"));

        Assert.True(StilFilePath.IsInside("/Invoices/2026/March.pdf", "/Invoices"));
        Assert.True(StilFilePath.IsInside("/invoices", "/Invoices"));
        Assert.True(StilFilePath.IsInside("/Anything", "/"));
        Assert.False(StilFilePath.IsInside("/Invoices2", "/Invoices"));

        Assert.Equal("image/png", StilFilePath.ContentTypeOf("shop.PNG"));
        Assert.Equal("application/pdf", StilFilePath.ContentTypeOf("March.pdf"));
        Assert.Null(StilFilePath.ContentTypeOf("data.bin"));
    }

    [Fact]
    public void AnEntryKnowsItsNameAndFolder()
    {
        var entry = new StilFileEntry("/Invoices/2026/March.pdf", IsFolder: false, Size: 2048);

        Assert.Equal("March.pdf", entry.Name);
        Assert.Equal("/Invoices/2026", entry.Folder);
    }

    // ----- The source in memory ----------------------------------------------------------------

    [Fact]
    public async Task ListsFoldersFirstThenFilesByName()
    {
        var source = Sample();

        var top = await source.ListAsync("/");

        Assert.True(top.Succeeded);
        Assert.Equal(["Invoices", "Photos", "readme.md"], top.Value!.Select(entry => entry.Name));
        Assert.True(top.Value![0].IsFolder);
        Assert.Null(top.Value![0].Size);

        var march = Assert.Single((await source.ListAsync("/Invoices/2026")).Value!);
        Assert.Equal(new StilFileEntry("/Invoices/2026/March.txt", false, 10, March, "text/plain"), march);
        Assert.Equal("image/png", (await source.ListAsync("/Photos")).Value![0].ContentType);
    }

    [Fact]
    public async Task FindsPathsWithoutRegardToCase()
    {
        var source = Sample();

        Assert.Equal(["2026"], await Names(source, "/invoices"));
        Assert.Equal("Order 1043", await Read(source, "/INVOICES/2026/march.txt"));
    }

    [Fact]
    public async Task AMissingFolderOrFileIsNotFound()
    {
        var source = Sample();

        Assert.Equal(StilFileProblem.NotFound, (await source.ListAsync("/Nope")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.ListAsync("/readme.md")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.ListAsync("/../etc")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.OpenReadAsync("/Invoices")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.OpenReadAsync("/nope.txt")).Problem);
    }

    [Fact]
    public async Task CreatesAFolder()
    {
        var source = Sample();

        var created = await source.CreateFolderAsync("/Invoices", "2027");

        Assert.True(created.Succeeded);
        Assert.Equal("/Invoices/2027", created.Value!.Path);
        Assert.True(created.Value.IsFolder);
        Assert.Equal(["2026", "2027"], await Names(source, "/Invoices"));
        Assert.Empty(await Names(source, "/Invoices/2027"));
    }

    [Fact]
    public async Task RefusesANewNameThatIsNotValidOrTaken()
    {
        var source = Sample();

        Assert.Equal(StilFileProblem.InvalidName, (await source.CreateFolderAsync("/", "../up")).Problem);
        Assert.Equal(StilFileProblem.InvalidName, (await source.CreateFolderAsync("/", " ")).Problem);
        Assert.Equal(StilFileProblem.AlreadyExists, (await source.CreateFolderAsync("/", "invoices")).Problem);
        Assert.Equal(StilFileProblem.AlreadyExists, (await source.CreateFolderAsync("/", "README.md")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.CreateFolderAsync("/Nope", "New")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.CreateFolderAsync("/readme.md", "New")).Problem);
        Assert.Equal(["Invoices", "Photos", "readme.md"], await Names(source, "/"));
    }

    [Fact]
    public async Task RenamesAFolderWithEverythingInIt()
    {
        var source = Sample();

        var renamed = await source.RenameAsync("/Invoices", "Bills");

        Assert.True(renamed.Succeeded);
        Assert.Equal("/Bills", renamed.Value!.Path);
        Assert.Equal(["Bills", "Photos", "readme.md"], await Names(source, "/"));
        Assert.Equal("Order 1043", await Read(source, "/Bills/2026/March.txt"));
        Assert.Equal(StilFileProblem.NotFound, (await source.OpenReadAsync("/Invoices/2026/March.txt")).Problem);

        // A file keeps when it was modified.
        Assert.Equal(March, (await source.ListAsync("/Bills/2026")).Value![0].Modified);
    }

    [Fact]
    public async Task RenamesToAnotherCaseOfTheSameName()
    {
        var source = Sample();

        var renamed = await source.RenameAsync("/readme.md", "README.md");

        Assert.True(renamed.Succeeded);
        Assert.Contains("README.md", await Names(source, "/"));
    }

    [Fact]
    public async Task RefusesARenameThatIsNotValidOrTaken()
    {
        var source = Sample();

        Assert.Equal(StilFileProblem.InvalidName, (await source.RenameAsync("/readme.md", "a/b")).Problem);
        Assert.Equal(StilFileProblem.AlreadyExists, (await source.RenameAsync("/readme.md", "Photos")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.RenameAsync("/nope.md", "new.md")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.RenameAsync("/", "Top")).Problem);
    }

    [Fact]
    public async Task MovesAFileOrFolder()
    {
        var source = Sample();

        var moved = await source.MoveAsync("/readme.md", "/Invoices");
        Assert.True(moved.Succeeded);
        Assert.Equal("/Invoices/readme.md", moved.Value!.Path);

        Assert.True((await source.MoveAsync("/Invoices/2026", "/Photos")).Succeeded);
        Assert.Equal(["2026", "shop.png"], await Names(source, "/Photos"));
        Assert.Equal("Order 1043", await Read(source, "/Photos/2026/March.txt"));

        // Into its own folder: nothing to do.
        Assert.True((await source.MoveAsync("/Photos/shop.png", "/Photos")).Succeeded);
    }

    [Fact]
    public async Task RefusesAMoveIntoItselfOrOntoATakenName()
    {
        var source = Sample().AddTextFile("/Photos/readme.md", "Another");

        Assert.Equal(StilFileProblem.NotAllowed, (await source.MoveAsync("/Invoices", "/Invoices/2026")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.MoveAsync("/Invoices", "/Invoices")).Problem);
        Assert.Equal(StilFileProblem.AlreadyExists, (await source.MoveAsync("/readme.md", "/Photos")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.MoveAsync("/readme.md", "/Nope")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.MoveAsync("/", "/Photos")).Problem);
        Assert.Equal("# Files", await Read(source, "/readme.md"));
    }

    [Fact]
    public async Task DeletesAFileOrAFolderWithEverythingInIt()
    {
        var source = Sample();

        Assert.True((await source.DeleteAsync("/readme.md")).Succeeded);
        Assert.True((await source.DeleteAsync("/Invoices")).Succeeded);

        Assert.Equal(["Photos"], await Names(source, "/"));
        Assert.Equal(StilFileProblem.NotFound, (await source.ListAsync("/Invoices/2026")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.DeleteAsync("/readme.md")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.DeleteAsync("/")).Problem);
    }

    [Fact]
    public async Task UploadsAFileWithoutReplacingOne()
    {
        var source = Sample();

        var uploaded = await source.UploadAsync("/Invoices", "April.txt", new MemoryStream("Order 1044"u8.ToArray()));

        Assert.True(uploaded.Succeeded);
        Assert.Equal(new StilFileEntry("/Invoices/April.txt", false, 10, uploaded.Value!.Modified, "text/plain"), uploaded.Value);
        Assert.Equal("Order 1044", await Read(source, "/Invoices/April.txt"));

        var again = await source.UploadAsync("/Invoices", "april.TXT", new MemoryStream([9]));
        Assert.Equal(StilFileProblem.AlreadyExists, again.Problem);
        Assert.Equal("Order 1044", await Read(source, "/Invoices/April.txt"));

        Assert.Equal(StilFileProblem.InvalidName, (await source.UploadAsync("/", "..", new MemoryStream([1]))).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await source.UploadAsync("/Nope", "a.txt", new MemoryStream([1]))).Problem);
    }

    [Fact]
    public async Task RefusesAnUploadLargerThanTheLimit()
    {
        var source = Sample();
        source.MaxFileSize = 4;

        Assert.True((await source.UploadAsync("/", "small.bin", new MemoryStream([1, 2, 3, 4]))).Succeeded);
        var large = await source.UploadAsync("/", "large.bin", new MemoryStream([1, 2, 3, 4, 5]));

        Assert.Equal(StilFileProblem.TooLarge, large.Problem);
        Assert.DoesNotContain("large.bin", await Names(source, "/"));
    }

    [Fact]
    public async Task AReadOnlySourceRefusesEveryChange()
    {
        var source = Sample();
        source.ReadOnly = true;

        Assert.Equal(StilFileProblem.NotAllowed, (await source.CreateFolderAsync("/", "New")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.RenameAsync("/readme.md", "new.md")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.MoveAsync("/readme.md", "/Photos")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.DeleteAsync("/readme.md")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await source.UploadAsync("/", "a.txt", new MemoryStream([1]))).Problem);

        // Listing and reading still work.
        Assert.Equal(["Invoices", "Photos", "readme.md"], await Names(source, "/"));
        Assert.Equal("# Files", await Read(source, "/readme.md"));
    }

    [Fact]
    public async Task ACancelledRequestThrows()
    {
        var source = Sample();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(() => source.ListAsync("/", cancelled.Token));
    }

    [Fact]
    public void SettingUpRefusesAPathThatIsNotValid()
    {
        var source = new StilMemoryFileSource();

        Assert.Throws<ArgumentException>(() => source.AddFolder("/a/../b"));
        Assert.Throws<ArgumentException>(() => source.AddTextFile("/", "text"));
        source.AddTextFile("/file.txt", "text");
        Assert.Throws<ArgumentException>(() => source.AddFolder("/file.txt/inside"));
    }

    [Fact]
    public void AResultSaysWhetherItWasDone()
    {
        var done = StilFileResult.Ok(42);
        var failed = StilFileResult.Fail<int>(StilFileProblem.NotAllowed, "No.");

        Assert.True(done.Succeeded);
        Assert.Equal(42, done.Value);
        Assert.Null(done.Problem);
        Assert.False(failed.Succeeded);
        Assert.Equal(StilFileProblem.NotAllowed, failed.Problem);
        Assert.Equal("No.", failed.Message);
        Assert.True(StilFileResult.Ok().Succeeded);
        Assert.Equal(StilFileProblem.Failed, StilFileResult.Fail(StilFileProblem.Failed).Problem);
    }
}
