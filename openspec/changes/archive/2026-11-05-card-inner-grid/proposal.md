# Proposal: Readings inside CPU / GPU cards follow the canvas cells

## Why

The free area of a big CPU / GPU card was split into fixed 2×2 / 2×1 placeholder blocks, bigger than the canvas cells, and a reading placed there couldn't be resized. The user wants placeholders in a card to follow the canvas size: the same small cells, with readings placed at the size they choose.

## What Changes

- **Free area cells:** the free area of an overview card (the cells outside its head) shows the canvas cells. While unlocked, each free cell is a dashed "+".
- **Placing a reading:** a click (or Canvas) on a free cell offers the single-reading catalogue. The reading is placed **2×1** from that cell (one column to the left from the last free cell of a row).
- **Placed readings:**
  - each is a small card with the same visuals as a reading card of that size (compact tile, tile, gauge, scaled);
  - it has **resize grips** on its edges and corners, like canvas cards: snapped to the cells, red where it would cover the head or another reading, minimum 2×1;
  - Canvas on it changes the reading or **Empty**s it.
- **Fitting:** placed readings that no longer fit after the card is resized or shows another content are removed. A non-overview content removes them all.
- **Older settings:** the former blocks (`slots`) are converted to placed readings at the same cells on load. Unknown readings are dropped and logged.
- **Interaction:** a press on a free cell of a card opens the menu instead of dragging the card. This fixes clicks on card placeholders, which the card drag used to swallow.

## Capabilities

### Modified Capabilities
- `panel-card-layout`: "Placeholders in overview cards" is replaced by "Readings placed in overview cards".

## Impact

- **Model:**
  - `GridCard.Inner`, `HeadSize`, `HasInnerArea`, `InnerFree`, `InnerFits`, `FitInner` and `ConvertSlots`;
  - `CardGrid.AddInner`, `SetInner` and `ReframeInner`; `Resize`, `Reframe` and `Show` fit the placed readings; `Normalise` converts and cleans;
  - `CanvasTarget.InnerCell` and `InnerCard` replace `CardSlot`.
- **Views:**
  - `CardView` draws the free area: a nested `CardView` per placed reading, and `FreeCell`s per free cell. `InnerCells` and `InnerViews` replace `SlotCells`;
  - `PanelView` adds grips for placed readings, with `onInnerResize`.
- **Window:** `MainWindow` updates the menus and `AddMenuFor`.
- **Tests:**
  - `InnerCardTests`, `LayoutEditingTests.Readings_in_overview_cards_use_the_canvas_cells_and_resize_like_cards`;
  - render "+slots" cases fill the free area with 2×2 / 2×1 readings, with containment checked against each small card.
