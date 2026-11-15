# Spec Delta

## MODIFIED Requirements

### Requirement: Card grid
The card grid SHALL fill the panel surface left by the bars with small, nearly square cells, 6 px apart:
- **Number of columns:** as many as fit with each cell at least 62 px wide.
- **Number of rows:** as many as fit with each cell at least 62 px tall.

The cells fill the area exactly. Without bars, the grid spans x 10–1270 and y 6–394 and is 18 × 5. With a header bar it is 18 × 5 (cells ≈ 64 × 64), with header and footer 18 × 4, and with a vertical bar it has 16 columns.

Each card SHALL occupy a rectangle of whole cells: a column and row for its top-left cell, and a size from **2×1** (the smallest card) to the grid size. Cards SHALL stay inside the grid and SHALL NOT overlap. A card spanning several cells SHALL also cover the gaps between them.

When a bar change makes the grid smaller:
- a card that no longer fits SHALL be shrunk to fit at its place, never below 2×1;
- a card that can't keep 2×1 there, or whose top-left cell is gone, SHALL be removed;
- each change SHALL be logged.

#### Scenario: Grid sizes
- **WHEN** only the header bar is on
- **THEN** the grid is 18 × 5 with cells of about 64 × 64 px
- **WHEN** the header and footer bars are on
- **THEN** the grid is 18 × 4
- **WHEN** a vertical bar is on
- **THEN** the grid has 16 columns

#### Scenario: Overlap refused
- **WHEN** a saved grid has two cards covering the same cell
- **THEN** the later one is dropped when the grid is loaded, and the log says so

#### Scenario: Smallest card
- **WHEN** the user opens a card's Size menu
- **THEN** the smallest size offered is 2×1

### Requirement: Card contents
Every card SHALL show one content from a single catalogue:
- **Overviews:**
  - **CPU:** load, temperature, package power, RAM used.
  - **GPU 1 / GPU 2:** load, GPU and memory temperatures, board power, power-limit %, VRAM used.
  - **Fans:** the 7 fans.
  - **Storage:** both drives' used %, temperature, read and write.
  - **Network:** down and up.
- **Single readings:** every reading the panel receives (fans, temperatures, loads, power, memory, storage, network) plus clock, date, uptime and the LM Studio model. These have the same ids as before.

Each content SHALL have a default size used when it is added:
- **CPU and GPU overviews:** 6×4.
- **Fans and Storage:** 8×4.
- **Network:** 4×2.
- **Single readings:** 2×2.

#### Scenario: Catalogue groups
- **WHEN** the user opens Canvas ▸ Show on a card
- **THEN** it lists Overviews (CPU, GPU 1, GPU 2, Fans, Storage, Network) followed by the single-reading groups (Fans, Temperatures, Load, Power, Memory, Storage, Network, Other)

### Requirement: Responsive card content
Each content SHALL define variants, each with a minimum size in cells. A card SHALL show the richest variant whose minimum size fits the card.
- **Single readings:** the card SHALL scale that variant uniformly to fill the card, centred, never below its design size.
- **CPU and GPU overviews:** the card SHALL draw the variant at its design size, and its remaining cells become placeholders (see "Placeholders in overview cards").

All text SHALL keep the readability rules at design size: labels ≥ 24 px, values ≥ 28 px, main values at full size ≥ 40 px, nothing overlapping or clipped. The variants are:
- **CPU and GPU overviews:**
  - 2×1: the load as a compact tile (name over a 32 px value);
  - 2×2: the load tile;
  - 4×2: load and temperature tiles;
  - 4×3: gauge, temperature and power;
  - 6×4: the full head (gauge and all its stats).
- **Single readings:**
  - 2×1: a compact tile: the name over the value (32 px, down to 28 px) with its unit, no bar;
  - 2×2: the tile (name, value with unit, bar when the reading has one);
  - 4×3: a gauge, for percentages and loads.
- **Fans, Storage and Network:** one item per 2×2 block (a tile), or per 2×1 block (a compact tile) in a single row, in reading order. When there are more items than blocks, the last block shows "+N" (the number of items not shown).

CPU and GPU overviews at 4×3 and bigger SHALL show a title row with an accent pill. It holds the full name ("GPU 2 · Gigabyte RTX 5060 Ti") from 6 columns wide, and the short label ("GPU 2") below that. All other cards carry their names inside their lines, tiles or gauges.

#### Scenario: CPU overview sizes
- **WHEN** a CPU overview card is resized from 6×4 down to 2×1
- **THEN** it shows the full head at 6×4, the gauge with temperature and power at 4×3, load and temperature at 4×2, the load tile at 2×2, and the compact load tile at 2×1

#### Scenario: Reading sizes
- **WHEN** a Tctl card is 2×1, then 2×2, then 6×5
- **THEN** it shows the compact tile, then the tile, then the tile scaled up to fill the card

#### Scenario: Group too small
- **WHEN** a Fans card is 6×2
- **THEN** it shows the first two fans as tiles and its third block reads "+5"

### Requirement: Placeholders in overview cards
A CPU or GPU overview card SHALL draw its head (the richest variant that fits, see "Responsive card content") at its design size in its top-left cells. It SHALL split the rest of the card into placeholders:
- **2×2 blocks** where two rows are left, row by row, left to right;
- **2×1 blocks** in a single leftover row;
- leftover single columns stay empty.

Placeholders are numbered in that order.

While the panel is unlocked:
- an empty placeholder SHALL be drawn as a dashed outline with "Right-click to add";
- the Canvas menu opened on a placeholder SHALL offer the single-reading catalogue (one submenu per group, the current reading checked) and **Empty**;
- choosing a reading SHALL show it in that block at once, as a tile (2×2) or a compact tile (2×1).

