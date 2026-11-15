# Design

## Context

- **Overview cards today:** `CardView` builds every content's variant at its design size and scales it up with a `LayoutTransform` to fill the card. Group cards are built unscaled, one tile per cell.
- **`GridCard(Content, Col, Row, W, H)`:** saved in `PanelSettings.Grid` on lock.
- **`PanelView.Apply(grid, locked, cardMenu, cellMenu, onMove)`:** sets each card's `ContextMenu` and drag handlers while unlocked. `FreeCell` draws a dashed outline with "Right-click to add".

## Decisions

### Model
- **`GridCard`:** gains `IReadOnlyList<string?>? Slots = null`, the reading id per placeholder, row by row (null = empty). It's absent from JSON when null; older grids load unchanged.
- **`CardGrid.SetSlot(cardIndex, slot, id)`:** grows the list with nulls as needed.
- **Keeping slots:** `Resize` and `Show` keep `Slots` (`with` keeps the property).
- **`Normalise`:** an unknown slot id (`SensorCatalog.IsKnown` false) becomes null, with a warning.

### Placeholder cells
`CardView.SlotCells(card, variant)` gives the cells of the card outside the head region (`variant.MinW × variant.MinH` at the top-left), row by row, as rectangles relative to the card. For a cell at relative column i and row j:
- `x = i·(CellW + 8)`, `y = j·(CellH + 8)`;
- size `CellW × CellH`.

Only CPU / GPU overviews have slots.

### Drawing (overview cards)
- **Head:** the variant is built at its design size (the head region minus the title row and insets), with scale 1, and the title row spans the head region. A 1 px `CardEdge` line runs along the head region's right edge and bottom edge where placeholders follow.
- **Filled slot:** a `StatTile` 1×1 (inset 6), vertically centred in its cell. Its `ContextMenu` is the slot menu while unlocked.
- **Empty slot:** a `FreeCell` sized to the cell while unlocked, with the slot menu; nothing while locked.

### Menus
- `PanelView.Apply` gains `Func<int, int, ContextMenu?>? slotMenu` (card index, slot index), passed to `CardView`.
- `MainWindow.SlotMenu`: one submenu per `SensorCatalog` group (the current reading checked), a separator, then **Empty**. Choosing calls `EditGrid(_editGrid.SetSlot(...))`.

The slot element's own `ContextMenu` wins over the card's, because WPF opens the nearest one. A left-button press on a slot bubbles to the card, which starts the card drag.

### Tests
- **`CardGridTests`:**
  - `SetSlot` grows the list;
  - resize and show keep slots;
  - `Normalise` clears unknown slot ids;
  - JSON round trip with slots.
- **`CardViewTests`** (in `LayoutEditingTests`'s file or new):
  - a CPU 4×3 card: scale 1, 6 slot cells;
  - unlocked: 6 `FreeCell`s inside the card;
  - a filled slot shows a `StatTile`;
  - locked: empty slots draw nothing.
- **`LayoutEditingTests`:** fill a placeholder through its menu, Empty it, and a lock/restart keeps it.
- **`PanelLayoutRenderTests`:** the overview cases at bigger sizes now render with empty placeholders (unlocked). Add `max` cases with every placeholder of a 9×3 CPU / GPU card filled, cycling the catalogue.

## Risks / Trade-offs

- [A big overview card now shows a small head plus many placeholders] → the user asked for this. To make the head bigger, the user can place a 2×2 single-reading gauge in the card instead.
