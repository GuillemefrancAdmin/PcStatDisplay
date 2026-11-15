# Design

## Context

- **Current structure** (from `configurable-card-layout`, archived 2026-11-04):
  - `PanelView` has a fixed header in XAML and a `CardsHost` canvas filled by `Apply(CardLayout, locked, slotMenu, typeMenu)`.
  - `CardLayout`: 1–3 equal main cards, the type order, and slot ids per type.
  - `SlotGeometry`: the placeholder rectangles.
  - `MainCard`: border, tint, pill, title, `CpuHead`/`GpuHead` (414 × 246, absolute coordinates), placeholders.
  - `StatTile`: a secondary card with fit rules (unit moves up, value shrinks to 28 px, text wraps).
  - `SensorCatalog`: 45 single readings with stable ids, groups, labels, short names, units, accents and bars.
  - `SlotPlaceholder`: dashed outline.
- **`MainWindow`:**
  - keeps `_editLayout` (live) and `PanelSettings.Layout` (saved at the last lock);
  - builds the Layout preset submenu, the type menus and the slot menus (as element `ContextMenu`s, only while unlocked);
  - **Reset panel** restores `PanelSettings.Default`;
  - left-button anywhere unlocked calls `DragMove()` on the window.
- **Tests:**
  - `PanelLayoutRenderTests` renders `PanelView` on a shared STA `Application` thread (`TestUi`) and checks text sizes (≥ 24 px, main ≥ 40 px), ink overlap, clipping, containment in cards, bar thickness and empty space;
  - `LayoutEditingTests` drives an unshown `MainWindow` through its menus with a temporary settings file.

## Goals / Non-Goals

**Goals:**
- One card type on a fixed grid. Position and size are per card, and the content follows the size.
- Pure, unit-tested model and geometry (`CardGrid`, `GridGeometry`). The view is rebuilt from them.
- Every content passes the readability checks at every size it allows, with worst-case values.
- The default grid stays close to today's panel.

**Non-Goals:**
- Pixel-level free positioning, or sizes that aren't whole cells.
- Cards that push or reflow other cards.
- A configurable header.
- Converting the previous preset layout.
- Undo, beyond "restart while unlocked returns to the last locked grid".

## Decisions

### Grid model (`Layout/CardGrid.cs`)
```csharp
public sealed record GridCard(string Content, int Col, int Row, int W, int H);
public sealed record CardGrid(IReadOnlyList<GridCard> Cards)
```
- **Constants:** `Columns = 9`, `Rows = 3`.
- **`Default`:** 12 cards, as in the spec.
- **Pure operations:**
  - `Fits(card, ignoreIndex)`: in bounds and no overlap, optionally ignoring one card;
  - `Add(content, col, row)`: default size, else the largest smaller size that fits, scanning width-major then height;
  - `Move(index, col, row)`, `Resize(index, w, h)`, `Show(index, content)`, `Remove(index)`, `Clear()`.
  - Each returns a new grid, or the same grid when refused.
- **`FreeCells()`:** the cells covered by no card.
- **`Normalise(isKnown, warn)`:** drops cards with an unknown content, out of bounds or overlapping an earlier card, and logs each.
- **JSON:** an array of `{ content, col, row, w, h }` in `PanelSettings.Grid` (default null, meaning the default grid).
- **Old settings:** the `Layout` property is removed from `PanelSettings`. To log the "old layout ignored" message, `PanelSettings.Load` checks the raw JSON for a `layout` property.

### Geometry (`Layout/GridGeometry.cs`)
- Area: x 10–1270, y 52–396, gap 8.
- `CellW = (1260 − 8·8) / 9 ≈ 132.9`, `CellH = (344 − 2·8) / 3 ≈ 109.3`.
- `Rect(col, row, w, h)`: `x = 10 + col·(CellW + 8)`, `y = 52 + row·(CellH + 8)`, `width = w·CellW + (w − 1)·8`, `height = h·CellH + (h − 1)·8`. Rectangles are computed in doubles and laid out with layout rounding on.
- `CellAt(point)`: the cell under a panel point, clamped to the grid (for drag snapping).

