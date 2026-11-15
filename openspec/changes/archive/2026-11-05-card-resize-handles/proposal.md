# Proposal

## Why

Cards can only be resized through Canvas ▸ Size, one menu pick at a time. A big CPU/GPU card keeps its head at normal size and fills the rest with placeholders even when nobody uses them, so the card doesn't grow with its size. The user wants cards to be **resized directly**, from any edge or corner, and their content to **grow with the card**.

## What Changes

- **Resize handles (while unlocked):** every card has invisible grips on its four edges and four corners, and the mouse cursor shows the resize direction there.
  - Dragging a grip moves that edge or corner. An outline snaps to the cell lines in the card's colour, or red where the card would overlap another card or leave the grid.
  - Releasing applies the new position and size. Dragging the left or top edge also moves the card's top-left corner.
  - The smallest size is 2×1. Esc cancels the drag.
  - The middle of the card still drags the whole card. Canvas ▸ Size stays.
- **Everything grows with the card:** single readings scale up to fill the card. A CPU/GPU card bigger than its head keeps the head at design size and **always shows the leftover area as placeholders** (empty or filled), as before (user feedback during apply: placeholders must stay visible on cards placed on the canvas).
- **Unchanged:** groups (Fans, Storage, Network) still show one item per 2×2 / 2×1 block, so they show more items as they grow.

Assumptions (minor, recorded here):
- **Grip sizes:** edge zones are 8 px wide; corner zones are 16 × 16 px. Grips exist only while unlocked.
- **Cursors:** ↔ / ↕ on the edges, ⤡ / ⤢ on the corners.
- **Visible marks:** a small mark in the bottom-right corner of each card hints that it can be resized, while unlocked.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-card-layout`:
  - "Resizing cards": resize handles on edges and corners, plus the Size menu.
  - "Responsive card content": CPU/GPU cards scale up when they have no placeholder reading.
  - "Placeholders in overview cards": placeholders always shown, emptying one keeps it.

Builds on `finer-square-grid` (not archived yet). Archive it first.

## Impact

- **`GridGeometry`:** a `Resize(GridCard, ResizeEdge, Point)` that snaps edges to cell lines.
- **New `Layout/ResizeEdge.cs`:** `[Flags] Left/Top/Right/Bottom`.
- **`PanelView`:**
  - resize grips for every card while unlocked, with cursors and a corner mark;
  - resize drag (`BeginResize` / `ResizeTo` / `DropResize`, and Esc);
  - an `onResize` callback.
- **`CardView`:** overviews always lay out their placeholders when bigger than their head.
- **`MainWindow`:** `onResize` changes the grid (`CardGrid.Reframe`).
- **`CardGrid`:** `Reframe(index, col, row, w, h)`, which also changes the card's position.
- **Tests:** geometry resize snapping for every edge, `Reframe`, the resize drag in `LayoutEditingTests` (accepted, refused, left/top edge moves the card), placeholders always visible on big overviews.
- **`README.md`.**
