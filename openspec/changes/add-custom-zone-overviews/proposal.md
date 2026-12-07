# Proposal

## Why

The built-in overviews (CPU, GPU 1, GPU 2, Fans, Storage, Network) are fixed. Users build their own groups of cards on the canvas, such as "GPU 1 load + VRAM + fan + temperature". Today there is no way to keep such a group and use it again: they have to rebuild it card by card on every layout. Letting users turn a group of cards into their own overview makes their layouts reusable.

## What Changes

- New **zone tool** (Canvas ▸ **Create overview from zone**, while unlocked): the user drags a rectangle on the grid around the cards they want. The zone snaps to cells and grows to take in every card it touches, so no card is cut.
- After tracing, the user names the zone. It is saved at once as a **custom overview** in the panel settings, also while locked, like My layouts. On the canvas, the cards in the zone become one **zone overview card** in the same place, as a single undoable step.
- A zone overview card is **one card**: it moves, duplicates and is removed as a whole. It draws each of its cards inside it at the same relative position, size, content and style. Its size is fixed to its contents.
- The catalogue (Add card, click-to-add, Show) gets a **My overviews** group listing the saved custom overviews. Picking one places an **independent copy** at that cell if it fits there.
- Canvas ▸ **My overviews ▸** lists the saved overviews with **Rename…** and **Delete**. Renaming or deleting a saved overview never changes copies already on the canvas.
- A zone overview card's menu offers **Rename…**, **Plain (no background)**, **Duplicate**, **Ungroup** (turns it back into separate cards at their places) and **Remove**.
- Placed zone overview cards are self-contained. My layouts, export/import, undo, flip, and cell-size changes treat them like any other card.

## Capabilities

### New Capabilities
- `custom-overviews`: creating custom overviews by tracing a zone around cards, saving and managing them (rename, delete), placing independent copies from the catalogue, and how a zone overview card behaves on the canvas (one card, fixed size, ungroup, saved with the layout, cell-size conversion).

### Modified Capabilities
- `panel-card-layout`: the Canvas menu requirement gains Create overview from zone, My overviews, and the zone overview card's own section.

## Impact

- **Layout model** ([CardGrid.cs](../../../src/PcStatDisplay/Layout/CardGrid.cs), [CardCatalog.cs](../../../src/PcStatDisplay/Layout/CardCatalog.cs)): a new `zone` content kind whose `GridCard.Inner` holds whole cards with zone-relative cells. It needs normalising, bounds, cell-size conversion, flip and duplicate support. It also needs new grid operations: group a zone, place a saved overview, ungroup.
- **Settings** ([PanelSettings.cs](../../../src/PcStatDisplay/Hosting/PanelSettings.cs)): a new list of saved custom overviews, saved at once. Older settings files load unchanged.
- **Drawing** ([CardView.cs](../../../src/PcStatDisplay/Controls/CardView.cs)): a zone overview card draws its inner cards as nested card views.
- **Editing UI** ([PanelView.xaml.cs](../../../src/PcStatDisplay/PanelView.xaml.cs), [MainWindow.xaml.cs](../../../src/PcStatDisplay/MainWindow.xaml.cs)): the zone drawing mode with a snapped outline preview, the name dialog, the catalogue group, the My overviews menu, and the zone card's menu.
- **Tests**: layout model, settings round-trip, and render tests in `tests/PcStatDisplay.Tests`.
- No change to the sensor service or the pipe protocol.