### Catalogue and variants (`Layout/CardCatalog.cs`)
`SensorCatalog` stays for single readings, with ids unchanged so they read the same. `CardCatalog` adds the overviews and gives every content its variants:
```csharp
public sealed record CardContent(string Id, string Group, string Label, (int W, int H) DefaultSize,
    IReadOnlyList<CardVariant> Variants);   // simplest first
public sealed record CardVariant(string Name, int MinW, int MinH, double DesignW, double DesignH,
    Func<CardContent, FrameworkElement> Build);
```
- **Variant choice:** the last variant with `MinW ≤ W && MinH ≤ H`.
- **Design size:** the rectangle of `MinW×MinH` cells. Content is laid out at the design size inside a `Viewbox Stretch=Uniform` whose minimum scale is 1 (the design size is never larger than the card, by construction).
- **Overview ids:** `overview.cpu`, `overview.gpu1`, `overview.gpu2`, `overview.fans`, `overview.storage`, `overview.network`.
- **CPU and GPU variants:**
  - `load` (1×1): a `StatTile` of the load reading;
  - `load+temp` (2×1): two tiles side by side;
  - `gauge` (2×2): gauge 150 px with a 56 px value, plus the temperature and power stats at 44 px;
  - `head` (3×2): `CpuHead`/`GpuHead` re-laid at 415 × 227. The title row stays in the card, and the head area gets 227 − 34 = 193 px, so the gauge is ~186 px with a 64 px value, stats at 44 px, and the RAM/VRAM row at the bottom.
