# Proposal

## Why

The grid's cells are big (about 133 × 109–125 px, 9 × 3). A card can only grow or move in large steps, and every free cell is a large empty block. The user wants the canvas split into many more, smaller, square placeholders.

## What Changes

- **Smaller, square cells:** the grid uses cells of about 64 × 64 px (at least 62 px each way) with 6 px gaps, filling the space the bars leave:

  | Bars | Grid | Cell size |
  |---|---|---|
  | none | 18 × 5 | 64.3 × 72.8 |
  | header | 18 × 5 | 64.3 × 63.6 |
  | header + footer | 18 × 4 | |
  | vertical bar | 16 columns | |

  This is about 4× finer than today.
- **Readable at any size:** a reading needs about 130 px of width, so the smallest card is **2×1** cells and contents have new minimum sizes in cells:
  - **Single reading:**
    - 2×1: one line, as in the header bar (name, value, unit);
    - 2×2: the tile;
    - 4×3: a gauge for percentages.
  - **CPU / GPU overview:**
    - 2×1: load (one line);
    - 2×2: load tile;
    - 4×2: load and temperature;
    - 4×3: gauge with two stats;
    - 6×4: the full head.
  - **Fans, Storage and Network groups:** one item per 2×2 block (or per 2×1 in a one-row card), with "+N" when they don't all fit.
- **Placeholders in big overview cards:** the leftover area is split into 2×2 blocks (2×1 where only one row is left), each one placeholder.
- **Free cells:** each 64 px square shows a dashed outline with a "+" (the "Right-click to add" text no longer fits). Adding a card on a square places its top-left corner there, at the content's default size or the largest size that fits:
  - single reading: 2×2;
  - CPU / GPU overview: 6×4;
  - Fans: 8×4;
  - Storage: 8×4;
  - Network: 4×2.
- **Size menu:** every size from 2×1 to the grid size, grouped by rows, with sizes that don't fit disabled.
- **Default layout redrawn on the new grid:**
  - a header bar;
  - CPU, GPU 1 and GPU 2 overviews at 6×4 (full head);
  - under each, three 2×1 one-line cards (the same fans and drive temperatures as today).
- **Saved layouts converted:** a grid saved on the old 9 × 3 cells is converted when loaded, and the conversion is logged.
  - Columns are doubled.
  - Rows are scaled to the new row count and rounded to whole cells.
  - Each card keeps its content and placeholder readings.
  - Cards below 2×1 are grown, or dropped if there's no room.

  The saved grid then records the new cell size, so it is converted only once.

Assumptions (minor, recorded here):
- **Not exactly square:** cells fill the available area, so they are only nearly square (e.g. 64 × 73 without bars), rather than leaving an empty strip.
- **Bars unchanged:** they keep their own placeholders (6 per strip, tiles in the vertical bar).
- **Card placeholder order:** in converted overview cards, the placeholder readings keep their order but fill the new 2×2 / 2×1 blocks, so their positions can move.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-card-layout`:
  - "Card grid": square cells ≥ 62 px and 6 px gaps; minimum card size 2×1.
  - "Card contents": default sizes.
  - "Responsive card content": variant minimum sizes, and the new one-line variant.
  - "Placeholders in overview cards": 2×2 / 2×1 blocks.
  - "Resizing cards": sizes from 2×1.
  - "Adding, changing and removing cards": the "+" on free cells.
  - "Layout saved on lock": conversion of old grids; the default layout on the new grid.

Builds on `blank-canvas-and-bars` and `single-canvas-menu` (not archived yet). Archive them first.

## Impact

- `Layout/GridGeometry.cs`: minimum cell 62 × 62, gap 6, no maximum count. `Standard` is the header-bar geometry (18 × 5).
- `Layout/CardGrid.cs`:
  - a `CellVersion` marker;
  - `ConvertFromCoarse(rows)`;
  - `Default` redrawn;
  - minimum card size 2×1 in `Fits`, `Add`, `Resize` and `WithBounds`.
- `Layout/CardCatalog.cs`: new variant minimum sizes, the `line` variant, default sizes.
- `Controls/CardView.cs`, `CardVisuals.cs`: line variant (reusing `BarItem`), group items per 2×2 / 2×1 block, overview placeholders in blocks.
- `Controls/FreeCell.cs`: a compact "+" mode for small squares.
- `MainWindow`: the Size menu starts at 2×1. Loading converts old grids.
- `PanelSettings`: the grid's cell version is saved.
- Tests: geometry, conversion, minimum size, variants at every size, render tests (every content at its variant sizes with worst-case values, the default layout, the blank canvas with 90 "+" cells), editing tests.
- `README.md`.
