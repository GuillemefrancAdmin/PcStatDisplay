# Proposal

## Why

The canvas grid has one fixed cell size: cells at least 62 × 62 px, which gives 18 × 5 dashed "+" placeholders under a header bar. Some layouts need fewer, larger placeholders, so cards line up without counting small cells. Others need a finer grid. The cell size, which is also the size of each free-cell placeholder, should be a setting rather than a constant.

## What Changes

- New **Canvas ▸ Cell size ▸** submenu with four presets: **Small**, **Medium** (today's 62 px, the default), **Large** and **Extra large**. The current one is checked. Like the other layout items, it is disabled while the panel is locked.
- Choosing a size rebuilds the grid at once. Free-cell placeholders take the new size, and existing cards are converted to the new cells at about the same place and size. Cards that no longer fit are shrunk or dropped, and each change is logged.
- Card sizes stay readable at every cell size. The cell counts in the spec (smallest card 2×1, variant minimums such as the 6×4 head, default sizes) are stated for Medium cells. At other sizes each becomes the fewest cells that cover the same pixel span. For example, the smallest card is 3×2 on Small cells, and the CPU head is 4×3 on Extra large cells.
- The default layout and the layout presets are authored on Medium cells. At another cell size they are converted the same way when applied.
- The cell size is saved with the layout when the panel is locked, and restored at start. Settings saved without a cell size load as Medium, so current layouts look the same.

## Capabilities

### New Capabilities
<!-- none -->

### Modified Capabilities
- `panel-card-layout`: the "Card grid" requirement gains a configurable cell size, and a new "Cell size" requirement covers the presets, the conversion of cell counts and the conversion of existing cards. "Layout saved on lock" also saves the cell size. "Canvas menu" gains the Cell size submenu. "Layout presets" keeps its exact-fit guarantee only on Medium cells.

## Impact

- `src/PcStatDisplay/Layout/GridGeometry.cs`, `CanvasGeometry.cs`: the minimum cell size becomes a parameter (a `CellSize` preset). The smallest card and the variant minimums are worked out for the geometry.
- `src/PcStatDisplay/Layout/CardCatalog.cs`, `CardGrid.cs`: variant minimums, default sizes and the 2×1 minimum are converted from Medium cells. A new conversion of a grid between cell sizes.
- `src/PcStatDisplay/Hosting/PanelSettings.cs`: a new saved `cellSize` field (missing means Medium).
- `src/PcStatDisplay/MainWindow.xaml.cs`, `PanelView.xaml.cs`, `Controls/CardView.cs`, `Controls/CardVisuals.cs`: the Cell size menu, and the geometry and minimum sizes passed through instead of constants.
- Tests in `tests/PcStatDisplay.Tests` (CardGrid, layout editing, presets, render tests).
- No change to the sensor service, the bars or the text-size rules.
