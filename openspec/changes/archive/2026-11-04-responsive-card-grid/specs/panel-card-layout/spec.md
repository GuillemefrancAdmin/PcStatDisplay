# Spec Delta

## REMOVED Requirements

### Requirement: Preset main-card layouts
**Reason**: Replaced by a grid where every card has its own size and position ("Card grid").
**Migration**: "Layout ▸ 1/2/3 cards" is gone. Size and place cards on the grid instead. "Layout ▸ Restore default cards" gives today's look.

### Requirement: Main card types
**Reason**: CPU and GPU are no longer a separate kind of card. They are overview contents that any card can show ("Card contents").
**Migration**: Right-click a card → Show ▸ Overviews ▸ CPU / GPU 1 / GPU 2.

### Requirement: Placeholders from card width
**Reason**: Placeholders inside main cards are replaced by free grid cells, each of which can hold a card.
**Migration**: None. A saved preset layout is not converted; the panel starts with the default grid.

### Requirement: Secondary card catalogue
**Reason**: Merged into one catalogue for all cards ("Card contents"), which adds overviews to the same single readings.
**Migration**: Every former secondary card is available as a single reading, with the same id.

### Requirement: Assigning secondary cards
**Reason**: Replaced by "Adding, changing and removing cards", which works on any card and on free cells.
**Migration**: Right-click a free cell → Add card, or a card → Show.

## ADDED Requirements

### Requirement: Card grid
Under the header, the panel SHALL be a grid of 9 columns × 3 rows, from x 10 to 1270 and y 52 to 396, with 8 px between cells (cells ≈ 133 × 109 px). Each card SHALL occupy a rectangle of whole cells: a column and row for its top-left cell, and a width and height from 1×1 to 9×3. Cards SHALL stay inside the grid and SHALL NOT overlap. A card spanning several cells SHALL also cover the gaps between them.

#### Scenario: Card rectangle
- **WHEN** a card is at column 3, row 0, size 3×2
- **THEN** it is drawn from x ≈ 433 to 847 and y 52 to ≈ 279, as one card with one border

#### Scenario: Overlap refused
- **WHEN** a saved grid has two cards covering the same cell
- **THEN** the later one is dropped when the grid is loaded, and the log says so

### Requirement: Card contents
Every card SHALL show one content from a single catalogue:
- **Overviews:**
  - **CPU:** load, temperature, package power, RAM used.
  - **GPU 1 / GPU 2:** load, GPU and memory temperatures, board power, power-limit %, VRAM used.
  - **Fans:** the 7 fans.
  - **Storage:** both drives' used %, temperature, read and write.
  - **Network:** down and up.
- **Single readings:** every reading the panel receives (fans, temperatures, loads, power, memory, storage, network) plus uptime and the LM Studio model. These have the same ids as before.

Each content SHALL have a default size used when it is added: 3×2 for CPU and GPU overviews, 4×2 for Fans and Storage, 2×1 for Network, and 1×1 for single readings.

#### Scenario: Catalogue groups
- **WHEN** the user opens a card's Show menu
- **THEN** it lists Overviews (CPU, GPU 1, GPU 2, Fans, Storage, Network) followed by the single-reading groups (Fans, Temperatures, Load, Power, Memory, Storage, Network, Other)

### Requirement: Responsive card content
Each content SHALL define variants, each with a design size and a minimum size in cells. A card SHALL show the richest variant whose minimum size fits the card. It SHALL scale that variant uniformly to fill the card, centred, never below its design size. All text SHALL keep the readability rules at design size: labels ≥ 24 px, main values ≥ 40 px, nothing overlapping or clipped. The variants are:
- **CPU and GPU overviews:**
  - 1×1: load value and bar;
  - 2×1: load and temperature;
  - 2×2: gauge, temperature and power;
  - 3×2: the full head (gauge and all its stats).
- **Single readings:**
  - 1×1: name, value with unit, and bar when the reading has one;
  - 2×2: percentages and loads show a gauge; other readings show the value larger.
- **Fans, Storage and Network:** one 1×1 tile per item, laid out one per cell in reading order. When there are more items than cells, the last cell shows "+N" (the number of items not shown) instead of an item.

CPU and GPU overviews at 2×2 and bigger SHALL show a title row with an accent pill. It holds the full name ("GPU 2 · Gigabyte RTX 5060 Ti") from 3 columns wide, and the short label ("GPU 2") below that. All other cards carry their names inside their tiles or gauges.

#### Scenario: CPU overview sizes
- **WHEN** a CPU overview card is resized from 3×2 to 1×1
- **THEN** it shows the full head at 3×2, the gauge with temperature and power at 2×2, load and temperature at 2×1, and only the load at 1×1

#### Scenario: Bigger is larger
- **WHEN** a GPU 1 overview card is 4×3
- **THEN** it shows the full head scaled up to fill the card, with text larger than at 3×2

