namespace PcStatDisplay.Layout;

/// <summary>
/// A line: a separator that takes no cell, drawn in the gap between two rows (<see cref="Horizontal"/>) or two columns
/// of the grid. <see cref="Line"/> is the gap: line 1 is between row (or column) 1 and 2, up to the number of rows (or
/// columns) minus one. <see cref="Start"/> and <see cref="Length"/> are the columns (or rows) it runs along.
/// </summary>
public sealed record GridLine(bool Horizontal, int Line, int Start, int Length)
{
    public int End => Start + Length;

    /// <summary>True when these perpendicular line segments meet, including where one ends at the intersection.</summary>
    public bool Intersects(GridLine other) =>
        Horizontal != other.Horizontal &&
        other.Start < Line && Line <= other.End &&
        Start < other.Line && other.Line <= End;

    /// <summary>True if the line is between two rows (or columns) of a <paramref name="columns"/> × <paramref name="rows"/> grid and inside it.</summary>
    public bool Fits(int columns, int rows) =>
        Length >= 1 && Start >= 0 && Line >= 1 && (Horizontal ? Line < rows && End <= columns : Line < columns && End <= rows);

    /// <summary>The line fitted to a <paramref name="columns"/> × <paramref name="rows"/> grid: its gap and run clamped inside; null if the grid has no such gap.</summary>
    public GridLine? FittedTo(int columns, int rows)
    {
        int gaps = Horizontal ? rows - 1 : columns - 1, along = Horizontal ? columns : rows;
        if (gaps < 1) return null;
        int line = Math.Clamp(Line, 1, gaps), start = Math.Clamp(Start, 0, along - 1);
        return this with { Line = line, Start = start, Length = Math.Clamp(Length, 1, along - start) };
    }
}
