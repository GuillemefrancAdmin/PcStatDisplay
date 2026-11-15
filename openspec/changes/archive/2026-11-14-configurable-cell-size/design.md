# Design

## Context

See proposal.md (Why). Current state (after `finer-square-grid`, `card-resize-handles`, `layout-presets`):
- **`GridGeometry`:** `Gap = 6` and `MinCellW = MinCellH = 62` are constants. `Fill(area)` picks columns and rows from them. `MinCardW = 2` and `MinCardH = 1` are constants used by `CardGrid.InBounds/Add/WithBounds/AddInner`, `GridCard.InnerFits`, `GridGeometry.Resize` and the Size menu in `MainWindow`. `Standard` is the header-bar geometry (18 × 5, cells ≈ 64.3 × 63.6).
- **`CanvasGeometry.For(bars)`:** places the bars and calls `GridGeometry.Fill` for the rest.
- **`CardCatalog`:** variant minimums (`CardVariant.MinW/MinH`) and `CardContent.DefaultSize` are in ≈ 64 px cells. `VariantFor(w, h)` compares them with the card's cell size directly.
- **`CardView`:** the design size of a variant is `geometry.SpanW(MinW) × geometry.SpanH(MinH)` of the *current* geometry. The variant is built at that size and scaled to fill the card. A slotted overview draws its head in `SpanW(MinW) × SpanH(MinH)`. `CardVisuals.Blocks` splits groups and free areas into 2×2 / 2×1 cell blocks.
- **`PanelSettings`:** saves `Grid` (cards in cell units), `Bars` and `GridVersion = 2` on lock. `CardGrid.Columns/Rows` are not saved; they come from the geometry at load.
- **`CardGrid.Default` and `LayoutPresets`:** written in cells of the header-bar (or own-bars) grid at 62 px.

## Goals / Non-Goals

**Goals:**
- One setting decides the minimum cell size. Every other cell count follows from it, so readability holds at every size.
- Medium gives exactly today's layouts, sizes and saved files, so current users see no change.

**Non-Goals:**
- A free pixel value or a slider. Only the four presets.
- Different cell widths and heights per preset, or a different gap.
- Undo of a cell-size change. The last locked layout is still the restore point.
- Re-authoring the default layout or the presets per cell size.

## Decisions

### Cell size presets
- New `enum CellSize { Small, Medium, Large, ExtraLarge }` in `Layout`. A static table maps each to its minimum cell side: 48, 62, 80 and 104 px.
- **Header-bar grids:** Small 23 × 6 (≈ 49.0 × 52.0), Medium 18 × 5 (≈ 64.3 × 63.6), Large 14 × 4 (≈ 84.4 × 81.0), Extra large 11 × 3 (≈ 109.1 × 110.0).
- **Why these values:** 62 stays as it is. 80 and 104 give clearly fewer cells, and 104 is close to the old 9 × 3 feel. 48 is about the smallest size where a 3×2 card still holds the 2×1 line design. Each step changes the column count by 4 to 5.
- **Alternative considered:** a numeric px setting. It was rejected because arbitrary values give awkward grids (one extra row of 2 px slivers), and tests can't cover every value.

### Geometry carries the cell size
- `GridGeometry` gains `CellSize Size`. `Fill(area, size)` uses the preset's minimum instead of the constants. `CanvasGeometry.For(bars, size = Medium)` passes it on. The `Medium` default keeps current call sites and tests working.
- `GridGeometry.Standard` stays the Medium header-bar geometry. It is the reference for design sizes and conversions.

### Converting Medium cell counts
- `CellScale.Cells(CellSize size, int w, int h)` returns `(w', h')`: the smallest `w'` with `SpanW'(w') ≥ SpanW_std(w) − ε`, and the same for `h'`. Spans are taken on the header-bar geometry of `size` and of Medium (`Standard`), with ε = 0.5 px. It is identity for Medium, by construction. It is precomputed per size for w ≤ 18 and h ≤ 5, and computed directly above that.
- **Who uses it:**
  - `GridGeometry.MinCard` = `Cells(size, 2, 1)` replaces `MinCardW/MinCardH` everywhere. That covers `CardGrid`, `GridCard.InnerFits`, `AddInner`, `Resize`, `WithBounds` and the Size menu.
  - `CardContent.VariantFor(w, h, size)` compares `Cells(size, v.MinW, v.MinH)`.
  - "Add card" uses `Cells(size, DefaultSize)`.
  - `CardVisuals.Blocks` uses `Cells(size, 2, 2)` for tile blocks and `Cells(size, 2, 1)` for line blocks.
- **Why header-bar spans and not the current bars:** with a vertical bar, Medium cells are 63.2 px wide, and measuring against them would make the line need 3 columns. That would change today's behaviour. A fixed reference per size gives stable counts that don't jump when a bar is toggled, as today.
- `CardGrid` keeps `Columns/Rows` and gains a non-serialized `CellSize`, set by `WithBounds(geometry)`. That way `InBounds`, `Add` and `Normalise` know the smallest card without extra parameters.

