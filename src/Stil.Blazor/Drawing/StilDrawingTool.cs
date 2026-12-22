namespace Stil.Blazor.Components;

/// <summary>The tools of the drawing components. stil-drawing.js knows them by their names in lower case.</summary>
internal enum StilDrawingTool
{
    Select,
    Pen,
    Highlighter,
    Eraser,
    Arrow,
    Rectangle,
    Ellipse,
    Text,
    Marker
}

/// <summary>What undo and redo go back to: the shapes, and the picture beneath them, which a crop changes.</summary>
internal sealed record StilDrawingState(double Width, double Height, IReadOnlyList<StilDrawingShape> Shapes, string? Picture);
