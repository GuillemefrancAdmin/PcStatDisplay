# Design

## Context

- **Card drag today:** `PanelView` handles left-button drags on a `CardView` (unlocked) to move it, with a snapped `_preview` outline, `onMove` and `Grid.Fits`. Card size changes only via Canvas ▸ Size (`CardGrid.Resize`, which keeps the top-left).
- **Overview layout:** `CardView` draws overviews at the variant's design size, with placeholders in 2×2 / 2×1 blocks (`SlotCells`), whatever the slots hold. Readings scale up (`Scale` ≥ 1 via `LayoutTransform`).

## Decisions

### Snapping a resize (`GridGeometry.Resize`)
```csharp
[Flags] public enum ResizeEdge { None = 0, Left = 1, Top = 2, Right = 4, Bottom = 8 }
public GridCard Resize(GridCard c, ResizeEdge edge, Point p)
```
- **Snapping:** each moved edge snaps to the nearest cell line. The vertical line index is ⌊(p.X − Area.X + Gap/2) / (CellW + Gap) + 0.5⌋, clamped 0…Columns; rows work the same way.
- **Clamping:**
  - left ≤ right − 2, so the width stays ≥ 2;
  - top ≤ bottom − 1, so the height stays ≥ 1;
  - lines outside the grid are clamped to it.
- **Result:** a card with the new col / row / w / h and the same content and slots. A pure function, unit-tested.

### Grips (`PanelView`, unlocked only)
- **Hit zones:** for each card, eight transparent `Rectangle` hit zones are added to `CardsHost` above the card:
  - edges are 8 px wide, along each side and inside the card, excluding the corners;
  - corners are 16 × 16 px.
- **Cursors:** `SizeWE`, `SizeNS`, `SizeNWSE` (top-left, bottom-right) and `SizeNESW` (top-right, bottom-left).
- **Corner mark:** a small 2-line mark (muted, 10 px) in the bottom-right corner of each card, drawn non-hit-testable.
- **Dragging:**
  - **Down:** `Handled = true` (no card move, no window move), capture the mouse, remember the card and edge.
  - **Move:** `PreviewRect(Geometry.Grid.Resize(card, edge, p))`, accent if `Grid.Fits(candidate, index)`, red if not.
  - **Up:** if it fits and changed, call `onResize(index, col, row, w, h)`; release.
  - **Esc** (key on the grip, which takes focus) or losing capture cancels.
- **Test hooks:** `BeginResize(CardView, ResizeEdge)`, `ResizeTo(Point)` and `DropResize()` are internal.

### Model
`CardGrid.Reframe(index, col, row, w, h)` uses the existing `Replace`, so it refuses when the result doesn't fit. `MainWindow` passes `onResize` to `PanelView.Apply`, calling `EditGrid(_editGrid.Reframe(...))`.

### Overview placeholders stay visible (revised during apply)
The first version scaled an overview with no slot reading to fill the card and hid its placeholders behind an "Add placeholder" item. User feedback: placeholders must stay visible on cards placed on the canvas. So `CardView` lays out the slot blocks whenever the overview is bigger than its head (`Cells(...)` not empty), with the head at design size, as before this change. There is no "Add placeholder" item. Single readings still scale to fill their card.

### Tests
- **`GridResizeTests`:**
  - each edge and corner snaps to the nearest line;
  - the minimum 2×1;
  - clamping to the grid;
  - the left/top edge moves the top-left corner.
- **`CardGridTests`:** `Reframe` is accepted, and refused on overlap.
- **`LayoutEditingTests`:**
  - resize drag on the right edge (accepted), on the top-left corner (moves the card), and over a neighbour (refused);
  - grips exist only while unlocked;
  - an 8×5 CPU card with no slot reading shows six empty placeholders at scale 1, and keeps them after its last reading is emptied.
- **`PanelLayoutRenderTests`:** the "+slots" cases cover big overviews.

## Risks / Trade-offs

- [Grips overlap the card's edges, so a drag starting near an edge resizes instead of moving] → 8 px zones; the middle still moves the card; the cursor shows which action applies.
