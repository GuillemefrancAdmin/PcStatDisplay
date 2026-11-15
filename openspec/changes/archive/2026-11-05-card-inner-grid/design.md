# Design

## Decisions

- **Coordinates:** placed readings are `GridCard`s relative to their card (`Inner`). A card's cells form a `GridGeometry(cardRect, W, H)` with the same cell size as the canvas, so `GridGeometry.Resize` and `Rect` work unchanged for inner grips.
- **Validity (`InnerFits`):**
  - inside the card;
  - not over the head (the variant's minimum size, top-left);
  - at least 2×1;
  - no overlap with the other placed readings.
- **Order and fitting:** placed readings keep their order. `FitInner` keeps the earlier ones when the area shrinks.
- **Rendering:** a placed reading is a nested `CardView`, so it gets the reading card's variants and scaling. Its `Tag` is overridden to `InnerCard`.
- **Grips:** a placed reading's grips are added before the card's own grips, so the card's outer-edge grips stay on top. `ResizeGrip.Inner` selects which one a grip resizes.
- **Migration:** `ConvertSlots` maps the former block order (right of the head, then below; 2×2, 2×1 in a last single row) to cell rectangles.

## Risks / Trade-offs

- [Placed readings can't be dragged to another cell] → resize from the left or top edge moves them; Empty and re-add moves them anywhere.
- [A press on a placed reading drags the whole card] → as before; grips resize the reading.
