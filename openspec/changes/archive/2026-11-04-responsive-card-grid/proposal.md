# Proposal

## Why

The card layout just built has two kinds of cards:
- **main cards:** fixed CPU/GPU heads, 1–3 equal presets;
- **secondary cards:** fixed placeholders inside the main cards.

Only the secondary cards can be chosen, and no card can be resized. The user wants every card to be the same kind of object ("a card should be a card"). Each card can be configured (what it shows) and sized, and its content adapts to the size it's given.

## What Changes

- **One kind of card on a grid:** under the fixed header, the panel is a grid of **9 columns × 3 rows** (cells ≈ 133 × 109 px, 8 px apart, y 52–396).
  - Each card occupies a rectangle of cells (W×H, from 1×1 to 9×3) at a chosen position.
  - Cards never overlap.
  - Free cells stay empty.
- **Card content:** one catalogue for every card.
  - **Overviews:** CPU, GPU 1, GPU 2 (gauge and stats, as the current heads), Fans, Storage, Network.
  - **Single readings:** every reading the sensor service sends, plus uptime and the LM Studio model (the current secondary card catalogue).
- **Responsive content:** each content has variants, from simplest to richest, each with a minimum size in cells. A card shows the richest variant that fits its size, scaled up to fill the card (never below its design size, so text stays at the readable minimums).
  - **CPU at 1×1:** its load. **At 2×1:** load and temperature. **At 2×2:** gauge, temperature and power. **At 3×2:** the full head (gauge, temperature, power, RAM). **At 4×3:** the same, larger.
  - **A single reading at 1×1:** name, value and bar. **At 2×2:** a gauge (percentages) or a larger value.
  - **Fans, Storage and Network:** one small tile per item, one per cell; "+N" in the last cell when they don't all fit.
- **Editing while unlocked:**
  - the free cells show as faint dashed outlines;
  - **right-click a free cell** → **Add card** ▸ catalogue: the new card takes the content's default size, reduced to the space free there;
  - **right-click a card** → **Show** ▸ catalogue, **Size** ▸ sizes that fit (others disabled), **Remove**;
  - **drag a card** with the left button: it snaps to the cell under the pointer. A drop that would overlap another card or leave the grid is refused, and the card goes back.
  - Dragging the header or a free cell still moves the panel window, as today.
- **Lock = save:** "Lock panel" saves the card grid, as it saved the card layout, and changes made while unlocked are not saved until then. **Reset panel** restores the default grid with the other settings.
- **Layout submenu:** the 1/2/3-card presets are replaced by **Restore default cards** and **Remove all cards** (unlocked only).
- **Default grid:** looks like today's panel, with fans as separate cards:
  - CPU overview 3×2 at the left, AIO pump / CPU fan / CPU OPT under it;
  - GPU 1 overview 3×2, then GPU 1 fan / Chassis 3 / 990 PRO temperature;
  - GPU 2 overview 3×2, then GPU 2 fan / Chassis 5 / MP700 PRO temperature.

Assumptions (minor, recorded here):
- **Cell count:** 9 × 3 cells keeps today's proportions. Three 3-column cards are 415 px wide (today 416/414), and a 1×1 cell (133 px) matches the current minimum secondary card width.
- **Overview height:** the full CPU/GPU head is designed at 3×2 (415 × 227 px), 19 px shorter than today's head. Its gauge becomes ~186 px instead of 206 px. Bigger cards scale it up.
- **Scaling:** uniform (no stretching). Leftover space is split evenly around the content.
- **No overlap fixing:** moving or resizing never pushes other cards; the user moves them first.
- **Old settings:** a saved `layout` from the previous change (presets and placeholders) is not converted. The panel starts with the default grid and logs it once.
- **Header:** stays fixed (uptime, network, date, clock).

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-card-layout`:
  - **Removed:** presets, main card types, placeholders and secondary card assignment.
  - **Added:** card grid, card contents, responsive content, moving, resizing, adding/changing/removing cards.
  - **Modified:** edit mode and saving on lock for the grid. Also update the main spec's TBD Purpose at archive.
- `panel-controls`:
  - "Right-click menu": the Layout submenu items change; card and free-cell menus open while unlocked.
  - "Manual positioning": dragging a card moves the card, not the panel.
  - "Position lock": locks the grid instead of the presets.
- `sensor-panel-display`: "Panel structure" now describes cards on the grid.

## Impact

- **Replaced in `src/PcStatDisplay/Layout/`:**
  - `CardLayout` and `SlotGeometry` → `CardGrid` (cards: content, column, row, width, height; default; validation; JSON) and `GridGeometry` (cell rectangles, fit and overlap checks);
  - `SensorCatalog` grows into `CardCatalog` (overviews plus single readings, with each content's variants and default size).
- **Replaced in `src/PcStatDisplay/Controls/`:**
  - `MainCard` → `GridCard`: border, title, variant chosen by size, uniform scaling;
  - `CpuHead`/`GpuHead` become the overview's largest variant (3×2 design size), with smaller variants added;
  - `StatTile` is the 1×1 variant of a single reading; a gauge variant is added;
  - `SlotPlaceholder` → `FreeCell`.
- **`src/PcStatDisplay/PanelView.xaml(.cs)`:** `Apply(CardGrid, locked, menus)`, plus the drag preview while moving a card.
- **`src/PcStatDisplay/MainWindow.xaml.cs`:**
  - card, free-cell and Layout menus;
  - card dragging (left button on a card while unlocked) versus panel dragging;
  - save on lock, and reset.
- **`src/PcStatDisplay/Hosting/PanelSettings.cs`:** `Grid` replaces `Layout` (an old `layout` is ignored and logged).
- **Tests:**
  - `CardGridTests` (default, overlap, bounds, move, resize, JSON);
  - `GridGeometryTests`;
  - `CardCatalogTests` (variants, coverage);
  - `PanelLayoutRenderTests` (every content at every size it allows, worst-case values; default and edit-mode grids);
  - `LayoutEditingTests` (add, move, resize, remove, lock, restart, reset).
- **`README.md`:** "Building your layout" rewritten for the grid.
- No change to the sensor service, the protocol, the installer or window placement.
