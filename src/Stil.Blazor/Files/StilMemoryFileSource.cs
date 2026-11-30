namespace Stil.Blazor;

/// <summary>
/// Files kept in memory, for demos, docs and tests, and the reference for how an <see cref="IStilFileSource"/>
/// behaves. Names are compared without regard to case, as on Windows and macOS, so <c>Report.pdf</c> and
/// <c>report.pdf</c> cannot both be in a folder. Everything is lost when the app stops.
/// </summary>
public sealed class StilMemoryFileSource : IStilFileSource
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, Item> _items = new(StringComparer.OrdinalIgnoreCase);
    private readonly TimeProvider _time;

    /// <summary>Creates an empty source with only the top folder.</summary>
    /// <param name="time">The clock for the modified times; the system clock by default.</param>
    public StilMemoryFileSource(TimeProvider? time = null)
    {
        _time = time ?? TimeProvider.System;
        _items[StilFilePath.Root] = new Item(StilFilePath.Root, null, _time.GetUtcNow(), null);
    }

    /// <summary>Refuses every change with <see cref="StilFileProblem.NotAllowed"/>; listing and reading still work.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>The largest file an upload may be, in bytes, or null for no limit.</summary>
    public long? MaxFileSize { get; set; }

    /// <summary>Adds a folder, and the folders above it, for setting up the source.</summary>
    /// <exception cref="ArgumentException">The path is not valid, or a file is in the way.</exception>
    public StilMemoryFileSource AddFolder(string path)
    {
        lock (_lock)
        {
            EnsureFolder(Valid(path));
        }

        return this;
    }

    /// <summary>Adds or replaces a file, and the folders above it, for setting up the source.</summary>
    /// <exception cref="ArgumentException">The path is not valid, or a folder is in the way.</exception>
    public StilMemoryFileSource AddFile(string path, byte[] content, string? contentType = null, DateTimeOffset? modified = null)
    {
        ArgumentNullException.ThrowIfNull(content);
        var file = Valid(path);
        if (file == StilFilePath.Root)
        {
            throw new ArgumentException("The top folder cannot be a file.", nameof(path));
        }

        lock (_lock)
        {
            EnsureFolder(StilFilePath.FolderOf(file));
            if (_items.TryGetValue(file, out var existing) && existing.IsFolder)
            {
                throw new ArgumentException($"{file} is a folder.", nameof(path));
            }

            _items[file] = new Item(file, content.ToArray(), modified ?? _time.GetUtcNow(), contentType ?? StilFilePath.ContentTypeOf(file));
        }

        return this;
    }

    /// <summary>Adds or replaces a text file, as UTF-8, for setting up the source.</summary>
    public StilMemoryFileSource AddTextFile(string path, string text, string? contentType = null, DateTimeOffset? modified = null) =>
        AddFile(path, System.Text.Encoding.UTF8.GetBytes(text), contentType, modified);

    /// <inheritdoc />
    public Task<StilFileResult<IReadOnlyList<StilFileEntry>>> ListAsync(string folder, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            if (Folder(folder) is not { } path)
            {
                return Done(StilFileResult.Fail<IReadOnlyList<StilFileEntry>>(StilFileProblem.NotFound, $"There is no folder {folder}."));
            }

            IReadOnlyList<StilFileEntry> entries = [.. _items.Values
                .Where(item => item.Path != StilFilePath.Root && StilFilePath.FolderOf(item.Path).Equals(path, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(item => item.IsFolder)
                .ThenBy(item => StilFilePath.NameOf(item.Path), StringComparer.CurrentCultureIgnoreCase)
                .Select(item => item.Entry)];
            return Done(StilFileResult.Ok(entries));
        }
    }

    /// <inheritdoc />
    public Task<StilFileResult<Stream>> OpenReadAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            return Done(Find(path) is { IsFolder: false } item
                ? StilFileResult.Ok<Stream>(new MemoryStream(item.Content!, writable: false))
                : StilFileResult.Fail<Stream>(StilFileProblem.NotFound, $"There is no file {path}."));
        }
    }

    /// <inheritdoc />
    public Task<StilFileResult<StilFileEntry>> CreateFolderAsync(string folder, string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            if (Refused<StilFileEntry>(folder, name, out var refusal, out var path))
            {
                return Done(refusal);
            }

            var item = _items[path] = new Item(path, null, _time.GetUtcNow(), null);
            return Done(StilFileResult.Ok(item.Entry));
        }
    }

    /// <inheritdoc />
    public Task<StilFileResult<StilFileEntry>> RenameAsync(string path, string name, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            if (ChangeRefused<StilFileEntry>(path) is { } refused)
            {
                return Done(refused);
            }

            var item = Find(path)!;
            var target = StilFilePath.Combine(StilFilePath.FolderOf(item.Path), name ?? "");
            // A new case of the same name is a rename, not a clash with itself.
            if (StilFilePath.IsValidName(name) && target.Equals(item.Path, StringComparison.OrdinalIgnoreCase))
            {
                return Done(StilFileResult.Ok(MoveItem(item, target).Entry));
            }

            if (Refused<StilFileEntry>(StilFilePath.FolderOf(item.Path), name, out var refusal, out _))
            {
                return Done(refusal);
            }

            return Done(StilFileResult.Ok(MoveItem(item, target).Entry));
        }
    }

    /// <inheritdoc />
    public Task<StilFileResult<StilFileEntry>> MoveAsync(string path, string folder, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            if (ChangeRefused<StilFileEntry>(path) is { } refused)
            {
                return Done(refused);
            }

            var item = Find(path)!;
            if (Folder(folder) is not { } destination)
            {
                return Done(StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotFound, $"There is no folder {folder}."));
            }

            if (destination.Equals(StilFilePath.FolderOf(item.Path), StringComparison.OrdinalIgnoreCase))
            {
                return Done(StilFileResult.Ok(item.Entry));
            }

            if (item.IsFolder && StilFilePath.IsInside(destination, item.Path))
            {
                return Done(StilFileResult.Fail<StilFileEntry>(StilFileProblem.NotAllowed, "A folder cannot go into itself."));
            }

            var target = StilFilePath.Combine(destination, StilFilePath.NameOf(item.Path));
            if (_items.ContainsKey(target))
            {
                return Done(StilFileResult.Fail<StilFileEntry>(StilFileProblem.AlreadyExists, $"{StilFilePath.NameOf(target)} is already in {destination}."));
            }

            return Done(StilFileResult.Ok(MoveItem(item, target).Entry));
        }
    }

    /// <inheritdoc />
    public Task<StilFileResult> DeleteAsync(string path, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        lock (_lock)
        {
            if (ChangeRefused<StilFileEntry>(path) is { } refused)
            {
                return Task.FromResult(StilFileResult.Fail(refused.Problem!.Value, refused.Message));
            }

            var item = Find(path)!;
            foreach (var key in _items.Keys.Where(key => StilFilePath.IsInside(key, item.Path)).ToList())
            {
                _items.Remove(key);
            }

            return Task.FromResult(StilFileResult.Ok());
        }
    }

    /// <inheritdoc />
    public async Task<StilFileResult<StilFileEntry>> UploadAsync(
        string folder, string name, Stream content, string? contentType = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        lock (_lock)
        {
            if (Refused<StilFileEntry>(folder, name, out var refusal, out _))
            {
                return refusal;
            }
        }

        // Read outside the lock, and no further than the limit.
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (MaxFileSize is { } max && buffer.Length + read > max)
            {
                return StilFileResult.Fail<StilFileEntry>(StilFileProblem.TooLarge, $"{name} is larger than {max} bytes.");
            }

            buffer.Write(chunk, 0, read);
        }

        lock (_lock)
        {
            // Check again: the folder or the name may have changed while the file was read.
            if (Refused<StilFileEntry>(folder, name, out var refusal, out var path))
            {
                return refusal;
            }

            var item = _items[path] = new Item(path, buffer.ToArray(), _time.GetUtcNow(), contentType ?? StilFilePath.ContentTypeOf(name));
            return StilFileResult.Ok(item.Entry);
        }
    }

    private sealed record Item(string Path, byte[]? Content, DateTimeOffset Modified, string? ContentType)
    {
        public bool IsFolder => Content is null;

        public StilFileEntry Entry => new(Path, IsFolder, Content?.LongLength, Modified, ContentType);
    }

    private static Task<T> Done<T>(T result) => Task.FromResult(result);

    private static string Valid(string path) =>
        StilFilePath.Normalize(path) ?? throw new ArgumentException($"\"{path}\" is not a valid path.", nameof(path));

    private Item? Find(string path) =>
        StilFilePath.Normalize(path) is { } normalized && _items.TryGetValue(normalized, out var item) ? item : null;

    // The stored path of a folder (in its stored case), or null when there is none.
    private string? Folder(string path) => Find(path) is { IsFolder: true } item ? item.Path : null;

    private void EnsureFolder(string path)
    {
        if (_items.TryGetValue(path, out var existing))
        {
            if (!existing.IsFolder)
            {
                throw new ArgumentException($"{path} is a file.", nameof(path));
            }

            return;
        }

        EnsureFolder(StilFilePath.FolderOf(path));
        _items[path] = new Item(path, null, _time.GetUtcNow(), null);
    }

    // Why a new name in a folder is refused, if it is; otherwise the new path.
    private bool Refused<T>(string folder, string? name, out StilFileResult<T> refusal, out string path)
    {
        path = "";
        if (ReadOnly)
        {
            refusal = StilFileResult.Fail<T>(StilFileProblem.NotAllowed, "The files cannot be changed.");
            return true;
        }

        if (!StilFilePath.IsValidName(name))
        {
            refusal = StilFileResult.Fail<T>(StilFileProblem.InvalidName, $"\"{name}\" is not a valid name.");
            return true;
        }

        if (Folder(folder) is not { } parent)
        {
            refusal = StilFileResult.Fail<T>(StilFileProblem.NotFound, $"There is no folder {folder}.");
            return true;
        }

        path = StilFilePath.Combine(parent, name!);
        if (_items.ContainsKey(path))
        {
            refusal = StilFileResult.Fail<T>(StilFileProblem.AlreadyExists, $"{name} is already in {parent}.");
            return true;
        }

        refusal = null!;
        return false;
    }

    // Why a change to an existing file or folder is refused, if it is.
    private StilFileResult<T>? ChangeRefused<T>(string path)
    {
        if (ReadOnly)
        {
            return StilFileResult.Fail<T>(StilFileProblem.NotAllowed, "The files cannot be changed.");
        }

        return Find(path) switch
        {
            null => StilFileResult.Fail<T>(StilFileProblem.NotFound, $"There is no file or folder {path}."),
            { Path: StilFilePath.Root } => StilFileResult.Fail<T>(StilFileProblem.NotAllowed, "The top folder cannot be changed."),
            _ => null,
        };
    }

    // Gives an item, and everything in it, a new path.
    private Item MoveItem(Item item, string target)
    {
        foreach (var inside in _items.Values.Where(other => StilFilePath.IsInside(other.Path, item.Path)).ToList())
        {
            _items.Remove(inside.Path);
            // As on a disk, a new name or folder does not change when a file was modified.
            var moved = inside with { Path = target + inside.Path[item.Path.Length..] };
            _items[moved.Path] = moved;
        }

        return _items[target];
    }
}