### Design sizes stay fixed in pixels
- `CardView` takes a variant's design size from `Standard.SpanW(v.MinW) × Standard.SpanH(v.MinH)` (Medium, header bar), not from the current geometry. The variant is built at exactly today's pixel layout and scaled uniformly to fill. The converted cell counts guarantee that scale ≥ 1 on the header-bar grid of each size.
- A slotted overview's head area is the span of its *converted* minimum cells. The head is drawn at design size in its top-left, as today when cells are a few px larger than standard.
- `full` title (≥ 6 columns) becomes "the variant is `head`", so it doesn't depend on the cell count.
- **Alternative considered:** laying variants out at the current cell span. It was rejected because every visual and readability test would then depend on the cell size.

### Converting cards between cell sizes
- `CardGrid.ConvertTo(GridGeometry from, GridGeometry to, Action<string> warn)`: for each card, take `from.Rect(card)`. Then `col' = round((x − to.Area.X) / pitch')` and `end' = round((right + Gap − to.Area.X) / pitch')`, where pitch' = cell + gap, and the same for rows. Then `w' = max(end' − col', MinCard.W)`, and the same for `h'`. Inner readings use the same rule on the card-relative rect with `to`'s pitch. The result goes through `Normalise`, which drops out-of-bounds and overlapping cards and logs them, and `FitInner`, which drops inner readings that no longer fit. A single summary line is logged ("Card grid: converted N cards from Medium to Large cells").
- **Used for:**
  - (a) Cell size ▸ X while unlocked: convert from the current geometry to `CanvasGeometry.For(bars, X).Grid`.
  - (b) Default layout and presets when the current size isn't Medium: convert from `CanvasGeometry.For(preset.Bars, Medium).Grid`.
- Head stats, contents and bars are untouched.
- **Alternative considered:** switching to Medium whenever a preset is applied. It was rejected because it silently overrides the user's choice. The spec only promises the exact fit on Medium.

### Settings
- `PanelSettings` gains `string? CellSize`, written as `"small" | "medium" | "large" | "extraLarge"` and saved on lock with `Grid` and `Bars`. Card coordinates are saved in the units of that size.
- **On load:** null means Medium. An unknown value means Medium plus `Log.Warn`. It is parsed before the geometry is built in `MainWindow`, so `Normalise` and `WithBounds` run against the right grid. The coarse 9 × 3 conversion still targets Medium, since those files never had a cell size.
- `GridVersion` stays 2: the cell-size field is additive, and missing means Medium.
- A string instead of the enum's number keeps the file readable and lets unknown values be detected.

### Menu
- `MainWindow` adds `_cellSizeItem` ("Cell size") after "Vertical bar", with four checkable items tagged with their `CellSize`. The `Opened` handler checks the current one and disables the submenu while locked, like the bar items.
- A click calls `EditLayout(_editGrid.ConvertTo(...), _editBars, size)`. `EditLayout` gains the size and stores it in `_editCellSize`. Lock saves `_editCellSize` with the grid.
- `PanelView.Apply` takes the size and builds `CanvasGeometry.For(bars, size)`. `FreeCell` already switches to its compact "+" under 120 px, so Extra large cells (≈ 110 px) keep the compact look, and no new drawing is needed.

## Risks / Trade-offs

- [Round trips aren't exact: Medium → Large → Medium can move or resize cards by a cell] → Conversions log every change. The layout is only saved on lock, so restarting while unlocked restores the last locked layout.
- [Presets and the default layout lose cards on Large/Extra large: three 6×4 overviews don't keep their full head on 11 × 3] → This is specified ("exact fit on Medium only"). The dropped cards are logged, and the user can switch to Medium and re-apply.
- [Small cells make the smallest card 3×2, so a 23 × 6 grid holds fewer smallest cards than it seems] → This is expected. Small is for finer positioning, not for more cards. The scenario "Smallest card on Small cells" documents it.
- [Design sizes measured on the header-bar grid: with a vertical bar or no bars, cells differ by a few px, so a minimum-size card can be scaled up to ~1 px below design size] → Same tolerance as today on Medium. Render tests cover the vertical-bar grid at each size.
- [Many call sites use `MinCardW/MinCardH`] → Remove the constants so the compiler finds every use. Each site switches to `geometry.MinCard` or `grid.MinCard`.

## Migration Plan

- No migration step. Existing settings have no `cellSize` and load on Medium, unchanged. The next lock writes `"cellSize": "medium"`.
- Rollback: an older build ignores the unknown `cellSize` field (System.Text.Json skips unknown members). It would read cards saved on non-Medium cells as Medium cells, and drop or shrink those out of bounds with a log. That is acceptable for a downgrade.
