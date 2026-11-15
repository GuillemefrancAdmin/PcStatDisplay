# Design

## Context

Today (after `blank-canvas-and-bars` and `single-canvas-menu`):
- **`GridGeometry.Fill(area)`:** picks columns and rows for cells ≥ 130 × 105 px, up to 9 × 3, with an 8 px gap. `CanvasGeometry.For(bars)` gives the grid area.
- **`CardGrid`:** has `Columns`/`Rows` (not saved), `WithBounds`, `Add` (default size, then smaller sizes down to 1×1), `Fits` and `Normalise`. `GridCard.Slots` holds overview placeholders, one per leftover cell.
- **`CardCatalog` variants (cells):**
  - overviews: load 1×1, load+temp 2×1, gauge 2×2, head 3×2;
  - readings: tile 1×1, gauge 2×2 (percentages);
  - groups: one tile per cell.
- **`CardView` / `CardVisuals`:** build a variant at its design size (the pixel span of its minimum cells, minus the title row) and scale it. `BarItem` draws a reading on one line for 48 px strips.
- **`FreeCell`:** a dashed outline with "Right-click to add".

## Goals / Non-Goals

**Goals:**
- Cells about 64 px square. Every content stays readable at its minimum size, so the minimum card is 2×1.
- Old 9 × 3 grids are converted, not lost.

**Non-Goals:**
- Changing the bars.
- Changing the text-size rules.
- Free (non-grid) positioning.

## Decisions

### Geometry
- **Cell rule:** `GridGeometry.Gap = 6` and `MinCellW = MinCellH = 62`, with no maximum. `Fill(area)` uses cols = ⌊(W + 6) / 68⌋ and rows = ⌊(H + 6) / 68⌋, with cells filling the area.
- **Results:** none: 18 × 5 (64.3 × 72.8); header: 18 × 5 (64.3 × 63.6); header + footer: 18 × 4 (64.3 × 69.5); vertical bar: 16 × 5 or 16 × 4 (63.2 wide).
- **`Standard`:** the header-bar geometry (18 × 5).
- **Minimum card:** `GridGeometry.MinCardW = 2`, `MinCardH = 1`.
  - `CardGrid.InBounds` also requires W ≥ 2 and H ≥ 1.
  - `Add` tries sizes from the default down to 2×1.
  - `WithBounds` drops a card that can't keep 2×1.
  - The Size menu starts at 2×1.

### Variants (cells)
`CardCatalog` variants, simplest first:
- **Overviews:** `line` 2×1, `load` 2×2, `load+temp` 4×2, `gauge` 4×3, `head` 6×4.
- **Readings:** `line` 2×1, `tile` 2×2, plus `gauge` 4×3 for percentages.
- **Groups:** `blocks` 2×1.

Default sizes: overviews 6×4, Fans and Storage 8×4, Network 4×2, readings 2×2.

### Design sizes
The design size of a variant is still the pixel span of its minimum cells (minus the title row for gauge and head), in the **standard** geometry. On the header-bar grid (64.3 × 63.6 cells):
- **line 2×1:** 134.6 × 63.6 (a `BarItem` vertically centred);
- **tile 2×2:** 134.6 × 133.2 (the `StatTile`, 92 tall, centred);
- **load+temp 4×2:** 275.2 × 133.2;
- **gauge 4×3 body:** 259 × 168.8 (gauge 167 px with a 44 px value, two 44 px stats; the stats block is 144 tall);
- **head 6×4 body:** 399.8 × 238.4 (gauge ~186 px, stats and the RAM/VRAM row as today).

These are the same layouts as today, so the readability tests carry over. The overview title row is shown from `gauge` (4×3) up; the full name needs 6 columns.

