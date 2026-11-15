namespace PcStatDisplay.Layout;

/// <summary>
/// Legacy reading separators: card-shaped elements retained for readings in saved layouts and former bars. New
/// dividers are <see cref="GridLine"/> values in the gaps and use no cells. Two legacy kinds:
/// <list type="bullet">
/// <item><see cref="Horizontal"/>: each reading covers whole columns and the full height, at least the smallest card
/// wide (3 Medium columns when added), shown on one line;</item>
/// <item><see cref="Vertical"/>: each reading covers whole rows and the full width, at least 2 Medium rows tall (a tile);
/// narrower than the smallest card, it holds no readings (a plain line).</item>
/// </list>
/// Readings are kept in <see cref="GridCard.Inner"/>, relative to the separator. Empty legacy separators are converted
/// to movable gap lines when a layout is loaded.
/// </summary>
public static class Separators
{
    public const string Horizontal = "separator.h", Vertical = "separator.v";

    public static bool Is(string? content) => content is Horizontal or Vertical;

    /// <summary>False for a vertical separator narrower than the smallest card (no room for a tile).</summary>
    public static bool HoldsReadings(GridCard separator) =>
        separator.Content != Vertical || separator.W >= CellScale.MinCard(separator.CellSize).W;

    /// <summary>The fewest cells a reading covers along a separator.</summary>
    public static int MinLength(bool horizontal, CellSize size) =>
        horizontal ? CellScale.MinCard(size).W : CellScale.Cells(size, 1, 2).H;

    /// <summary>The cells a new reading covers along a separator: 3 Medium columns (≈ 205 px), or 2 Medium rows.</summary>
    public static int NewLength(bool horizontal, CellSize size) =>
        horizontal ? CellScale.Cells(size, 3, 1).W : MinLength(false, size);
}
