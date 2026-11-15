# Design

## Context

- **`PanelView.xaml`:** a fixed header (uptime, network, date, clock, notice) above `CardsHost`.
- **Grid geometry and model:** `GridGeometry` is static (area x 10–1270, y 52–396, 9 × 3). `CardGrid.Columns/Rows` are constants.
- **Default layout:** `PanelSettings.Grid` null means `CardGrid.Default`.
- **`CardView`/`CardVisuals`:** they use the static geometry for spans and group cells. Overview placeholders exist (`GridCard.Slots`).

## Decisions

### Bars model (`Layout/PanelBars.cs`)
```csharp
public enum SideBar { None, Left, Right }
public enum BarKind { Header, Footer, Side }
public sealed record PanelBars(bool Header = false, bool Footer = false, SideBar Side = SideBar.None,
    IReadOnlyList<string?>? HeaderSlots = null, IReadOnlyList<string?>? FooterSlots = null, IReadOnlyList<string?>? SideSlots = null)
```
- **`SlotAt(kind, i)`, `SetSlot(kind, i, id)`:** the list grows with nulls.
- **`Normalise`:** unknown reading ids become null, with a warning.
- **`PanelBars.None`:** no bars.
- **`PanelBars.StandardHeader`:** the header on, with slots `sys.uptime, net.down, net.up, null, sys.date, sys.clock`.
- **Turning a bar off** keeps its slots, so turning it back on restores them.

### Canvas geometry (`Layout/CanvasGeometry.cs`)
`CanvasGeometry.For(PanelBars bars)` returns the bar rectangles, the bar slot rectangles and a `GridGeometry`. On the 1280×400 canvas, with an outer margin of 10 px horizontally and 6 px vertically, and 8 px between parts:
- **Header:** (10, 0, 1260, 48). **Footer:** (10, 352, 1260, 48). Each has 6 slots of (1260 − 5·8) / 6 ≈ 203.3 px.
- **Grid area:** top = header ? 52 : 6, bottom = footer ? 348 : 394.
- **Vertical bar:** 150 px wide, from the grid's top to its bottom, at x 10 (left; the grid starts at 168) or x 1120 (right; the grid ends at 1112). It has n = max(1, ⌊(H + 8) / 108⌋) slots, each (H − 8·(n − 1)) / n tall.
- **Grid:** cols = min(9, ⌊(W + 8) / 138⌋), rows = min(3, ⌊(H + 8) / 113⌋), with cells filling the area. This gives:

| Bars | Grid | Cell size |
|---|---|---|
| none | 9 × 3 | 132.9 × 125.3 |
| header | 9 × 3 | 132.9 × 108.7 |
| header + footer | 9 × 2 | 132.9 × 144 |
| vertical | 8 columns | 130.75 wide |

### GridGeometry instance
`GridGeometry(Rect area, int cols, int rows)` with `CellW`, `CellH`, `SpanW`, `SpanH`, `Rect(...)` and `CellAt(...)`.
- `GridGeometry.Standard` is the header-only geometry: today's 9 × 3 from y 52, kept for tests and for the designer.
- `CardView` and `CardVisuals` take the geometry as a parameter, in place of the static calls.

### Grid bounds
- `CardGrid(Cards, Columns = 9, Rows = 3)`. The columns and rows aren't saved (`JsonIgnore`); they come from the bars.
- `WithBounds(cols, rows, warn)`: drops cards whose top-left cell is outside the grid, shrinks the others to fit, and logs both.
- The editing operations (`Fits`, `Add`, size menus) use the grid's own `Columns` and `Rows`.

### Catalogue
`SensorCatalog` adds two text readings to "Other":
- `sys.clock` ("Clock", `TextPath = "TimeText"`);
- `sys.date` ("Date", `TextPath = "DateText"`).

