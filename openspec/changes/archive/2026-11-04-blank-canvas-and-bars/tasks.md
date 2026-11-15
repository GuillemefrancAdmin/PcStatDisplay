# Tasks

## 1. Model and geometry

- [x] 1.1 `PanelBars` (bars on/off, vertical side, slots, `StandardHeader`, `Normalise`) and `SensorCatalog` `sys.clock` / `sys.date`. Verify with `PanelBarsTests` (slots, normalise, keep slots when off, JSON round trip).
- [x] 1.2 `CanvasGeometry.For(bars)` and the `GridGeometry` instance. Verify with `CanvasGeometryTests` (each bar combination: grid size, cells ≥ 130 × 105, bar rectangles, slot counts).
- [x] 1.3 `CardGrid` instance `Columns` / `Rows`, plus `WithBounds` (shrink or drop, logged). `PanelSettings.Bars`; a null `Grid` now means the blank canvas. Verify with `CardGridTests`.

## 2. Drawing

- [x] 2.1 `CardView` / `CardVisuals` / `PanelView` use the instance geometry. Verify that the existing tests pass on the standard geometry.
- [x] 2.2 `BarView` and `BarItem` (one-line items, tile items in the vertical bar, empty slots, rule), the notice banner, the header XAML removed, `PanelView.Apply(grid, bars, …)`. Verify with `--render` (Default layout, which looks like today) and the render tests.

## 3. Editing

- [x] 3.1 `MainWindow`:
  - Layout ▸ Default layout / Blank canvas / Header bar / Footer bar / Vertical bar ▸ None, Left, Right (with `WithBounds`);
  - bar slot menus;
  - lock saves bars;
  - reset gives the blank canvas.

  Verify with `LayoutEditingTests`.

## 4. Tests and docs

- [x] 4.1 `PanelLayoutRenderTests`: bar combinations with every bar slot filled (worst case), the blank canvas unlocked, and the Default layout (main-value count, empty space). Verify that `dotnet test PcStatDisplay.sln` passes.
- [x] 4.2 `README.md`: blank canvas at first start, bars, Layout menu, screenshot. Verify the text matches the specs.

## 5. Integration check

- [ ] 5.1 On the bar screen:
  1. first start or Reset panel gives the blank canvas;
  2. add the header bar and fill it;
  3. add footer and vertical bars;
  4. check that the cards adapt;
  5. lock and restart (kept);
  6. use Default layout.
