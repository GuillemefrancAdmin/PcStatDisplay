# Spec Delta

## ADDED Requirements

### Requirement: Click to add
While the panel is unlocked, a left click on an empty placeholder SHALL open a menu at the pointer with what can go there, without moving the panel:
- on a free cell of the canvas: the card catalogue (one submenu per group); a pick SHALL add the card at that cell, as Canvas ▸ Add card does;
- on an empty placeholder in a CPU/GPU card or in a bar: the single-reading catalogue; a pick SHALL fill that placeholder.

A left click on a card, a filled placeholder or the background SHALL keep its usual behaviour (move the card or the panel). While locked, clicks SHALL open nothing. Empty placeholders SHALL read "Click to add" (a "+" when narrow).

#### Scenario: Place a card from a free cell
- **WHEN** the panel is unlocked and the user clicks a free cell and chooses Temperatures ▸ CPU Tctl
- **THEN** a Tctl card appears with its top-left at that cell

#### Scenario: Fill a placeholder in a card
- **WHEN** the user clicks an empty placeholder of an 8×5 CPU card and chooses Fans ▸ AIO pump
- **THEN** the AIO pump reading shows in that placeholder

## MODIFIED Requirements

### Requirement: Resizing cards
While the panel is unlocked, every card SHALL be resizable directly from its edges and corners:
- each of the four edges (8 px zones) and four corners (16 × 16 px zones) SHALL show the matching resize cursor;
- dragging a zone SHALL move that edge or corner, and an outline SHALL snap to the nearest cell lines: in the card's colour where the new rectangle fits, red where it would overlap another card or leave the grid;
- releasing SHALL apply the outlined position and size if it fits, otherwise leave the card unchanged. Moving the left or top edge also moves the card's top-left corner;
- the size SHALL never go below 2×1;
- Esc SHALL cancel the drag;
- a small mark in each card's bottom-right corner SHALL hint that it can be resized.

The Canvas menu opened on a card SHALL also have **Size ▸** every size from 2×1 to the grid size that keeps the card's top-left cell, grouped by number of rows. Sizes that would leave the grid or overlap another card SHALL be shown disabled, and the current size is checked. Either way, the card's content SHALL switch variant and scale at once.

#### Scenario: Drag the right edge
- **WHEN** the user drags the right edge of a 2×2 Tctl card two cells to the right, over free cells
- **THEN** an outline shows 4×2 while dragging, and the card is 4×2 after release

#### Scenario: Drag the top-left corner
- **WHEN** the user drags the top-left corner of a card at column 5, row 2 up and left by one cell, over free cells
- **THEN** the card's top-left moves to column 4, row 1, and it grows by one column and one row

#### Scenario: Blocked by a neighbour
- **WHEN** the user drags an edge over another card and releases
- **THEN** the outline is red while it overlaps, and the card keeps its size

#### Scenario: Size blocked by a neighbour
- **WHEN** a 2×2 card has another card directly to its right
- **THEN** in its Size menu, 3×2 is disabled, and 2×3 is enabled if the cells below are free

### Requirement: Responsive card content
Each content SHALL define variants, each with a minimum size in cells. A card SHALL show the richest variant whose minimum size fits the card, and SHALL scale it uniformly to fill the card, centred, never below its design size. A CPU or GPU card whose placeholders hold at least one reading SHALL instead draw the variant at its design size, and turn the rest into placeholders (see "Placeholders in overview cards"). All text SHALL keep the readability rules at design size: labels ≥ 24 px, values ≥ 28 px, main values at full size ≥ 40 px, nothing overlapping or clipped. The variants are:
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

CPU and GPU overviews at 4×3 and bigger SHALL show a title row with an accent pill. It holds the full name ("GPU 2 · Gigabyte RTX 5060 Ti") from 6 columns wide, and the short label ("GPU 2") below that. All other cards carry their names inside their tiles or gauges.

#### Scenario: CPU overview sizes
- **WHEN** a CPU overview card is resized from 6×4 down to 2×1
- **THEN** it shows the full head at 6×4, the gauge with temperature and power at 4×3, load and temperature at 4×2, the load tile at 2×2, and the compact load tile at 2×1

