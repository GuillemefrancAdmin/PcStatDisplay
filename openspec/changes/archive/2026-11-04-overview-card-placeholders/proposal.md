# Proposal

## Why

On the card grid, a CPU or GPU overview card bigger than its head (e.g. 4×3 or 9×3) scales the head up to fill the card. The user wants those cells used instead: every main card should show its remaining cells as placeholders for small cards, as the earlier main cards did with their fan strips.

## What Changes

- **Head at normal size:** a CPU / GPU overview card draws its head (the richest variant that fits) at its normal size in the card's top-left cells. It no longer scales up.
- **Placeholders in the leftover cells:** every other cell of the card is a **placeholder** inside the card. While unlocked it is a dashed outline; right-clicking it opens the single-reading catalogue (Fans, Temperatures, Load, Power, Memory, Storage, Network, Other) and **Empty**. A filled placeholder shows that reading as a 1×1 tile inside the card.
  - Example: a CPU card at 4×3 has its head in 3×2 and 6 placeholders: column 4 of rows 1–2, and all of row 3.
- **Locked:** filled placeholders show their tiles, and empty ones are blank space in the card.
- **Card menu:** right-clicking the head area still opens the card's own menu (Show, Size, Remove). Dragging anywhere on the card moves it.
- **Saving:** the placeholder contents are saved with the card, in placeholder order (row by row). Like the grid, they are saved on lock.
  - Resizing keeps the list, so a card shows its first placeholders again when it grows back.
  - Showing another content keeps the list for when the card shows an overview again.
- **Unchanged:** single readings and group cards (Fans, Storage, Network) keep scaling or filling their cells as today. The default grid has no leftover cells in its 3×2 overviews, so it looks the same.

Assumptions (minor, recorded here):
- **Readings only:** placeholders hold single readings, not overviews or groups.
- **Separators:** a thin line separates the head from the placeholders.
- **Unknown readings:** a saved placeholder with an unknown reading loads empty, and this is logged.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-card-layout`:
  - "Responsive card content": overviews no longer scale up; leftover cells become placeholders.
  - "Layout saved on lock": placeholder contents are saved.
  - Added "Placeholders in overview cards".

## Impact

- `Layout/CardGrid.cs`: `GridCard.Slots`, `CardGrid.SetSlot`; `Normalise` clears unknown slot ids.
- `Controls/CardView.cs`, `Controls/CardVisuals.cs`: overview head at design size in its cells, plus placeholder cells (tile or dashed `FreeCell`) with their own menus.
- `PanelView.Apply`: a placeholder menu callback.
- `MainWindow`: the placeholder menu (catalogue + Empty).
- Tests: `CardGridTests`, `LayoutEditingTests`, `PanelLayoutRenderTests`.
- `README.md`.