#### Scenario: Group too small
- **WHEN** a Fans card is 3×1
- **THEN** it shows the first two fans and its third cell reads "+5"

### Requirement: Moving cards
While the panel is unlocked, dragging a card with the left mouse button SHALL move it. A preview outline snaps to the cell under the card's top-left corner. Releasing SHALL place the card there if it stays inside the grid and overlaps no other card. Otherwise the card SHALL go back where it was. Dragging the header or a free cell SHALL move the panel window, as before.

#### Scenario: Move to free cells
- **WHEN** the user drags a 1×1 card onto a free cell
- **THEN** the card moves to that cell

#### Scenario: Move onto another card
- **WHEN** the user drops a card where it would overlap another card
- **THEN** the card returns to its previous place and nothing else moves

### Requirement: Resizing cards
While the panel is unlocked, a card's menu SHALL have **Size** ▸ every size from 1×1 to 9×3 that keeps the card's top-left cell. Sizes that would leave the grid or overlap another card SHALL be shown disabled. The current size is checked. Choosing a size SHALL resize the card at once, and its content SHALL switch variant as needed.

#### Scenario: Size blocked by a neighbour
- **WHEN** a 1×1 card has another card directly to its right
- **THEN** in its Size menu, 2×1 is disabled and 1×2 is enabled if the cell below is free

### Requirement: Adding, changing and removing cards
While the panel is unlocked:
- right-clicking a free cell SHALL open **Add card** ▸ the catalogue. The new card SHALL take the content's default size if it fits at that cell. Otherwise it SHALL take the largest smaller size that fits, down to 1×1.
- right-clicking a card SHALL open its menu with **Show** ▸ the catalogue (current content checked; the size is kept), **Size** (see "Resizing cards") and **Remove**.
- the panel menu's **Layout** submenu SHALL offer **Restore default cards** and **Remove all cards**.

#### Scenario: Add an overview where space is short
- **WHEN** the user adds a CPU overview on a free cell with only 2×2 free from there
- **THEN** a 2×2 CPU card appears there, showing the gauge with temperature and power

#### Scenario: Change content
- **WHEN** the user right-clicks a 1×1 Tctl card and chooses Show ▸ Fans ▸ AIO pump
- **THEN** the same card shows the AIO pump fan, still 1×1

#### Scenario: Remove
- **WHEN** the user chooses Remove on a card
- **THEN** its cells become free and show as dashed outlines

## MODIFIED Requirements

### Requirement: Edit mode while unlocked
While the panel is unlocked:
- free cells SHALL be drawn as faint dashed outlines;
- right-clicking a card or a free cell SHALL open its own menu, and right-clicking the header SHALL open the panel menu;
- dragging a card SHALL move it (see "Moving cards").

While locked:
- free cells SHALL NOT be drawn;
- dragging and right-clicking SHALL behave as for the rest of the panel: dragging does nothing, and right-click opens the panel menu.

#### Scenario: Locked view
- **WHEN** the panel is locked
- **THEN** only the cards are drawn, with no outlines for free cells, and right-clicking a card opens the panel menu

#### Scenario: Unlocked view
- **WHEN** the user unlocks the panel
- **THEN** free cells appear as dashed outlines, and cards can be dragged and right-clicked for their own menus

### Requirement: Layout saved on lock
Locking the panel SHALL save the card grid (every card's content, position and size) for the current Windows user, durably, with the rest of the panel settings. Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved grid, or the default grid when none is saved or it can't be read. A layout saved by an earlier version (presets and placeholders) SHALL be ignored and logged once.

The default grid is three columns of three cells:
- **Columns 0–2:** CPU overview 3×2, then AIO pump, CPU fan and CPU OPT at 1×1.
- **Columns 3–5:** GPU 1 overview 3×2, then GPU 1 fan, Chassis 3 and 990 PRO temperature.
- **Columns 6–8:** GPU 2 overview 3×2, then GPU 2 fan, Chassis 5 and MP700 PRO temperature.

When loading, a card with an unknown content, outside the grid, or overlapping an earlier card SHALL be dropped and logged.

#### Scenario: Lock saves
- **WHEN** the user moves, resizes and adds cards, locks the panel, and restarts it
- **THEN** the panel shows the same cards at the same places and sizes

#### Scenario: Restart while unlocked
- **WHEN** the user unlocks the panel, changes the grid, and the panel restarts before it is locked
- **THEN** the panel shows the last locked grid, and is unlocked

#### Scenario: First start
- **WHEN** no grid has ever been saved
- **THEN** the panel shows the default grid

#### Scenario: Settings from the previous version
- **WHEN** the settings file holds a preset `layout` from the previous version and no grid
- **THEN** the panel shows the default grid and logs that the old layout was not converted
