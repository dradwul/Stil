namespace Stil.Blazor.Components;

/// <summary>
/// What a user may do in <c>StilFileManager</c>. The file manager shows only these; the source still has the
/// last word and refuses what it does not allow.
/// </summary>
[Flags]
public enum StilFileActions
{
    /// <summary>Browse, open and preview only.</summary>
    None = 0,

    /// <summary>Create a folder.</summary>
    CreateFolder = 1,

    /// <summary>Upload files, with the button or by dropping them on the files.</summary>
    Upload = 2,

    /// <summary>Give a file or folder another name.</summary>
    Rename = 4,

    /// <summary>Move files and folders, by dragging them onto a folder or with "Move to".</summary>
    Move = 8,

    /// <summary>Delete files and folders, after a confirmation.</summary>
    Delete = 16,

    /// <summary>Download a file.</summary>
    Download = 32,

    /// <summary>Everything.</summary>
    All = CreateFolder | Upload | Rename | Move | Delete | Download,
}