#### Scenario: Bigger overview keeps its placeholders
- **WHEN** a CPU overview card is 9×5
- **THEN** it shows the full head at its design size and the rest of the card as placeholders (see "Placeholders in overview cards")

#### Scenario: Reading sizes
- **WHEN** a Tctl card is 2×1, then 2×2, then 6×5
- **THEN** it shows the compact tile, then the tile, then the tile scaled up to fill the card

#### Scenario: Group too small
- **WHEN** a Fans card is 6×2
- **THEN** it shows the first two fans as tiles and its third block reads "+5"

### Requirement: Placeholders in overview cards
A CPU or GPU overview card bigger than its head SHALL always have placeholders, whether or not they hold readings. It SHALL:
- draw its head (the richest variant that fits) at its design size in its top-left cells;
- split the rest of the card into placeholders: 2×2 blocks where two rows are left (row by row, left to right), 2×1 blocks in a single leftover row; leftover single columns stay empty.

Placeholders are numbered in that order. While the panel is unlocked:
- an empty placeholder SHALL be drawn as a dashed outline with "Click to add" (a "+" when narrow); a left click on it SHALL open the single-reading catalogue directly;
- the Canvas menu opened on a placeholder SHALL offer the single-reading catalogue (one submenu per group, the current reading checked) and **Empty**;
- choosing a reading SHALL show it in that block at once, as a tile (2×2) or a compact tile (2×1).

Emptying a placeholder SHALL leave it as an empty placeholder. While locked, filled placeholders SHALL show their readings and empty ones SHALL be blank. The Canvas menu opened on the head area SHALL show the card's actions. Dragging the middle of the card SHALL move the card.

#### Scenario: Empty placeholders on a new card
- **WHEN** the panel is unlocked and an 8×5 CPU card under a header bar has no placeholder reading
- **THEN** the card shows its full head in its top-left 6×4 cells and dashed outlines for its six placeholders (two 2×2 to the right, four 2×1 in row 5)

#### Scenario: Fill a placeholder
- **WHEN** the user chooses Canvas ▸ Temperatures ▸ VRM on the first placeholder of that card
- **THEN** VRM shows in that 2×2 block and the other five placeholders stay dashed outlines

#### Scenario: Last reading emptied
- **WHEN** the user chooses Empty on the only filled placeholder of a CPU card
- **THEN** the card still shows all its placeholders, empty

#### Scenario: Locked card with empty placeholders
- **WHEN** an 8×4 CPU card has one filled placeholder of two and the panel is locked
- **THEN** the card shows its head, the one reading, and blank space where the empty placeholder was

### Requirement: Canvas menu
The panel menu's **Canvas** submenu SHALL be the single place for every change to the canvas. It SHALL contain, in this order:
1. while the panel is unlocked and the menu was opened on an element, a section for that element, headed by its name:
   - **a card** (e.g. "GPU 1 card"): **Show ▸** the catalogue, **Size ▸** (see "Resizing cards"), **Remove**;
   - **a free cell** ("Free cell"): **Add card ▸** the catalogue;
   - **a placeholder in a card or a bar** ("Placeholder"): one submenu per single-reading group (the current reading checked) and **Empty**;
2. **Lock panel** (see `panel-controls`, "Position lock");
3. **Default layout** and **Blank canvas**;
4. **Header bar** and **Footer bar** (check items) and **Vertical bar ▸** None / Left / Right.

The element section SHALL reflect the element under the pointer when the menu was opened. Opening the menu on the background or with the panel locked SHALL show no element section. Every item SHALL act at once, as described in the requirements below. While locked, items 3 and 4 SHALL be disabled.

#### Scenario: Card actions
- **WHEN** the panel is unlocked and the user right-clicks a Tctl card
- **THEN** Canvas starts with "Tctl card" followed by Show, Size and Remove, then Lock panel, the layouts and the bars

#### Scenario: Free cell
- **WHEN** the panel is unlocked and the user right-clicks a free cell
- **THEN** Canvas starts with "Free cell" and Add card

#### Scenario: Background
- **WHEN** the user right-clicks the panel background
- **THEN** Canvas shows Lock panel, the layouts and the bars, with no element section
