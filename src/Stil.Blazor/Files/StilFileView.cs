namespace Stil.Blazor.Components;

/// <summary>How <c>StilFileManager</c> shows the files of a folder.</summary>
public enum StilFileView
{
    /// <summary>A list with the name, size and modified time, sortable, with selection.</summary>
    List,

    /// <summary>Tiles with an icon, or a thumbnail for an image.</summary>
    Tiles,
}
