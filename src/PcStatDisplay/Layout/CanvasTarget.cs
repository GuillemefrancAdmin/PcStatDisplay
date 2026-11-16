namespace PcStatDisplay.Layout;

/// <summary>
/// What a right-click on the canvas hit, carried in the <c>Tag</c> of the element: the Canvas menu shows that element's
/// actions first (card, free cell, line, or placeholder in an overview card). Nothing (the background) shows none.
/// </summary>
public abstract record CanvasTarget
{
    /// <summary>A card on the grid, by index.</summary>
    public sealed record Card(int Index) : CanvasTarget;
    /// <summary>A free grid cell.</summary>
    public sealed record Cell(int Col, int Row) : CanvasTarget;
    /// <summary>A free cell in the free area of a CPU / GPU card (card-relative).</summary>
    public sealed record InnerCell(int Index, int Col, int Row) : CanvasTarget;
    /// <summary>A reading placed in a CPU / GPU card, by its position in <see cref="GridCard.Inner"/>.</summary>
    public sealed record InnerCard(int Index, int Item) : CanvasTarget;
    /// <summary>A stat in the head of a CPU / GPU card (see <see cref="HeadStats"/>).</summary>
    public sealed record HeadSlot(int Index, int Stat) : CanvasTarget;
    /// <summary>A line (a separator in a gap), by its position in <see cref="CardGrid.Lines"/>.</summary>
    public sealed record Line(int Index) : CanvasTarget;
    /// <summary>The load gauge in the head of CPU / GPU card <paramref name="Index"/> (its own menu: ring or bar).</summary>
    public sealed record Gauge(int Index) : CanvasTarget;
}
