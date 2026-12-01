namespace Stil.Blazor;

/// <summary>
/// The files of one folder on the server's disk, and everything below it, for <c>StilFileManager</c>.
/// No path can leave that folder: not with <c>..</c>, an absolute path, a name the operating system treats
/// specially (<c>CON</c>, <c>a:b</c>, a trailing dot), or a link. Links (symbolic links, junctions) are not
/// listed, and a path through one is refused. An upload never replaces a file.
/// </summary>
/// <remarks>
/// A web app shows these files to whoever can open its page. Do not point it at the server's own folders, and
/// put the page behind the app's own sign-in and rules: who may see, upload and delete what is the app's
/// decision, not this class's. Give each user or team a folder of its own, and turn off what they may not do
/// with <see cref="ReadOnly"/> here and <c>Actions</c> on the file manager.
/// </remarks>
public sealed class StilFolderFileSource : IStilFileSource
{
    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    private static readonly char[] InvalidCharacters = [.. Path.GetInvalidFileNameChars().Union(['<', '>', ':', '"', '|', '?', '*'])];

    private readonly string _root;
    private readonly StringComparison _comparison;

    /// <summary>The files of a folder that exists.</summary>
    /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
    public StilFolderFileSource(string folder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        var full = Path.GetFullPath(folder);
        if (!Directory.Exists(full))
        {
            throw new DirectoryNotFoundException($"There is no folder {full}.");
        }

        _root = Path.TrimEndingDirectorySeparator(full);
        // Windows and macOS compare names without regard to case; Linux does not.
        _comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
    }

    /// <summary>The folder on disk.</summary>
    public string Folder => _root;

    /// <summary>Refuses every change with <see cref="StilFileProblem.NotAllowed"/>; listing and reading still work.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>The largest file an upload may be, in bytes, or null for no limit.</summary>
    public long? MaxFileSize { get; set; }

    /// <summary>The extensions an upload may have, such as <c>.pdf</c> and <c>.png</c>, or null for any.</summary>
    public IReadOnlyCollection<string>? AllowedExtensions { get; set; }

    /// <summary>
    /// Whether a name is allowed on disk: a valid <see cref="StilFilePath"/> name that is not a device name
    /// such as <c>CON</c> or <c>nul.txt</c>, has none of <c>&lt;&gt;:"|?*</c>, and does not end with a dot or a space.
    /// </summary>
    public static bool IsSafeName(string? name) =>
        StilFilePath.IsValidName(name)
        && name!.IndexOfAny(InvalidCharacters) < 0
        && !name.EndsWith('.') && !name.EndsWith(' ')
        && !ReservedNames.Contains(name.Split('.')[0].TrimEnd());

