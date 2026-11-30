namespace Stil.Blazor;

/// <summary>
/// Where a file manager's files come from: memory (<see cref="StilMemoryFileSource"/>), a database, a folder
/// on disk or any other store. Paths follow <see cref="StilFilePath"/>. A source reports a refusal, a missing
/// file or a taken name with a failed <see cref="StilFileResult"/>, not an exception, and it has the last word:
/// it refuses what the user may not do, even if the file manager offered it.
/// </summary>
public interface IStilFileSource
{
    /// <summary>The files and folders in a folder.</summary>
    Task<StilFileResult<IReadOnlyList<StilFileEntry>>> ListAsync(string folder, CancellationToken cancellationToken = default);

    /// <summary>Opens a file to read. The caller disposes the stream.</summary>
    Task<StilFileResult<Stream>> OpenReadAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Creates a folder in a folder.</summary>
    Task<StilFileResult<StilFileEntry>> CreateFolderAsync(string folder, string name, CancellationToken cancellationToken = default);

    /// <summary>Gives a file or folder another name in the same folder.</summary>
    Task<StilFileResult<StilFileEntry>> RenameAsync(string path, string name, CancellationToken cancellationToken = default);

    /// <summary>Moves a file or folder into another folder, keeping its name.</summary>
    Task<StilFileResult<StilFileEntry>> MoveAsync(string path, string folder, CancellationToken cancellationToken = default);

    /// <summary>Deletes a file, or a folder with everything in it.</summary>
    Task<StilFileResult> DeleteAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>Saves a new file in a folder. A file with the name already there is not replaced.</summary>
    Task<StilFileResult<StilFileEntry>> UploadAsync(
        string folder, string name, Stream content, string? contentType = null, CancellationToken cancellationToken = default);
}
