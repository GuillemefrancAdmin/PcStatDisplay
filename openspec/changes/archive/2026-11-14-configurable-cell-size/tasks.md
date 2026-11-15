# Tasks

## 1. Cell size in the geometry

- [x] 1.1 Add `enum CellSize { Small, Medium, Large, ExtraLarge }` and its minimum-side table (48 / 62 / 80 / 104 px) in `Layout/`. Give `GridGeometry` a `Size` property, and `Fill(area, size)` and `CanvasGeometry.For(bars, size = Medium)`. Verify with a new `GridGeometryTests` theory: header-bar grids are 23 × 6, 18 × 5, 14 × 4 and 11 × 3, and all existing tests still pass on Medium (`dotnet test tests/PcStatDisplay.Tests`).
- [x] 1.2 Add `CellScale.Cells(size, w, h)`: the fewest cells whose header-bar span covers the Medium span, with ε = 0.5 px. Verify with unit tests: identity on Medium for every variant minimum and default size in `CardCatalog`, 2×1 → 3×2 on Small, 6×4 → 5×4 on Large, 6×4 → 4×3 on Extra large.
- [x] 1.3 Replace the `GridGeometry.MinCardW/MinCardH` constants with `GridGeometry.MinCard` and a non-serialized `CardGrid.CellSize`/`MinCard`, set by `WithBounds(geometry)`. Update `InBounds`, `Add`, `WithBounds`, `Normalise`, `Resize`, `GridCard.InnerFits` and `AddInner`. Verify that the project builds with the constants removed, and that `CardGridTests` cover the smallest card on Small (3×2 accepted, 2×1 refused).

## 2. Variants and drawing at any cell size

- [x] 2.1 Make `CardContent.VariantFor(w, h, size)` and "Add card" default sizes go through `CellScale`. Verify with `CardCatalogTests`: a 4×3 CPU card is `head` on Extra large and `gauge` on Medium, and a reading is added at `Cells(size, 2, 2)`.
- [x] 2.2 In `CardView`/`CardVisuals`, take design sizes from `GridGeometry.Standard` (Medium header bar). Use converted minimum cells for the slotted head area and for `Blocks` (tile and line blocks). Base the full title on the `head` variant rather than ≥ 6 columns. Verify that the existing render and readability tests (`PanelLayoutRenderTests`, `ControlRenderTests`, `StatTileTests`) pass unchanged on Medium.
- [x] 2.3 Extend the render/readability theory so every variant at its converted minimum size runs on each cell size, on the header-bar and vertical-bar grids. Verify that labels are ≥ 24 px, values ≥ 28 px, and nothing overlaps or is clipped (new cases pass).

## 3. Converting layouts between cell sizes

- [x] 3.1 Implement `CardGrid.ConvertTo(from, to, warn)`, using nearest cell lines from pixel rects, at least `MinCard`, and inner readings converted per card. Pass the result through `Normalise` and `FitInner`, with one summary log line. Verify with `CardGridTests`: a 2×2 Tctl at (0, 0) stays 2×2 at (0, 0) from Medium to Large, overlapping results drop the later card with a log, and contents and head stats are kept.
- [x] 3.2 Apply the default layout and presets through `ConvertTo` from their Medium geometry when the current size isn't Medium. Verify with `LayoutPresetTests`: every preset still fits exactly on Medium, and on Large it applies with known contents only and every card in bounds.

## 4. Settings and menu

- [x] 4.1 Add `string? CellSize` to `PanelSettings` (`small`/`medium`/`large`/`extraLarge`), saved on lock. Missing means Medium, and unknown means Medium with `Log.Warn`. In `MainWindow`, parse it before building the geometry. Verify with settings tests: round trip on Large, an old file without `cellSize` loads unchanged on Medium, an unknown value falls back with a warning, and the coarse 9 × 3 conversion is still covered.
- [x] 4.2 Add Canvas ▸ **Cell size ▸** Small / Medium / Large / Extra large after Vertical bar. The current size is checked and the submenu is disabled while locked. A click converts the grid and calls `EditLayout` with the new size, and `PanelView.Apply` takes the size. Verify with `LayoutEditingTests`: choosing Large on the blank canvas gives 14 × 4 free cells, and lock then restart keeps Large. Then run the app (`/run`) and check the menu and placeholders by eye.
- [x] 4.3 Update `README.md` (card grid paragraph and editing steps) to describe Canvas ▸ Cell size and the four presets. Verify that the README states the Medium default and the per-size grids under a header bar.

## 5. Integration check

- [x] 5.1 Run the full test suite (`dotnet test PcStatDisplay.sln`) and `openspec validate configurable-cell-size --strict`. Both pass.
