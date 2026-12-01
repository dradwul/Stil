using System.Text;

namespace Stil.Blazor.Tests;

/// <summary>
/// A folder on disk. Each test gets a folder of its own in the test's build output (not in the system's
/// Temp folder), with a sibling folder outside it that no path may reach, and removes both afterwards.
/// </summary>
public sealed class StilFolderFileSourceTests : IDisposable
{
    private readonly string _base = Path.Combine(AppContext.BaseDirectory, "file-source-tests", Guid.NewGuid().ToString("N"));
    private readonly string _root;
    private readonly string _outside;
    private readonly StilFolderFileSource _source;

    public StilFolderFileSourceTests()
    {
        _root = Directory.CreateDirectory(Path.Combine(_base, "files")).FullName;
        _outside = Directory.CreateDirectory(Path.Combine(_base, "secret")).FullName;
        File.WriteAllText(Path.Combine(_outside, "passwords.txt"), "not for you");

        Directory.CreateDirectory(Path.Combine(_root, "Invoices", "2026"));
        File.WriteAllText(Path.Combine(_root, "Invoices", "2026", "March.txt"), "Order 1043");
        Directory.CreateDirectory(Path.Combine(_root, "Photos"));
        File.WriteAllBytes(Path.Combine(_root, "Photos", "shop.png"), [1, 2, 3]);
        File.WriteAllText(Path.Combine(_root, "readme.md"), "# Files");
        _source = new StilFolderFileSource(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_base))
        {
            Directory.Delete(_base, recursive: true);
        }
    }

    private async Task<string[]> Names(string folder) => [.. (await _source.ListAsync(folder)).Value!.Select(entry => entry.Name)];

    private async Task<string> Read(string path)
    {
        var result = await _source.OpenReadAsync(path);
        Assert.True(result.Succeeded, result.Message);
        await using var stream = result.Value!;
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return await reader.ReadToEndAsync();
    }

    [Fact]
    public void TheFolderMustExist() =>
        Assert.Throws<DirectoryNotFoundException>(() => new StilFolderFileSource(Path.Combine(_base, "nope")));

    [Fact]
    public async Task ListsAndReads()
    {
        var top = await _source.ListAsync("/");

        Assert.True(top.Succeeded);
        Assert.Equal(["Invoices", "Photos", "readme.md"], top.Value!.Select(entry => entry.Name));
        Assert.True(top.Value![0].IsFolder);
        var readme = top.Value![2];
        Assert.Equal(new StilFileEntry("/readme.md", false, 7, readme.Modified, "text/markdown"), readme);
        Assert.Equal("Order 1043", await Read("/Invoices/2026/March.txt"));
        Assert.Equal(StilFileProblem.NotFound, (await _source.ListAsync("/Nope")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await _source.OpenReadAsync("/Invoices")).Problem);
    }

    [Theory]
    [InlineData("/../secret")]
    [InlineData("/../secret/passwords.txt")]
    [InlineData("../secret/passwords.txt")]
    [InlineData("/Invoices/../../secret/passwords.txt")]
    [InlineData("/./readme.md")]
    [InlineData("/..\\secret\\passwords.txt")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("/C:/Windows/win.ini")]
    [InlineData("//server/share")]
    [InlineData("/readme.md:secret")]
    [InlineData("/CON")]
    [InlineData("/nul.txt")]
    [InlineData("/readme.md.")]
    [InlineData("/readme.md ")]
    public async Task NoPathLeavesTheFolder(string path)
    {
        var list = await _source.ListAsync(path);
        var read = await _source.OpenReadAsync(path);

        Assert.False(list.Succeeded);
        Assert.False(read.Succeeded);
        Assert.Contains(read.Problem, new StilFileProblem?[] { StilFileProblem.InvalidName, StilFileProblem.NotAllowed, StilFileProblem.NotFound });
        Assert.True(File.Exists(Path.Combine(_outside, "passwords.txt")));
    }

    [Theory]
    [InlineData("CON")]
    [InlineData("com1")]
    [InlineData("LPT9.txt")]
    [InlineData("aux.tar.gz")]
    [InlineData("a:b")]
    [InlineData("a*b")]
    [InlineData("a?b")]
    [InlineData("a<b>")]
    [InlineData("a|b")]
    [InlineData("quote\"")]
    [InlineData("dot.")]
    [InlineData("space ")]
    [InlineData("..")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    public async Task NamesTheDiskWouldTreatSpeciallyAreRefused(string name)
    {
        Assert.False(StilFolderFileSource.IsSafeName(name));
        Assert.Equal(StilFileProblem.InvalidName, (await _source.CreateFolderAsync("/", name)).Problem);
        Assert.Equal(StilFileProblem.InvalidName, (await _source.UploadAsync("/", name, new MemoryStream([1]))).Problem);
        Assert.Equal(StilFileProblem.InvalidName, (await _source.RenameAsync("/readme.md", name)).Problem);
        Assert.Equal(["Invoices", "Photos", "readme.md"], await Names("/"));
    }

    [Theory]
    [InlineData("Faktura för mars.pdf")]
    [InlineData("console.log")]
    [InlineData("CONTRACT.md")]
    [InlineData(".hidden")]
    [InlineData("a..b")]
    public void OrdinaryNamesAreSafe(string name) => Assert.True(StilFolderFileSource.IsSafeName(name));

    [Fact]
    public async Task CreatesRenamesMovesAndDeletes()
    {
        var created = await _source.CreateFolderAsync("/Invoices", "2027");
        Assert.True(created.Succeeded);
        Assert.Equal(new StilFileEntry("/Invoices/2027", true, null, created.Value!.Modified), created.Value);
        Assert.True(Directory.Exists(Path.Combine(_root, "Invoices", "2027")));

        Assert.True((await _source.RenameAsync("/Invoices", "Bills")).Succeeded);
        Assert.Equal("Order 1043", await Read("/Bills/2026/March.txt"));

        Assert.True((await _source.MoveAsync("/readme.md", "/Bills/2026")).Succeeded);
        Assert.Equal(["March.txt", "readme.md"], await Names("/Bills/2026"));

        Assert.True((await _source.DeleteAsync("/Bills")).Succeeded);
        Assert.Equal(["Photos"], await Names("/"));
        Assert.False(Directory.Exists(Path.Combine(_root, "Bills")));
    }

    [Fact]
    public async Task RenamesToAnotherCaseOfTheSameName()
    {
        var renamed = await _source.RenameAsync("/readme.md", "README.md");

        Assert.True(renamed.Succeeded, renamed.Message);
        Assert.Contains("README.md", await Names("/"));
    }

    [Fact]
    public async Task RefusesWhatWouldClashOrBreakTheTree()
    {
        Assert.Equal(StilFileProblem.AlreadyExists, (await _source.CreateFolderAsync("/", "Photos")).Problem);
        Assert.Equal(StilFileProblem.AlreadyExists, (await _source.RenameAsync("/readme.md", "Photos")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.MoveAsync("/Invoices", "/Invoices/2026")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await _source.MoveAsync("/readme.md", "/Nope")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.RenameAsync("/", "Top")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.DeleteAsync("/")).Problem);
        Assert.Equal(StilFileProblem.NotFound, (await _source.DeleteAsync("/nope.txt")).Problem);
        Assert.Equal(StilFileProblem.InvalidName, (await _source.MoveAsync("/readme.md", "/../secret")).Problem);
        Assert.Equal(["Invoices", "Photos", "readme.md"], await Names("/"));
    }

    [Fact]
    public async Task UploadsAFileWithoutReplacingOne()
    {
        var uploaded = await _source.UploadAsync("/Photos", "logo.svg", new MemoryStream("<svg/>"u8.ToArray()));

        Assert.True(uploaded.Succeeded, uploaded.Message);
        Assert.Equal(new StilFileEntry("/Photos/logo.svg", false, 6, uploaded.Value!.Modified, "image/svg+xml"), uploaded.Value);
        Assert.Equal("<svg/>", await Read("/Photos/logo.svg"));

        var again = await _source.UploadAsync("/", "readme.md", new MemoryStream([1, 2]));
        Assert.Equal(StilFileProblem.AlreadyExists, again.Problem);
        Assert.Equal("# Files", await Read("/readme.md"));
    }

    [Fact]
    public async Task AnUploadOverTheLimitLeavesNothingBehind()
    {
        _source.MaxFileSize = 4;

        Assert.True((await _source.UploadAsync("/", "small.bin", new MemoryStream([1, 2, 3, 4]))).Succeeded);
        var large = await _source.UploadAsync("/", "large.bin", new MemoryStream(new byte[200_000]));

        Assert.Equal(StilFileProblem.TooLarge, large.Problem);
        Assert.False(File.Exists(Path.Combine(_root, "large.bin")));
    }

    [Fact]
    public async Task AnUploadMustHaveAnAllowedExtension()
    {
        _source.AllowedExtensions = [".pdf", ".PNG"];

        Assert.True((await _source.UploadAsync("/", "scan.png", new MemoryStream([1]))).Succeeded);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.UploadAsync("/", "run.exe", new MemoryStream([1]))).Problem);
        Assert.False(File.Exists(Path.Combine(_root, "run.exe")));
    }

    [Fact]
    public async Task AReadOnlyFolderRefusesEveryChange()
    {
        _source.ReadOnly = true;

        Assert.Equal(StilFileProblem.NotAllowed, (await _source.CreateFolderAsync("/", "New")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.RenameAsync("/readme.md", "new.md")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.MoveAsync("/readme.md", "/Photos")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.DeleteAsync("/readme.md")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.UploadAsync("/", "a.txt", new MemoryStream([1]))).Problem);
        Assert.Equal("# Files", await Read("/readme.md"));
    }

    /// <summary>
    /// A link inside the folder that points outside it. Creating links is left to GitHub Actions: on a
    /// managed computer, security software may object to a test that makes them.
    /// </summary>
    [CiFact]
    public async Task ALinkThatPointsOutsideIsNotFollowed()
    {
        Directory.CreateSymbolicLink(Path.Combine(_root, "escape"), _outside);
        File.CreateSymbolicLink(Path.Combine(_root, "passwords.txt"), Path.Combine(_outside, "passwords.txt"));

        Assert.Equal(["Invoices", "Photos", "readme.md"], await Names("/"));
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.ListAsync("/escape")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.OpenReadAsync("/escape/passwords.txt")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.OpenReadAsync("/passwords.txt")).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.UploadAsync("/escape", "new.txt", new MemoryStream([1]))).Problem);
        Assert.Equal(StilFileProblem.NotAllowed, (await _source.DeleteAsync("/escape/passwords.txt")).Problem);
        Assert.True(File.Exists(Path.Combine(_outside, "passwords.txt")));
        Assert.False(File.Exists(Path.Combine(_outside, "new.txt")));

        // Deleting a folder with a link in it removes the link, not what it points to.
        Directory.CreateSymbolicLink(Path.Combine(_root, "Photos", "escape"), _outside);
        Assert.True((await _source.DeleteAsync("/Photos")).Succeeded);
        Assert.True(File.Exists(Path.Combine(_outside, "passwords.txt")));
    }
}

/// <summary>A test that runs only on GitHub Actions and is skipped elsewhere.</summary>
public sealed class CiFactAttribute : FactAttribute
{
    public CiFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
        {
            Skip = "Makes symbolic links, so it runs only on GitHub Actions (GITHUB_ACTIONS=true).";
        }
    }
}