    /// <inheritdoc />
    public Task<StilFileResult<IReadOnlyList<StilFileEntry>>> ListAsync(string folder, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Guard(() =>
        {
            if (Resolve<IReadOnlyList<StilFileEntry>>(folder, out var path, out var full) is { } refused)
            {
                return refused;
            }

            if (!Directory.Exists(full))
            {
                return StilFileResult.Fail<IReadOnlyList<StilFileEntry>>(StilFileProblem.NotFound, $"There is no folder {folder}.");
            }

            IReadOnlyList<StilFileEntry> entries = [.. new DirectoryInfo(full).EnumerateFileSystemInfos()
                .Where(info => !info.Attributes.HasFlag(FileAttributes.ReparsePoint) && IsSafeName(info.Name))
                .Select(info => EntryOf(StilFilePath.Combine(path, info.Name), info))
                .OrderByDescending(entry => entry.IsFolder)
                .ThenBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)];
            return StilFileResult.Ok(entries);
        }));
    }

    /// <inheritdoc />
    public Task<StilFileResult<Stream>> OpenReadAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Guard(() =>
        {
            if (Resolve<Stream>(path, out _, out var full) is { } refused)
            {
                return refused;
            }

            return File.Exists(full)
                ? StilFileResult.Ok<Stream>(new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
                : StilFileResult.Fail<Stream>(StilFileProblem.NotFound, $"There is no file {path}.");
        }));
    }

    /// <inheritdoc />
    public Task<StilFileResult<StilFileEntry>> CreateFolderAsync(string folder, string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Guard(() =>
        {
            if (NewName(folder, name, out var path, out var full) is { } refused)
            {
                return refused;
            }

            return StilFileResult.Ok(EntryOf(path, Directory.CreateDirectory(full)));
        }));
    }

    /// <inheritdoc />
    public Task<StilFileResult<StilFileEntry>> RenameAsync(string path, string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Guard(() =>
        {
            if (Existing(path, out var source, out var sourceFull) is { } refused)
            {
                return refused;
            }

            var folder = StilFilePath.FolderOf(source);
            var sameName = IsSafeName(name) && string.Equals(StilFilePath.NameOf(source), name, _comparison);
            // Another case of the same name is a rename, not a clash with itself.
            var check = sameName
                ? Resolve<StilFileEntry>(StilFilePath.Combine(folder, name), out var target, out var targetFull)
                : NewName(folder, name, out target, out targetFull);
            if (check is { } taken)
            {
                return taken;
            }

            MoveOnDisk(sourceFull, targetFull);
            return StilFileResult.Ok(EntryOf(target, Info(targetFull)));
        }));
    }

    /// <inheritdoc />
    public Task<StilFileResult<StilFileEntry>> MoveAsync(string path, string folder, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Guard(() =>
        {
            if (Existing(path, out var source, out var sourceFull) is { } refused)
            {
                return refused;
            }

            if (Resolve<StilFileEntry>(folder, out var destination, out var destinationFull) is { } outside)
            {
                return outside;
            }

            if (!Directory.Exists(destinationFull))
            {
                return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotFound, $"There is no folder {folder}.");
            }

            if (string.Equals(destination, StilFilePath.FolderOf(source), _comparison))
            {
                return StilFileResult.Ok(EntryOf(source, Info(sourceFull)));
            }

            if (Directory.Exists(sourceFull) && StilFilePath.IsInside(destination, source, _comparison))
            {
                return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotAllowed, "A folder cannot go into itself.");
            }

            if (NewName(destination, StilFilePath.NameOf(source), out var target, out var targetFull) is { } taken)
            {
                return taken;
            }

            MoveOnDisk(sourceFull, targetFull);
            return StilFileResult.Ok(EntryOf(target, Info(targetFull)));
        }));
    }

    /// <inheritdoc />
    public Task<StilFileResult> DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            if (Existing(path, out _, out var full) is { } refused)
            {
                return Task.FromResult(StilFileResult.Fail(refused.Problem!.Value, refused.Message));
            }

            if (Directory.Exists(full))
            {
                // A recursive delete removes links inside the folder without following them.
                Directory.Delete(full, recursive: true);
            }
            else
            {
                File.Delete(full);
            }

            return Task.FromResult(StilFileResult.Ok());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            var problem = Problem<bool>(exception);
            return Task.FromResult(StilFileResult.Fail(problem.Problem!.Value, problem.Message));
        }
    }

    /// <inheritdoc />
    public async Task<StilFileResult<StilFileEntry>> UploadAsync(
        string folder, string name, Stream content, string? contentType = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        string target, targetFull;
        try
        {
            if (NewName(folder, name, out target, out targetFull) is { } refused)
            {
                return refused;
            }
        }
        catch (Exception exception)
        {
            return Problem<StilFileEntry>(exception);
        }

        if (AllowedExtensions is { } allowed && !allowed.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase))
        {
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotAllowed, $"{name} is not a type that can be uploaded.");
        }

        FileStream file;
        try
        {
            // CreateNew: a file that appeared since the check is not replaced.
            file = new FileStream(targetFull, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        }
        catch (IOException) when (File.Exists(targetFull) || Directory.Exists(targetFull))
        {
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.AlreadyExists, $"{name} is already in {folder}.");
        }
        catch (Exception exception)
        {
            return Problem<StilFileEntry>(exception);
        }

        // From here the file is ours: whatever goes wrong, the part that was written is removed.
        var done = false;
        try
        {
            await using (file)
            {
                var chunk = new byte[81920];
                long written = 0;
                int read;
                while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
                {
                    written += read;
                    if (MaxFileSize is { } max && written > max)
                    {
                        return StilFileResult.Fail<StilFileEntry>(StilFileProblem.TooLarge, $"{name} is larger than {max} bytes.");
                    }

                    await file.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
                }
            }

            done = true;
            return StilFileResult.Ok(EntryOf(target, new FileInfo(targetFull)));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Problem<StilFileEntry>(exception);
        }
        finally
        {
            if (!done)
            {
                TryDelete(targetFull);
            }
        }
    }

    private StilFileEntry EntryOf(string path, FileSystemInfo info) => info is FileInfo file
        ? new StilFileEntry(path, false, file.Length, file.LastWriteTimeUtc, StilFilePath.ContentTypeOf(file.Name))
        : new StilFileEntry(path, true, null, info.LastWriteTimeUtc);

    private static FileSystemInfo Info(string full) => Directory.Exists(full) ? new DirectoryInfo(full) : new FileInfo(full);

    private static void MoveOnDisk(string from, string to)
    {
        if (Directory.Exists(from))
        {
            Directory.Move(from, to);
        }
        else
        {
            File.Move(from, to);
        }
    }

    private static void TryDelete(string full)
    {
        try
        {
            File.Delete(full);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    // The disk path of a path inside the folder, or why it is refused. Every part must be a safe name, the
    // result must be inside the folder, and no existing part may be a link.
    private StilFileResult<T>? Resolve<T>(string path, out string normalized, out string full)
    {
        normalized = StilFilePath.Normalize(path) ?? "";
        full = _root;
        if (normalized.Length == 0)
        {
            return StilFileResult.Fail<T>(StilFileProblem.InvalidName, $"\"{path}\" is not a valid path.");
        }

        foreach (var part in normalized.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (!IsSafeName(part))
            {
                return StilFileResult.Fail<T>(StilFileProblem.InvalidName, $"\"{part}\" is not a valid name.");
            }

            full = Path.Combine(full, part);
            if ((File.Exists(full) || Directory.Exists(full)) && File.GetAttributes(full).HasFlag(FileAttributes.ReparsePoint))
            {
                return StilFileResult.Fail<T>(StilFileProblem.NotAllowed, $"{normalized} goes through a link.");
            }
        }

        full = Path.GetFullPath(full);
        var inside = string.Equals(full, _root, _comparison) || full.StartsWith(_root + Path.DirectorySeparatorChar, _comparison);
        return inside ? null : StilFileResult.Fail<T>(StilFileProblem.NotAllowed, $"{path} is outside the folder.");
    }

    // A file or folder that exists and may be changed (not the top folder).
    private StilFileResult<StilFileEntry>? Existing(string path, out string normalized, out string full)
    {
        if (ReadOnly)
        {
            normalized = full = "";
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotAllowed, "The files cannot be changed.");
        }

        if (Resolve<StilFileEntry>(path, out normalized, out full) is { } refused)
        {
            return refused;
        }

        if (normalized == StilFilePath.Root)
        {
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotAllowed, "The top folder cannot be changed.");
        }

        return File.Exists(full) || Directory.Exists(full)
            ? null
            : StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotFound, $"There is no file or folder {path}.");
    }

    // A new name in a folder that exists, and is free.
    private StilFileResult<StilFileEntry>? NewName(string folder, string? name, out string path, out string full)
    {
        path = full = "";
        if (ReadOnly)
        {
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotAllowed, "The files cannot be changed.");
        }

        if (!IsSafeName(name))
        {
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.InvalidName, $"\"{name}\" is not a valid name.");
        }

        if (Resolve<StilFileEntry>(folder, out var parent, out var parentFull) is { } refused)
        {
            return refused;
        }

        if (!Directory.Exists(parentFull))
        {
            return StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotFound, $"There is no folder {folder}.");
        }

        if (Resolve<StilFileEntry>(StilFilePath.Combine(parent, name!), out path, out full) is { } outside)
        {
            return outside;
        }

        return File.Exists(full) || Directory.Exists(full)
            ? StilFileResult.Fail<StilFileEntry>(StilFileProblem.AlreadyExists, $"{name} is already in {parent}.")
            : null;
    }

    // Errors from the disk as problems: no access is NotAllowed, a missing part NotFound, the rest Failed.
    private static StilFileResult<T> Guard<T>(Func<StilFileResult<T>> action)
    {
        try
        {
            return action();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return Problem<T>(exception);
        }
    }

    private static StilFileResult<T> Problem<T>(Exception exception) => exception switch
    {
        UnauthorizedAccessException => StilFileResult.Fail<T>(StilFileProblem.NotAllowed, exception.Message),
        FileNotFoundException or DirectoryNotFoundException => StilFileResult.Fail<T>(StilFileProblem.NotFound, exception.Message),
        _ => StilFileResult.Fail<T>(StilFileProblem.Failed, exception.Message),
    };
}