- **Single reading variants:** `tile` (1×1, today's `StatTile`), and `big` (2×2).
  - For readings in %, `big` is a `RingGauge` with the name under it.
  - For other readings, `big` is a `StatTile` laid out at 2×1 and scaled. Its value is ≥ 56 px once scaled, so it reads larger.
- **Group variants** (Fans, Storage, Network): a variant per number of cells (n = W·H). The items are `StatTile`s at 1×1 cell rectangles in reading order. Extra items are dropped, and the title gets "+N".
  - Storage items: 990 used, 990 temp, 990 read, 990 write, then the same for MP700.
  - Network items: down, up.

### Cards (`Controls/GridCard.cs`)
- **Frame:**
  - border, radius 14 (10 for 1×1);
  - accent tint over the top 40 % of the card;
  - title row with an accent pill, 34 px tall, only on cards at least 2 cells wide or tall. A 1×1 tile already shows its name.
- **Body:** the variant, in a `Viewbox` filling the card minus the title row and an 8 px inset.
- **Accent:** from the content (CPU orange, GPU green or pink, Fans and Storage cyan, Network cyan, single readings use their own accent).
- **Interaction:** while unlocked, each card gets its `ContextMenu` (Show / Size / Remove) and handles the left-button drag (see below). While locked, it has neither.

### Free cells
`FreeCell` (the former `SlotPlaceholder`) is drawn for every free cell while unlocked: a dashed outline. The "Right-click to add" text is shown only on cells at least 1×1 in size, which is all of them. Each free cell gets an "Add card ▸" `ContextMenu` for its own cell.

### Dragging cards vs dragging the panel
- **Card drag:** `GridCard.MouseLeftButtonDown` (unlocked) sets `e.Handled = true`, so the window's `MouseLeftButtonDown` (which calls `DragMove`) doesn't run, and captures the mouse.
  - `MouseMove`: computes the top-left cell from the pointer minus the grab offset, and shows a `DragPreview` outline on `PanelView`: accent if `Fits`, red if not.
  - `MouseLeftButtonUp`: `Move` if it fits, else nothing; release the capture, remove the preview.
  - Esc during a drag cancels it.
- **Panel drag:** dragging the header or a free cell moves the window as before. Double-click on a card does nothing; on the header or a free cell it keeps today's "back to the assigned monitor".

### Menus (`MainWindow`)
- **Panel menu:** "Layout ▸ Restore default cards / Remove all cards", disabled while locked.
- **Card menu:**
  - **Show:** "Overviews" (6 items), then the single-reading groups (the same submenus as before), with the current content checked.
  - **Size:** 27 items (1×1…9×3), grouped by height in three submenus "1 row", "2 rows", "3 rows" so they fit on screen. Each item is enabled when `Fits` passes, and the current size is checked.
  - **Remove.**
- **Free-cell menu:** "Add card ▸" the same catalogue.
- **Applying changes:** every action updates `_editGrid` and calls `PanelView.Apply(_editGrid, locked, menus, dragHandler)`.

### Saving and reset
As before, renamed:
- **On lock:** `Update(_settings with { Locked = true, Grid = _editGrid })`.
- **On unlock:** `Update(_settings with { Locked = false })`.
- **At start:** `_editGrid = Normalise(_settings.Grid ?? CardGrid.Default)`.
- **Reset panel:** `PanelSettings.Default`, then `_editGrid = CardGrid.Default`.

### Removed code
`CardLayout`, `SlotGeometry`, `MainCard`, `SlotPlaceholder`, the preset/type/slot menus, and their tests (`CardLayoutTests`, `SlotGeometryTests`, parts of `LayoutEditingTests`) are replaced by the grid equivalents. `SensorCatalog`, `StatTile`, `RingGauge`, `MeterBar`, `CpuHead`/`GpuHead` (re-laid) and `TestUi` stay.

### Tests
- **`CardGridTests`:**
  - default (12 cards, no overlap, all known);
  - `Fits` (bounds, overlap, ignore self);
  - `Add` with the size fallback;
  - `Move` refused on overlap, and `Resize` refused;
  - `Show` keeps the size;
  - `Remove`, `Clear`, `FreeCells`;
  - `Normalise` drops bad cards;
  - JSON round trip;
  - old `layout` → default grid, logged.
- **`GridGeometryTests`:** rectangles (col 3, 3×2 → x ≈ 432.7–847.3), `CellAt` with clamping.
- **`CardCatalogTests`:**
  - unique ids, and every single reading still present;
  - variants ordered by size with a 1×1 variant for every content;
  - the variant chosen for each size.
- **`PanelLayoutRenderTests`:**
  - the default grid locked (today's checks);
  - for every content and every size from 1×1 to its largest distinct variant, plus 9×3: a one-card grid with worst-case values, checking text ≥ 24 px (≥ 40 px for main values at full size), no overlap or clipping, and nothing leaving the card;
  - an edit-mode grid with free cells.
- **`LayoutEditingTests`:**
  - add on a free cell (with size fallback), Show, Size (disabled items), Remove, drag move accepted and refused (simulated mouse events on a card);
  - Layout ▸ Restore default / Remove all;
  - lock → saved, restart while unlocked → last locked, Reset panel → default grid.

## Risks / Trade-offs

- [The 3×2 head is 19 px shorter than today's] → the gauge shrinks from 206 to ~186 px. Bigger cards (3×3 or 4×3) scale it up for anyone who wants it larger.
- [Scaling with a `Viewbox` blurs or misaligns 1 px lines] → `UseLayoutRounding` plus scale factors near 1. Borders and dividers are drawn by `GridCard` outside the `Viewbox`. Check on the bar screen.
- [27 size options are a lot] → they are grouped by row count, and impossible sizes are disabled.
- [Card drag vs panel drag can surprise] → only while unlocked. Cards are clearly framed, and the header and free cells still move the panel.
- [Group cards hide items when small] → "+N" in the title says so.
- [Losing the previous preset layout on upgrade] → logged. "Layout ▸ Restore default cards" and the old look are one click away. The user saved only a few layouts with the previous version, built today.

## Changes during implementation

- **Control name:** the card control is `CardView`, not `GridCard`, since `GridCard` is the model record.
- **Group cards** (Fans, Storage, Network) have no title row: their tiles name themselves. When items don't fit, "+N" goes in the last cell instead of the title, and the spec says so.
- **Default sizes:** Storage is 4×2 (8 items) and Network 2×1 (2 items), instead of 3×1.
- **Title rows:** only on CPU/GPU overviews at the gauge and head variants. The full name needs 3 columns, so 2-column cards show the short label ("GPU 2"), which the layout test caught.
- **Gauge variant (2×2):** the body is 257.8 × 192.7. The gauge is ~136 px, with a 44 px value and a 24 px "LOAD", and the two stats are at 44 px. The 150 px gauge with a 56 px value didn't fit beside the stats.
- **Head variant (3×2):** the body is 398.7 × 192.7. The gauge is ~190 px with a 60 px value. Stats are label-above-value with the value's glyphs starting 18 px below the label. The RAM/VRAM row is at the bottom (label with the unit, an 80 × 10 px bar, and a right-aligned 40 px number).
- **Single readings at 2×2 and bigger** (non-percent) reuse the 1×1 tile laid out at the card's width and scaled, as designed. Percentages use a gauge with the name above it.
- **Dragging:** `PanelView` handles card drags. The preview, fit check and drop are tested through `PanelView.BeginDrag/PreviewAt/Drop`, the same path the mouse handlers use. Raw mouse capture needs a real window and is covered by the hands-on check (6.1).