### Bar drawing (`Controls/BarView.cs`)
`BarView(kind, rect, slots, bars, locked, slotMenu)`:
- **Header/footer slots:** a `BarItem` per filled slot. It draws a muted name (24 px, hidden for the clock and date) and a bold value (36 px, shrinking in 2 px steps to 28 px to fit; 6-digit rates drop their decimal) plus a muted unit, vertically centred.
- **Vertical slots:** a `StatTile`.
- **Empty slots:** a `FreeCell` while unlocked (compact one-line text in 48 px slots); nothing while locked.
- **Rule:** a 3 px gradient rule (CPU → GPU 1 → GPU 2 colours, faded ends) on the bar's grid-facing edge, at 0.9 opacity, as the old header rule.
- **Menus:** each slot element gets `slotMenu(i)` while unlocked.

### PanelView
- **XAML:** the header is removed. A `NoticeBanner` (centred, warning colour, panel background, collapsed when `Notice` is empty) is drawn above everything at y 0–44.
- **`Apply(CardGrid grid, PanelBars bars, bool locked, cardMenu, cellMenu, onMove, slotMenu, barSlotMenu)`:** computes `CanvasGeometry.For(bars)`, draws the bars, then the free cells and the cards with the grid geometry. Dragging uses the instance geometry.
- **Defaults:** the constructor applies the **Default layout** (`PanelBars.StandardHeader` + `CardGrid.Default`), locked, so `--render` and the designer show a full panel.

### MainWindow
- **State:** `_editBars` alongside `_editGrid`. At start:
  - `_editBars = (settings.Bars ?? None).Normalise()`;
  - `_editGrid = (settings.Grid ?? Empty).Normalise().WithBounds(geometry)`.
- **Layout submenu:**
  - **Default layout:** `_editBars = StandardHeader`, `_editGrid = Default`.
  - **Blank canvas:** `None`, `Empty`.
  - **Header bar** / **Footer bar:** check items.
  - **Vertical bar** ▸ None / Left / Right (radio-style checks).
  - Every bar change re-applies `WithBounds` for the new geometry.
- **Bar slot menu:** the same single-reading catalogue plus **Empty**.
- **Lock:** saves `Grid` and `Bars`. **Reset:** `PanelSettings.Default`, so the blank canvas.

### Settings
- `PanelSettings` gains `PanelBars? Bars`.
- A null `Grid` now means the blank canvas, not the default cards. A grid saved by the previous version still loads, with no bars, as the spec says.

### Tests
- **`CanvasGeometryTests`:** every bar combination, checking grid sizes, cells ≥ 130 × 105, the bar rectangles, and slot counts (6 / 3 / 2).
- **`PanelBarsTests`:** slots, normalise, round trip, and turning a bar off keeps its slots.
- **`CardGridTests`:** `WithBounds` shrinks and drops cards, and logs.
- **`LayoutEditingTests`:**
  - first start is the blank canvas, unlocked, with 27 free cells;
  - Default layout;
  - turning bars on and off (grid sizes; a 3×3 card shrinks with the footer);
  - filling a bar slot by menu;
  - lock and restart;
  - reset gives the blank canvas.
- **`PanelLayoutRenderTests`:**
  - the cases run on the Default layout plus bar variants (header+footer+left with every bar slot filled with worst-case values; right bar; blank canvas unlocked);
  - containers include bar slots;
  - the existing grid cases use the standard geometry.

## Risks / Trade-offs

- [Existing users lose the header] → their saved grid loads without bars. "Default layout" is one click away, and the README says so.
- [Notice banner covers the top of the panel] → only while a notice lasts.

## Changes during implementation

- **Header and footer gap:** they sit 4 px from the grid (not 8), so a header-only grid matches the old one (y 52–394, cells ≈ 132.9 × 108.7).
- **`BarItem` fit rule:** the value goes from 36 px down to 28 px. If the line still doesn't fit, the fallbacks are, in order:
  1. drop the unit;
  2. keep only the last word of the name, with the unit;
  3. drop the name.

  Very long text (a model name) is shortened with "…". Dropping the unit comes before shortening the name, which would have given unreadable names like "3" for "Chassis 3".
- **Fitting the grid:** `PanelView.Apply` fits the grid to the bars' space with `WithBounds`, and `MainWindow` keeps the fitted grid as the one it edits and saves.
- **Rename:** `PanelView.Drop` is now `DropCard`, so it no longer hides `UIElement.Drop`.