### Blocks (groups and overview placeholders)
`Blocks(int w, int h)` splits a rectangle of cells (relative to the card) into 2×2 blocks row-pairs first, then 2×1 blocks in a last single row. Leftover odd columns are skipped.
- **Groups:** one item per block. A 2×2 block holds a `StatTile`, a 2×1 block a `BarItem`. When there are more items than blocks, the last block shows "+N".
- **Overview placeholders:** the head region (the variant's minimum size) is excluded first. The leftover region is split into blocks: the area to the right of the head (head height), then the rows below (full card width). Each block is one placeholder slot, in that order.

### Free cells
`FreeCell` gets a compact mode for cells under 120 px: a dashed rounded square with a centred 28 px "+" (muted). `PanelView` uses it for grid cells. Card and bar placeholders keep "Right-click to add".

### Default layout
`CardGrid.Default`:
- CPU overview at (0,0) 6×4, GPU 1 at (6,0) 6×4, GPU 2 at (12,0) 6×4;
- row 4: `fan.aio` (0,4), `fan.cpu` (2,4), `fan.cpuopt` (4,4), `gpu1.fan` (6,4), `fan.chassis3` (8,4), `drive1.temp` (10,4), `gpu2.fan` (12,4), `fan.chassis5` (14,4), `drive2.temp` (16,4), all 2×1.

It fits the 18 × 5 header-bar grid exactly.

### Conversion of old grids
- **Version marker:** `CardGrid` gains `int CellVersion` (saved; 2 = small cells). A grid loaded without it (or with 1) is coarse.
- **`ConvertFromCoarse(int rows, Action<string> warn)`**, for each card:
  - `col' = 2·col`, `w' = 2·w`;
  - `row' = round(row · rows / 3)`, `end' = round((row + h) · rows / 3)`, `h' = max(1, end' − row')`;
  - contents and slots are kept;
  - overlaps from rounding are resolved by `Normalise` (the later card is dropped and logged).

  The result has `CellVersion = 2` and is logged once ("converted from the 9 × 3 grid").
- **Where it runs:** `MainWindow` converts at load with the rows of the current bars' geometry, before `Normalise` and `WithBounds`. The next lock saves version 2.

### Tests
- **`CanvasGeometryTests`:** the grid sizes above, cells ≥ 62, header-bar cells ≈ 64 × 64.
- **`CardGridTests`:**
  - minimum 2×1 in `Fits`/`Add`/`Resize`/`WithBounds`;
  - `Add` with "no room";
  - the default fits 18 × 5 with no overlap;
  - conversion (3×2 at (0,0) → 6×3 with 5 rows; a 1×1 at row 2 → 2×2 at row 3; version set);
  - JSON round trip with `cellVersion`.
- **`CardCatalogTests`:** variants per size (CPU 2×1 line, 2×2 load, 4×2, 4×3, 6×4, 18×5 head; Tctl 2×1 line, 2×2 tile; cpu.load 4×3 gauge); default sizes.
- **`PanelLayoutRenderTests`:**
  - every content at each variant's minimum size, plus a large size, with worst-case and missing values (readability, overlap, clipping, containment);
  - the default layout (main-value count);
  - the blank canvas with 90 "+" cells;
  - bar combinations.
- **`LayoutEditingTests`:** the free-cell count (90), adding with a fallback and with no room, the Size menu starting at 2×1, the converted settings file, and lock/restart.

## Risks / Trade-offs

- [90 dashed squares while unlocked can look busy] → compact "+" squares, drawn only while unlocked.
- [Rounding in conversion can collide two cards] → the later one is dropped and logged. "Default layout" gives a clean start.
- [Overview placeholder positions move in converted cards] → readings keep their order; the user can move them via Canvas.

## Changes during implementation

- **Cell version:** it is a settings-file marker, not a `CardGrid.CellVersion` field. A grid built in code and a grid loaded from an old file would both get the field's default value, so they couldn't be told apart. Instead:
  - `PanelSettings` always writes `"gridVersion": 2`;
  - when `Load` finds a `grid` without `gridVersion`, it sets `CoarseGrid = true`, and `MainWindow` then converts that grid.
- **2×1 variant:** it is a compact `StatTile` (name over a 32 px value, down to 28 px, no bar, 63 px tall) instead of the one-line `BarItem`. At 134 px, a one-line item had to drop or shorten the name ("3 944 rpm", "PRO 48°C"); two lines fit the ≈ 64 px row and keep the full name. The bars keep the one-line `BarItem`.
- **Main values:** only full-size (40 px) values count. The default layout's main-value count is therefore 13 (CPU 3, GPUs 5 + 5); its 2×1 cards use 32 px values.
