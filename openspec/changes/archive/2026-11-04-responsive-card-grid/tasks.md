# Tasks

## 1. Grid model

- [x] 1.1 Add `Layout/CardGrid.cs`:
  - `GridCard`, `CardGrid`, `Default` (12 cards);
  - `Fits`, `Add` (default size, then the largest smaller size that fits), `Move`, `Resize`, `Show`, `Remove`, `Clear`, `FreeCells`;
  - `Normalise` (drop unknown, out of bounds or overlapping cards, logged).

  Verify with `CardGridTests`.
- [x] 1.2 Add `Layout/GridGeometry.cs` (cell and card rectangles, `CellAt` with clamping). Verify with `GridGeometryTests` (col 3, 3×2 → x ≈ 432.7–847.3, y 52–278.7; clamping).
- [x] 1.3 `PanelSettings`: replace `Layout` with `Grid` (null → default). Log once when the raw JSON still has a `layout` from the previous version. Verify with `CardGridTests`:
  - a JSON round trip;
  - an old file with `layout` loads with `Grid = null`, keeps lock, monitor and position, and logs the message.

## 2. Contents and variants

- [x] 2.1 Add `Layout/CardCatalog.cs`: overviews (CPU, GPU 1, GPU 2, Fans, Storage, Network) plus every `SensorCatalog` reading, each with a default size and variants (simplest first) and variant choice by size. Verify with `CardCatalogTests`:
  - unique ids, all single readings kept;
  - a 1×1 variant for each content;
  - the chosen variant for sample sizes (CPU: 1×1 load, 2×1 load+temp, 2×2 gauge, 3×2 head, 9×3 head).
- [x] 2.2 Build the variants:
  - CPU and GPU `load` / `load+temp` (from `StatTile`s);
  - `gauge` (2×2: 150 px gauge plus two 44 px stats);
  - `head` (re-lay `CpuHead`/`GpuHead` at 415 × 227 with a ~186 px gauge);
  - single-reading `big` (gauge for %, larger value otherwise);
  - group tiles with "+N".

  Verify by rendering each in the contact sheet test.

## 3. Cards on the grid

- [x] 3.1 Add `Controls/GridCard.cs`:
  - border, tint, title row (cards wider or taller than 1 cell);
  - the variant in a uniform `Viewbox` (scale ≥ 1);
  - accent from the content.

  Rename `SlotPlaceholder` to `FreeCell`. Remove `MainCard`, `SlotGeometry` and `CardLayout`. Verify that the solution builds.
- [x] 3.2 `PanelView.Apply(CardGrid, locked, menus, drag)`: cards at `GridGeometry` rectangles, free cells while unlocked, and the `DragPreview` outline. `--render` uses the default grid locked. Verify with `--render`: the default grid looks like today's panel, with the fans as separate cards.

## 4. Editing

- [x] 4.1 `MainWindow` menus:
  - card menu (Show ▸ Overviews + groups; Size ▸ 1/2/3 rows with disabled sizes that don't fit; Remove);
  - free-cell menu (Add card ▸ catalogue);
  - Layout ▸ Restore default cards / Remove all cards (disabled while locked).

  Verify with `LayoutEditingTests`.
- [x] 4.2 Card dragging while unlocked:
  - left button on a card is handled (no window `DragMove`), with mouse capture;
  - snapped preview, accent if it fits, red if not;
  - drop moves or reverts; Esc cancels;
  - the header and free cells still drag the panel.

  Verify with `LayoutEditingTests`, by simulating mouse down/move/up on a card: an accepted move and a refused overlap.
- [x] 4.3 Saving on lock and reset with the grid:
  - lock saves `Grid`;
  - unlock writes only `Locked = false`;
  - start loads `Normalise(Grid ?? Default)`;
  - Reset panel → default grid.

  Verify with `LayoutEditingTests`: lock/restart, restart while unlocked, and reset.

## 5. Tests and docs

- [x] 5.1 `PanelLayoutRenderTests`:
  - the default grid locked;
  - every content at every size from 1×1 up to its largest variant, plus 9×3, with worst-case and missing values, as one-card grids;
  - an edit-mode grid with free cells.

  Same readability, overlap, clipping, containment and bar checks. Verify that `dotnet test PcStatDisplay.sln` passes.
- [x] 5.2 Update `README.md`:
  - rewrite "Building your layout" for the grid (add, Show, Size, Remove, drag, lock to save, Restore default / Remove all, reset);
  - menu table;
  - the screenshot.

  Verify the text matches the specs.

## 6. Integration check

- [ ] 6.1 Run the panel on the bar screen:
  1. unlock;
  2. drag a fan card to a free cell, and onto another card (it's refused);
  3. resize the CPU overview through 1×1, 2×1, 2×2, 3×2 and 4×3, and check each variant reads well from 1 m;
  4. add a Fans overview and a Storage overview, and change a card with Show;
  5. remove cards, then Restore default cards;
  6. lock, restart (kept), unlock, change, restart (last locked back);
  7. Reset panel.

## Workflow follow-up

- At archive, give `panel-card-layout` a real Purpose (it is TBD since the previous archive), and update the `sensor-panel-display` Purpose, which still describes the AIDA64 copy.
