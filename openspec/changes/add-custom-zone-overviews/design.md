# Design

## Context

See proposal.md for motivation and specs/custom-overviews/spec.md for the behaviour.

Current state that shapes the approach:
- The canvas is a `CardGrid` of `GridCard` records. A card's content id resolves through the static `CardCatalog`, which every renderer, size check and normaliser calls via `CardCatalog.Find(id)`.
- `GridCard.Inner` already holds cards with card-relative cells: readings placed in a CPU/GPU overview's free area, and readings along legacy separators. `CardView.AddInner` draws them as nested `CardView`s at `geometry.CellInCard(col, row)`, and `ConvertTo` converts them with their parent.
- Undo is a snapshot stack of `(CardGrid, Margin)` taken in `MainWindow.EditGrid`. Any change that returns a new `CardGrid` is undoable for free.
- My layouts live in `PanelSettings.Layouts`, saved at once through `PanelSettings.Save`. Each is a `SavedLayout(CardGrid, CellSize, Saved, Name)`.
- Mouse editing lives in `PanelView` (drag, resize and line drags with a shared `_preview` outline). Menus are built in `MainWindow` (`AddTargetItems`, `AddCatalogue`, `FillCanvasMenu`). The Edit text dialog is a small modal window built in code.

## Goals / Non-Goals

**Goals:**
- One generic content id for every zone overview card, so the static catalogue and every `Find` call keep working.
- A placed copy is fully self-contained in the layout, so saving, layouts, export, undo and conversion need no lookups into the saved overviews.
- Reuse the existing nested-card drawing and the existing cell conversion rather than writing new ones.

**Non-Goals:**
- Editing the cards inside a placed zone card in place (moving, resizing or changing one inner card). Users ungroup, edit, and trace a new zone.
- Resizing a zone card or scaling its contents.
- Separators or lines inside a zone.
- Zones nested inside zones. A zone that touches a zone card takes it whole. Its inner cards stay a zone card, so nesting is allowed but never edited in place.
- Exporting or importing the saved overview definitions themselves (placed copies already travel with layouts).
- A title row on the zone card. The zone's cells are used by its cards, and the name shows in the menu heading and tooltip.

## Decisions

### 1. A single `zone` content id with the cards in `Inner`
A zone overview card is `GridCard("zone", col, row, w, h, Inner: [...cards with zone-relative cells])`. The card's name is stored in a new `Name` property. `CardCatalog` gets one hidden entry `zone` (`CardKind.Zone`, neutral accent, one variant from the smallest card), outside `Groups` like separators.

*Alternative considered:* one dynamic catalogue entry per saved overview (`custom.<guid>`). Rejected for three reasons. It makes the static catalogue depend on settings. It breaks "copies are independent": a deleted definition would leave unknown cards that `Normalise` drops. And it would need a lookup at render time.

### 2. Zone card size is fixed to the bounding box of its cards
`CardGrid.MinSizeOf("zone", …)` cannot answer for a zone card on its own, so size checks for `zone` use the card's own `W × H`. `SizeFits`/`InBounds` accept a zone card only at exactly its size, and resize and Size items are hidden for it. `Inner` is normalised so its cards stay inside `W × H` without overlap. If none is left, the card is removed and the removal logged.

### 3. Grid operations
New pure operations on `CardGrid`, each returning a new grid so undo and tests come free:
- `ZoneFor(Rect cells)`: grows the traced rectangle to the bounding box of every non-separator card it touches. It repeats until stable, since growing can touch more cards. Returns null if no card is touched.
- `Group(Rect zone, string name)`: removes the zone's cards and adds one zone card. Its `Inner` holds those cards with cells relative to the zone's top-left.
- `Ungroup(int index)`: replaces a zone card with its inner cards at absolute cells. Always fits, since they occupy the card's own cells.
- `PlaceOverview(SavedOverview o, int col, int row)`: converts `o` to the grid's cell size (Decision 5) and adds the zone card at the cell if it fits. Otherwise returns the same grid. No shrinking, unlike `Add`.
- `Rename(int index, string name)`.

`Duplicate`, `Move`, `Remove` and `SetPlain` work unchanged. `Flip` mirrors the zone card's position and leaves `Inner` alone, the same rule as CPU/GPU heads. `FillWith` skips zone contents.

