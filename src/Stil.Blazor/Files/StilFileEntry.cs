namespace Stil.Blazor;

/// <summary>A file or folder in an <see cref="IStilFileSource"/>.</summary>
/// <param name="Path">Where it is, such as <c>/Invoices/2026/March.pdf</c>. See <see cref="StilFilePath"/>.</param>
/// <param name="IsFolder">True for a folder.</param>
/// <param name="Size">A file's size in bytes, when the source knows it. Null for a folder.</param>
/// <param name="Modified">When it last changed, when the source knows it.</param>
/// <param name="ContentType">A file's media type, such as <c>image/png</c>, when the source knows it.</param>
public sealed record StilFileEntry(
    string Path,
    bool IsFolder,
    long? Size = null,
    DateTimeOffset? Modified = null,
    string? ContentType = null)
{
    /// <summary>The last part of the path: the file's or folder's name.</summary>
    public string Name => StilFilePath.NameOf(Path);

    /// <summary>The folder it is in; <c>/</c> for an entry at the top.</summary>
    public string Folder => StilFilePath.FolderOf(Path);
}
