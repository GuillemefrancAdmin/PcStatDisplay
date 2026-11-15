# Design

## Decisions

- **Model:**
  - **Storage:** `GridCard.Head` is a list of reading ids per stat (null = default, `""` = `HeadStats.Cleared`, emptied). It is serialized only when not null. `SetHead` stores null for the default reading and drops the list when it is all null.
  - **Defaults:** they live in `HeadStats` (per overview content), so the visuals, the menu and the model agree.
- **Visuals:** each stat has a zone in the head's design coordinates.
  - **CPU:** three full-width rows.
  - **GPU:** two half-width pairs, then the full-width VRAM row.
  - **Drawing:** `HeadStat` draws the default look when the stat shows its default reading. Otherwise it draws a compact `StatTile` (inset 3).
  - **Hit zone:** a transparent `Rectangle` on top carries `CanvasTarget.HeadSlot(index, stat)`, with a dashed outline while unlocked. The zones scale with the card like the rest of the head.
- **Interaction:**
  - `PanelView.OnCardDown` returns early (no drag, not handled) when the press is on a head stat, so the window's left-click handler opens `AddMenuFor` (the readings plus Default).
  - Right-click uses the same `HeadSlot` target in the Canvas menu.
  - Cards still move by dragging their gauge, title or empty areas.
- **Narrow tiles:** `StatTile` tries these steps in order:
  1. value and unit inline;
  2. unit up (when the name and unit fit);
  3. value down to 28 px;
  4. unit up anyway, with the name trimmed;
  5. value trimmed.

## Risks / Trade-offs

- [GPU half-width stats are ~95 px: long names get "…"] → accepted; numbers stay whole, and the full-width VRAM row fits any reading.
- [A press on a stat no longer drags the card] → the gauge and title still drag it; resize grips are unchanged.
