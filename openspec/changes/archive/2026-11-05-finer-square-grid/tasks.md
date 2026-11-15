# Tasks

## 1. Grid model

- [x] 1.1 `GridGeometry`: gap 6, cells ≥ 62 × 62, no maximum, minimum card 2×1; `Standard` = header-bar 18 × 5. Verify with `CanvasGeometryTests` (18×5 / 18×5 / 18×4 / 16 columns, cells ≥ 62).
- [x] 1.2 `CardGrid`: minimum 2×1 in `InBounds`/`Add`/`Resize`/`WithBounds`; the `gridVersion` settings marker (see design); `ConvertFromCoarse(rows)`; new `Default` (6×4 overviews plus 2×1 lines). Verify with `CardGridTests` (minimum size, no room, default fits 18 × 5, conversion examples, JSON round trip).

## 2. Contents

- [x] 2.1 `CardCatalog`: variant minimum sizes (overviews 2×1/2×2/4×2/4×3/6×4; readings 2×1/2×2/4×3 gauge; groups in blocks) and default sizes. Verify with `CardCatalogTests`.
- [x] 2.2 `CardVisuals`/`CardView`:
  - `line` variant (a compact `StatTile`, see design);
  - `Blocks()` for groups (tiles / lines, "+N");
  - overview placeholders in 2×2 / 2×1 blocks;
  - design sizes from the standard geometry.

  Verify with render tests at each variant's minimum size.
- [x] 2.3 `FreeCell` compact "+" mode for grid cells. Verify in the contact sheet and the blank-canvas render.

## 3. Editing and loading

- [x] 3.1 `MainWindow`: the Size menu starts at 2×1. Loading converts coarse grids (rows of the current geometry) before `Normalise`/`WithBounds`, logged once, and the next lock saves `gridVersion: 2`. Verify with `LayoutEditingTests`: a converted settings file, 90 free cells on the blank canvas, add fallback and no room, lock/restart.

## 4. Tests and docs

- [x] 4.1 `PanelLayoutRenderTests`: every content at each variant's minimum size and a large size (worst case and missing), the default layout, the blank canvas, and bar combinations. Verify that `dotnet test PcStatDisplay.sln` passes.
- [x] 4.2 Update `README.md` (square cells, minimum sizes, default sizes, conversion) and the screenshot. Verify the text matches the specs.

## 5. Integration check

- [ ] 5.1 On the bar screen:
  1. blank canvas (dashed "+" squares);
  2. add readings and overviews at several sizes, reading each from 1 m;
  3. Default layout;
  4. lock and restart;
  5. check that the old saved grid is converted sensibly.

## Workflow follow-up

- Archive `blank-canvas-and-bars`, then `single-canvas-menu`, then this change. They modify the same `panel-card-layout` requirements.
