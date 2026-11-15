# Spec Delta

## ADDED Requirements

### Requirement: Readings placed in overview cards
A CPU or GPU overview card bigger than its head SHALL draw its head (the richest variant that fits) at its design size in its top-left cells. The rest of the card is its free area, made of the canvas cells.

While the panel is unlocked:
- **Free cells:** every free cell of the free area SHALL be drawn as a dashed "+" placeholder of one cell.
- **Placing a reading:** a click or Canvas on a free cell SHALL offer the single-reading catalogue. Choosing a reading SHALL place it 2×1 from that cell (from the cell to its left when it is the last free cell of its row). Nothing is placed when 2×1 does not fit.
- **Placed readings:**
  - Each SHALL be drawn as a small card at its cells, with the variants of a reading card of that size.
  - Each SHALL have resize grips on its edges and corners, snapped to the cells, at least 2×1. A resize SHALL be refused (red outline) when it would cover the head or another placed reading, or leave the card.
  - Canvas on a placed reading SHALL offer the single-reading catalogue (current checked) and **Empty**, which removes it.

While locked, placed readings SHALL show, and free cells SHALL be blank. Placed readings that no longer fit after the card is resized or shows another content SHALL be removed. Settings with the former placeholder blocks SHALL be converted to placed readings at the same cells.

#### Scenario: Place and resize a reading
- **WHEN** the panel is unlocked, the user clicks the "+" at column 7, row 1 of an 8×5 CPU card, chooses Temperatures ▸ VRM, then drags its bottom edge down two rows
- **THEN** VRM shows 2×1 at that cell, then 2×3

#### Scenario: Refused over the head
- **WHEN** the user drags the left edge of that reading over the head
- **THEN** the outline is red and the reading keeps its size

#### Scenario: Card made smaller
- **WHEN** a 9×5 CPU card with a reading at columns 7–8 is resized to 7×5
- **THEN** that reading is removed; readings that still fit stay

## REMOVED Requirements

### Requirement: Placeholders in overview cards
**Reason:** replaced by "Readings placed in overview cards" (canvas cells, resizable readings).
**Migration:** saved `slots` are converted to placed readings on load.