### 4. Saved definitions in settings
`PanelSettings.Overviews: IReadOnlyList<SavedOverview>?`, where `SavedOverview(string Name, string CellSize, int W, int H, IReadOnlyList<GridCard> Cards, DateTime Saved)`. Settings are saved at once on create, rename and delete, like My layouts. Missing means none, so older files load unchanged. Reset panel already writes defaults, which clears the list. Names are unique (case-insensitive) and trimmed. The default name is the first free "Overview N".

### 5. Cell-size conversion by recursion through `ConvertTo`
To convert a zone card (in `ConvertTo` and in `PlaceOverview`), build a sub-`CardGrid` of its inner cards on two `GridGeometry`s the zone's size: from `(W, H)` cells on the source size, and to the target cell count over the same pixel area. Then call the existing `ConvertTo`. The zone's new `W × H` is the converted bounding box.

This reuses the span-rounding, grow-to-fit and nested-`Inner` handling, so CPU cards inside a zone keep their placed readings. Cards dropped by the sub-conversion are logged as usual.

*Alternative considered:* converting each inner rect directly, as `ConvertTo` does for readings in overview cards. Rejected because inner cards here are full cards with their own minimum sizes and variants, which the existing card path already handles.

### 6. Drawing and hit-testing
In `CardView`, a zone content draws its frame (border and tint, unless plain), then each inner card as a nested `CardView` at `geometry.CellInCard(col, row)`, the same as `AddInner`. Nested views are drawn with `IsHitTestVisible = false` on their targets and carry the zone card's `CanvasTarget.Card(index)`. Clicks, drags and right-clicks then act on the zone card (spec: "Clicks on its cards SHALL act on the zone overview card"). There are no free-cell placeholders inside, and the tooltip is the zone's name.

### 7. Zone tool in `PanelView`
`MainWindow` sets `PanelView.ZoneMode` and supplies a callback. In zone mode:
- the cursor is a cross and cards are not dragged;
- mouse-down on the canvas captures the mouse;
- mouse-move snaps the pointer to cells and shows `_preview` (accent `Palette.Text`, dashed) over the rectangle grown by `ZoneFor`, so the user sees the final zone while dragging;
- mouse-up ends the mode and calls back with the cell rectangle;
- Escape, a right click, or lock ends it with no callback.

`MainWindow` then opens the name dialog (the Edit text dialog factored into a one-line `PromptName(title, initial, validate)`). On OK it saves the definition, then `EditGrid(grid.Group(zone, name))`.

### 8. Menus
- `AddCatalogue` appends a **My overviews** group built from `_settings.Overviews`. A pick calls `PlaceOverview`. In Show, it replaces the card if the overview fits at the card's top-left with the card ignored.
- `FillCanvasMenu` builds **My overviews ▸** (Rename…/Delete per entry) and enables **Create overview from zone** while unlocked.
- `AddTargetItems` gives a zone card its own section (Rename…, Plain, Duplicate, Ungroup, Remove) instead of the regular card section.

## Risks / Trade-offs

- [Zone grown far beyond what the user traced, because large cards touch the edge] → The preview shows the grown zone live while dragging, so the user sees it before releasing.
- [Conversion to a smaller cell size drops inner cards] → Same rule and logging as canvas conversion. A zone left empty is removed and logged.
- [Saved definition made on a cell size where it later doesn't fit the grid (e.g. 12 columns wide, placed on Extra large)] → `PlaceOverview` returns the same grid and the panel says it doesn't fit. Covered by the "No room" scenario.
- [Every `CardCatalog.Find`/`MinSizeOf` call site that assumes variants define the size] → Route `zone` through one helper (`CardGrid.SizeRule`) and add a test that a zone card survives `Normalise`, `WithBounds`, `ConvertTo`, `Flip`, `Duplicate` and a settings round-trip.
- [Nested CardViews cost more to draw] → Zones are small. It is the same nesting as overview inner readings and redraws only on layout change.

## Migration Plan

Additive. A new optional settings field and a new content id. Older panels reading a newer settings file see an unknown `zone` content and drop it with the usual log line, so no crash. Rollback is reinstalling the previous build, which loses zone cards from the saved layout.
