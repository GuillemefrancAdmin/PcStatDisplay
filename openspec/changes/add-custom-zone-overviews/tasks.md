# Tasks

## 1. Zone content and card model

- [x] 1.1 Add `CardKind.Zone` and a hidden `zone` entry to `CardCatalog` (outside `Groups`, neutral accent, one variant), and a `Name` property on `GridCard` (omitted when null). Verify with a `CardCatalogTests` case: `zone` is known but not listed in any menu group.
- [x] 1.2 Add the zone size rule (`CardGrid.SizeRule` / `MinSizeOf` / `SizeFits` / `InBounds`): a zone card fits only at its own `W × H`. Normalise its `Inner` (unknown, overlapping or out-of-bounds cards dropped and logged; an empty zone removed and logged). Verify with `CardGridTests` cases for an over-sized inner card, an overlapping inner card and an empty zone.
- [x] 1.3 Implement `CardGrid.ZoneFor(cells)`: grow to every touched non-separator card, repeating until stable; null when no card is touched. Verify with tests for a partly covered card, a chain of growth, a zone touching only a separator, and an empty zone.
- [x] 1.4 Implement `Group(zone, name)`, `Ungroup(index)` and `Rename(index, name)`. Verify with tests: Group then Ungroup gives back the same cards at the same cells, and Group keeps the cards' readings, labels, gauge, ShowMax/ShowTotal, Max, Text and Plain.
- [x] 1.5 Make `Duplicate`, `Move`, `Remove`, `SetPlain`, `Flip` (position mirrored, `Inner` kept) and `FillWith` (skips `zone`) handle zone cards. Verify with a test per operation on a grid holding a zone card.

## 2. Cell-size conversion

- [x] 2.1 Convert zone cards in `ConvertTo` by recursion over a sub-grid the zone's size (design §5), recomputing the zone's `W × H` from the converted bounding box. Verify with `CellSizeTests` cases: Medium → Large and Medium → Small keep the arrangement. A CPU card with placed readings inside a zone keeps them. A zone whose cards all drop is removed and logged.
- [x] 2.2 Implement `CardGrid.PlaceOverview(saved, col, row)`: convert from the saved cell size, then add only if the zone fits at the cell. Verify with tests: same size, different cell size, and no room (grid unchanged).

## 3. Saved overviews in settings

- [x] 3.1 Add `SavedOverview(Name, CellSize, W, H, Cards, Saved)` and `PanelSettings.Overviews`, with helpers to add, rename and delete (unique, trimmed, non-empty names; the default "Overview N" picks the first free number). Verify with `PanelLayoutTests`: a JSON round-trip, an old settings file without the field loads with none, duplicate and empty names are refused, and Reset panel clears them.
- [x] 3.2 Verify a layout holding zone cards round-trips through lock/save, My layouts `SavedLayout.ToGrid`, and export/import (`SaveTo` / `LoadFrom`) with a test that compares the grids.

## 4. Drawing

- [x] 4.1 Draw zone cards in `CardView`: frame and tint (none when plain), each inner card as a nested `CardView` at its cells, inner targets mapped to the zone card's `CanvasTarget.Card`, the name as tooltip, no free-cell placeholders, and no resize grips in `PanelView`. Verify with a `PanelLayoutRenderTests` case that renders a zone holding a GPU load gauge and a fan line, and checks the nested views' positions and that hit-testing an inner card returns the zone card's target.

## 5. Zone tool and menus

- [x] 5.1 Add zone mode to `PanelView`: cross cursor, press-drag snapped to cells, a live `_preview` of the `ZoneFor`-grown rectangle, mouse-up callback, and Escape / right click / lock cancel. Verify with a `LayoutEditingTests` case that simulates the drag and checks the reported cell rectangle, and one that checks Escape leaves the grid unchanged.
- [x] 5.2 Factor the Edit text dialog into a `PromptName(title, initial, validate)` single-line prompt that shows the validation message. Use it for Create, Rename (saved overview) and Rename (placed card). Verify the Edit text card behaviour is unchanged with the existing tests.
- [x] 5.3 Wire Canvas ▸ **Create overview from zone** (enabled only while unlocked): zone → name → save the definition at once → `EditGrid(Group(...))`. "No card in zone" shows a message and changes nothing. Verify with a `LayoutEditingTests` case: after Create, the settings hold the overview and one Undo brings back the separate cards.
- [x] 5.4 Add the **My overviews** group to `AddCatalogue` (Add card, click to add, Show), or "(none)" disabled. Picking places a copy via `PlaceOverview`, and "doesn't fit" shows a message. Verify with a test that picks an overview from a free cell's menu and finds the zone card at that cell.
- [x] 5.5 Add Canvas ▸ **My overviews ▸** (Rename… / Delete per entry, enabled while locked too) and the zone card's own menu section (Rename…, Plain, Duplicate, Ungroup, Remove, headed by its name). Verify with `MenuItemNamed` / `TargetMenuFor` tests. Deleting a saved overview leaves placed copies unchanged.
- [x] 5.6 Document the zone tool, My overviews and the zone card menu in README.md next to My layouts. Verify the README section matches the menu item names.

## 6. Integration

- [x] 6.1 Run `dotnet build PcStatDisplay.sln` and `dotnet test PcStatDisplay.sln`, all green.
- [ ] 6.2 Publish and deploy the panel. On the real panel:
  - trace a zone around two cards, name it, and check it becomes one card;
  - place a copy from My overviews on another free cell;
  - switch cell size;
  - Ungroup;
  - lock and restart, then check the saved overview and the placed cards survive.

## Workflow follow-up

- Archive the change with `/opsx:archive` after review, and sync the `custom-overviews` and `panel-card-layout` specs.
