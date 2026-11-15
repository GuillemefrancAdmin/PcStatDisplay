# Proposal

## Why

The panel's content is fixed in XAML: three main cards (CPU, GPU 1, GPU 2), each with a hard-coded strip of fans. Each time the user wanted something different (fewer values, bigger gauges, fans grouped with their card), the layout had to be rewritten. Some readings the service already provides aren't shown at all (Tctl, board and VRM temperatures, drive temperatures and capacity, the LM Studio model). The user wants to build the panel from cards:
- a preset layout decides how many main cards there are;
- each main card shows CPU or GPU data in a fixed way;
- each main card has placeholders for small cards (fans, temperatures and other readings), which the user fills by right-clicking.

The layout is saved when the panel is locked, and kept until the next change.

## What Changes

- **Preset layouts:** a new **Layout** submenu in the right-click menu offers 1, 2 or 3 main cards side by side, of equal width. The 3-card preset is today's layout.
- **Main card type:** right-clicking a main card's title (while unlocked) chooses what it shows: **CPU** or **GPU 1** / **GPU 2**. Each type has a fixed head, as today:
  - **CPU:** load gauge, CPU temperature, package power, RAM used.
  - **GPU:** load gauge, GPU and memory temperatures, board power, power-limit %, VRAM used.

  A type can be used by only one card. Choosing a type that another card shows swaps the two cards.
- **Placeholders:** each main card has placeholders for secondary cards. Their number is automatic, from the card's width (a secondary card is at least 130 px wide):
  - a strip under the head;
  - in cards wider than the head, a two-row grid to the right of the head.

  This gives 3 placeholders per card with 3 cards, 6 with 2, and 21 with 1.
- **Secondary cards:** right-clicking a placeholder (while unlocked) opens a menu with the catalogue, grouped by kind, plus **Empty**. A secondary card shows a name (24 px), a value (40 px) with its unit, and a bar where it makes sense, in the style of today's fan cards. The catalogue has every reading the panel receives:
  - **Fans:** 7.
  - **Temperatures:** CPU, Tctl, board, VRM, GPU and VRAM ×2, both drives.
  - **Load:** CPU, GPU ×2.
  - **Power:** CPU, GPU ×2, power-limit % ×2.
  - **Memory:** RAM, VRAM ×2.
  - **Storage:** read, write, used %, free GB per drive.
  - **Network:** down, up.
  - **Other:** uptime, LM Studio model.
- **Edit mode = unlocked:**
  - **While unlocked:** empty placeholders are drawn as dashed outlines with "Right-click to add", and changes show at once.
  - **When locked:** empty placeholders disappear and the filled secondary cards of a row share its width. Right-clicking anywhere opens the normal panel menu.
- **Lock = save:** "Lock position" becomes **"Lock panel"**. It still locks the position, and it also locks and **saves the card layout** in `panel-settings.json`.
  - Changes made while unlocked are not saved until the panel is locked.
  - If the panel restarts while unlocked, it comes back with the last locked layout.
  - Position, monitor and lock state are still saved as soon as they change.
- **Reset:** a new **Reset panel** ▸ "Reset layout, position and settings" item puts every panel setting back to its default (as if `panel-settings.json` were deleted): default card layout, unlocked, automatic placement, default portrait turn, no remembered orientations. It works while locked, and the confirming submenu prevents accidental resets.
- **Default layout:** without a saved layout, the panel shows today's design: 3 cards (CPU, GPU 1, GPU 2), with the CPU fans in the CPU card and the GPU fan plus one chassis fan in each GPU card.
- **LM Studio model:** it comes back as a secondary card that can be placed anywhere.

Assumptions (minor, recorded here):
- The header (uptime, network, date, clock) stays fixed and is not configurable.
- "Any other PC stat" means every reading the sensor service already sends (`PanelSnapshot`) plus the LM Studio model. New hardware readings (CCD temperatures, clocks, per-core load) would need a sensor service and protocol change. That is a separate change, and the catalogue is built so that adding one is a one-line entry.
- At most 3 main cards, matching the 3 main types. Four cards would leave too little width for the 206 px gauge head.
- A main card wider than the head keeps the head at the left (414 px). The extra width goes to placeholders.
- Values that don't fit a 130 px secondary card first move their unit onto the name line, then step the value down, never below 28 px. The LM Studio model name wraps to two 24 px lines, then is shortened with "…".
- The layout is saved per Windows user, in the existing settings file. Unknown card ids (e.g. from a newer version) load as empty placeholders.

## Capabilities

### New Capabilities

- `panel-card-layout`:
  - preset main-card layouts and main card types;
  - placeholders sized from the card width;
  - the secondary card catalogue and assigning cards by right-click;
  - edit mode while unlocked;
  - saving on lock, and the default layout.

### Modified Capabilities

- `panel-controls`:
  - "Right-click menu" gains the **Layout** submenu and renames "Lock position" to "Lock panel";
  - "Position lock" becomes the panel lock (position and layout);
  - "Saved layout" stores the card layout, but only on lock.
- `sensor-panel-display`: "Panel structure" now describes cards built from the layout rather than a fixed set.
- `lm-studio-status`: "Loaded model display" shows the model in an "LM Studio model" secondary card instead of the removed MODEL line.

This change builds on `readable-panel-layout` (current sizes, fan strips) and `fit-panel-to-monitor` (both edit "Right-click menu" and `panel-settings.json`). Archive them first.

## Impact

- `src/PcStatDisplay/PanelView.xaml(.cs)`: the header stays in XAML. The cards area is built in code from the layout.
- New `src/PcStatDisplay/Layout/`:
  - `CardLayout` (preset, main card types, slot assignments, default, JSON);
  - `SlotGeometry` (placeholder rectangles from a card width);
  - `SensorCatalog` (secondary card definitions: id, group, name, unit, value, bar, accent).
- New controls:
  - `CpuHead` / `GpuHead` (today's card tops, split out of `PanelView.xaml` / `GpuCard.xaml`);
  - `MainCard` (border, title, head, placeholders);
  - `StatTile` (generalised `FanCard`: name, value, unit, optional bar, fit rules);
  - `SlotPlaceholder` (dashed outline in edit mode).
- `src/PcStatDisplay/MainWindow.xaml.cs`: Layout submenu, "Lock panel", right-click routing (placeholder and title menus while unlocked), save on lock.
- `src/PcStatDisplay/Hosting/PanelSettings.cs`: new `Layout` property (older files load with the default layout).
- `src/PcStatDisplay/ViewModels/MainViewModel.cs`: exposes the snapshot and the model state to the tiles. `GpuCardModel` case-fan fields are removed, since those fans are now tiles.
- Tests:
  - `CardLayoutTests` (defaults, JSON round trip, unknown ids, swaps, slot counts, collapse);
  - `SensorCatalogTests` (every snapshot reading has a tile);
  - `PanelLayoutRenderTests` (every preset with every tile, worst-case values).
- `README.md`: layout editing section and menu table.
- No change to the sensor service, the protocol, the installer or window placement.