While locked, filled placeholders SHALL show their readings and empty ones SHALL be blank. The Canvas menu opened on the head area SHALL show the card's actions. Dragging anywhere on the card SHALL move the card.

#### Scenario: Big CPU card
- **WHEN** a CPU overview card is 8×5 under a header bar and the panel is unlocked
- **THEN** it shows the full head in its top-left 6×4 cells, two 2×2 placeholders in columns 7–8 (rows 1–4), and four 2×1 placeholders in row 5

#### Scenario: Fill a placeholder
- **WHEN** the user opens Canvas on a placeholder in a GPU 1 card and chooses Temperatures ▸ VRM
- **THEN** the placeholder shows the VRM temperature inside the GPU 1 card

#### Scenario: Locked card with empty placeholders
- **WHEN** an 8×4 CPU card has one filled placeholder of two and the panel is locked
- **THEN** the card shows its head, the one reading, and blank space where the empty placeholder was

### Requirement: Resizing cards
While the panel is unlocked, the Canvas menu opened on a card SHALL have **Size ▸** every size from 2×1 to the grid size that keeps the card's top-left cell, grouped by number of rows. Sizes that would leave the grid or overlap another card SHALL be shown disabled. The current size is checked. Choosing a size SHALL resize the card at once, and its content SHALL switch variant as needed.

#### Scenario: Size blocked by a neighbour
- **WHEN** a 2×2 card has another card directly to its right
- **THEN** in its Size menu, 3×2 is disabled, and 2×3 is enabled if the cells below are free

### Requirement: Adding, changing and removing cards
While the panel is unlocked, through the Canvas menu:
- opened on a free cell, **Add card** ▸ the catalogue SHALL add a card with its top-left at that cell. It takes the content's default size if it fits there. Otherwise it takes the largest smaller size that fits, down to 2×1. If not even 2×1 fits, nothing is added.
- opened on a card, **Show** ▸ the catalogue (current content checked; the size is kept) and **Remove** SHALL change or remove that card.
- **Default layout** SHALL show a header bar with Uptime, Net ▼, Net ▲, Date and Clock, plus the default cards.
- **Blank canvas** SHALL remove every bar and card.

Free cells SHALL be drawn, while unlocked, as small dashed squares with a "+".

#### Scenario: Add an overview where space is short
- **WHEN** the user opens Canvas on a free cell with only 4×3 free from there and adds a CPU overview
- **THEN** a 4×3 CPU card appears there, showing the gauge with temperature and power

#### Scenario: No room
- **WHEN** the user opens Canvas on a free cell in the last column and adds a reading
- **THEN** nothing is added, since a 2×1 card can't fit there

#### Scenario: Change content
- **WHEN** the user opens Canvas on a 2×2 Tctl card and chooses Show ▸ Fans ▸ AIO pump
- **THEN** the same card shows the AIO pump fan, still 2×2

#### Scenario: Remove
- **WHEN** the user opens Canvas on a card and chooses Remove
- **THEN** its cells become free and show as dashed squares

### Requirement: Layout saved on lock
Locking the panel SHALL save the panel layout for the current Windows user, durably, with the rest of the panel settings. The layout covers:
- which bars are on, and the reading in each bar placeholder;
- every card's content, position and size;
- the reading in each card placeholder;
- the grid's cell version.

Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved layout, or the blank canvas when none is saved or it can't be read. A layout saved by an earlier version (presets and placeholders) SHALL be ignored and logged once. A grid saved before bars existed SHALL load with no bars.

A grid saved on the former large cells (9 × 3) SHALL be converted when loaded, and the conversion logged:
- columns ×2;
- rows scaled to the current number of rows, rounded to whole cells;
- cards grown to at least 2×1 where there is room, or dropped otherwise;
- contents and placeholder readings kept.

The default layout (Canvas ▸ Default layout) is a header bar with Uptime, Net ▼, Net ▲, an empty placeholder, Date and Clock, plus:
- **Columns 1–6:** CPU overview 6×4, then AIO pump, CPU fan and CPU OPT as 2×1 compact cards.
- **Columns 7–12:** GPU 1 overview 6×4, then GPU 1 fan, Chassis 3 and 990 PRO temperature.
- **Columns 13–18:** GPU 2 overview 6×4, then GPU 2 fan, Chassis 5 and MP700 PRO temperature.

When loading, the following SHALL be dropped and logged:
- a card with an unknown content, outside the grid, overlapping an earlier card, or smaller than 2×1;
- a placeholder (in a card or a bar) with an unknown reading, which is left empty.

A card SHALL keep its placeholder readings when it is resized or shows another content.

#### Scenario: Lock saves
- **WHEN** the user turns on bars, fills their placeholders, adds cards, locks the panel and restarts it
- **THEN** the panel shows the same bars, readings and cards

#### Scenario: Restart while unlocked
- **WHEN** the user unlocks the panel, changes the layout, and the panel restarts before it is locked
- **THEN** the panel shows the last locked layout, and is unlocked

#### Scenario: First start
- **WHEN** no layout has ever been saved
- **THEN** the panel shows the blank canvas

#### Scenario: Grid from the large-cell version
- **WHEN** the settings hold a 9 × 3 grid with a 3×2 CPU card at column 1, row 1, and a header bar
- **THEN** the panel shows a CPU card at column 1, row 1, 6 columns wide, spanning rows 1–3 of the 18 × 5 grid, and the log records the conversion

#### Scenario: Settings from the previous version
- **WHEN** the settings file holds a preset `layout` from the previous version and no grid
- **THEN** the panel shows the blank canvas and logs that the old layout was not converted
