# panel-card-layout Specification

## Purpose

TBD - created by archiving change configurable-card-layout. Update Purpose after archive.

## Requirements

### Requirement: Edit mode while unlocked
While the panel is unlocked:
- free cells SHALL be drawn as faint dashed outlines;
- right-clicking SHALL open the panel menu, whose Canvas submenu starts with the actions for the card, free cell or placeholder under the pointer;
- dragging a card SHALL move it (see "Moving cards").

While locked:
- free cells SHALL NOT be drawn;
- dragging does nothing;
- right-click opens the panel menu with no element section.

#### Scenario: Locked view
- **WHEN** the panel is locked
- **THEN** only the cards are drawn, with no outlines for free cells, and right-clicking a card opens the panel menu without card actions

#### Scenario: Unlocked view
- **WHEN** the user unlocks the panel
- **THEN** free cells appear as dashed outlines, cards can be dragged, and right-clicking a card shows its actions at the top of Canvas

### Requirement: Layout saved on lock
Locking the panel SHALL save the panel layout for the current Windows user, durably, with the rest of the panel settings. The layout covers:
- the cell size;
- every card's and separator's content, position and size;
- the reading in each card placeholder, and each separator's readings with their cells;
- the grid's cell version.

Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved layout, or the blank canvas when none is saved or it can't be read. A layout saved by an earlier version (presets and placeholders) SHALL be ignored and logged once. A layout saved with the former bars (header, footer, vertical bar) SHALL load with each bar as a separator at its place, with its readings, and its cards moved past them; it is logged once. A layout saved without a cell size SHALL load on Medium cells. An unknown cell size SHALL load as Medium, and the log says so.

A grid saved on the former large cells (9 × 3) SHALL be converted when loaded, and the conversion logged:
- columns ×2;
- rows scaled to the current number of rows, rounded to whole cells;
- cards grown to at least 2×1 where there is room, or dropped otherwise;
- contents and placeholder readings kept.

The default layout (Canvas ▸ Default layout) is a horizontal separator across the top row with Uptime, Net ▼, Net ▲, three free columns, Date and Clock (each reading 3 columns wide on Medium cells), plus the following cards. They are written for the former 18 × 5 grid under a 48 px header and converted to the rows under the separator as in "Cards kept when the cell size changes":
- **Columns 1–6:** CPU overview 6×4, then AIO pump, CPU fan and CPU OPT as 2×1 compact cards.
- **Columns 7–12:** GPU 1 overview 6×4, then GPU 1 fan, Chassis 3 and 990 PRO temperature.
- **Columns 13–18:** GPU 2 overview 6×4, then GPU 2 fan, Chassis 5 and MP700 PRO temperature.

On Medium cells there are 4 rows under the separator: the three overviews keep their full head and the row of compact cards is left out.

When loading, the following SHALL be dropped and logged:
- a card with an unknown content, outside the grid, overlapping an earlier card, or smaller than the smallest card;
- a placeholder (in a card or a separator) with an unknown reading, which is left empty.

A card SHALL keep its placeholder readings when it is resized or shows another content.

#### Scenario: Lock saves
- **WHEN** the user adds separators, fills their placeholders, adds cards, locks the panel and restarts it
- **THEN** the panel shows the same separators, readings and cards

#### Scenario: Cell size saved
- **WHEN** the user chooses Large cells, locks the panel and restarts it
- **THEN** the panel shows the same cards on the Large grid, and Large is checked in Canvas ▸ Cell size

#### Scenario: Settings without a cell size
- **WHEN** the settings file holds a grid but no cell size
- **THEN** the panel shows it on Medium cells, unchanged

#### Scenario: Restart while unlocked
- **WHEN** the user unlocks the panel, changes the layout, and the panel restarts before it is locked
- **THEN** the panel shows the last locked layout, and is unlocked

#### Scenario: First start
- **WHEN** no layout has ever been saved
- **THEN** the panel shows the blank canvas

#### Scenario: Grid from the large-cell version
- **WHEN** the settings hold a 9 × 3 grid with a 3×2 CPU card at column 1, row 1, and a header bar
- **THEN** the panel shows a horizontal separator in row 1 and a CPU card at column 1, row 2, 6 columns wide, spanning rows 2–4, and the log records the conversion

#### Scenario: Settings from the previous version
- **WHEN** the settings file holds a preset `layout` from the previous version and no grid
- **THEN** the panel shows the blank canvas and logs that the old layout was not converted

### Requirement: Card grid
The card grid SHALL fill the whole panel surface with nearly square cells, 6 px apart. The cell size (see "Cell size") sets the minimum cell width and height:
- **Number of columns:** as many as fit with each cell at least the minimum width.
- **Number of rows:** as many as fit with each cell at least the minimum height.

The grid SHALL span x 10–1270 and y 6–394. Cards and separators (see "Separators") are placed on the same cells. On Medium cells (62 px) the grid is 18 × 5 cells of about 64 × 73 px.

Each card SHALL occupy a rectangle of whole cells: a column and row for its top-left cell, and a size from the smallest card (**2×1** on Medium cells, see "Cell counts at other cell sizes") to the grid size. Cards SHALL stay inside the grid and SHALL NOT overlap. A card spanning several cells SHALL also cover the gaps between them.

#### Scenario: Grid sizes
- **WHEN** the cell size is Medium
- **THEN** the grid is 18 × 5 with cells of about 64 × 73 px, separators or not

#### Scenario: Overlap refused
- **WHEN** a saved grid has two cards covering the same cell
- **THEN** the later one is dropped when the grid is loaded, and the log says so

#### Scenario: Smallest card
- **WHEN** the user opens a card's Size menu on Medium cells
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
Each content SHALL define variants, each with a minimum size in cells. A card SHALL show the richest variant whose minimum size fits the card, and SHALL scale it uniformly to fill the card, centred, never below its design size. A CPU or GPU card bigger than its head SHALL instead draw the head variant at its design size; the rest of the card is its free area (see "Readings placed in overview cards"). All text SHALL keep the readability rules at design size: labels ≥ 24 px, values ≥ 28 px, main values at full size ≥ 40 px, nothing overlapping or clipped. The variants are:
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
- **THEN** it shows the full head at its design size and the rest of the card as its free area (see "Readings placed in overview cards")

#### Scenario: Reading sizes
- **WHEN** a Tctl card is 2×1, then 2×2, then 6×5
- **THEN** it shows the compact tile, then the tile, then the tile scaled up to fill the card

#### Scenario: Group too small
- **WHEN** a Fans card is 6×2
- **THEN** it shows the first two fans as tiles and its third block reads "+5"

### Requirement: Plain cards
While unlocked, the Canvas menu opened on a card SHALL offer **Plain (no background)**, a check item. A plain card SHALL draw no background, border or colour tint: its content sits straight on the panel, at the same place and size, with the same readability rules. It SHALL still be moved, resized and right-clicked like any card. The style SHALL be saved on lock with the card, and the item SHALL show the card's current style. On a separator the item reads **Plain (no colour line)**: a plain separator SHALL draw no colour line; its readings and placeholders stay.

#### Scenario: Make a card plain
- **WHEN** the user opens Canvas on a Tctl card and checks Plain (no background), then locks the panel and restarts it
- **THEN** the Tctl reading shows without its card box, and Plain is checked in its menu

### Requirement: Duplicating cards
While unlocked, the Canvas menu opened on a card or a separator SHALL offer **Duplicate**. It SHALL add a copy with the same content, size, style, head stats and readings at the first place of the same size that fits, in reading order from the original (wrapping to the top-left corner). When no such place exists, Duplicate SHALL be shown disabled.

#### Scenario: Duplicate a card
- **WHEN** an 8×4 CPU card is at column 1, row 1 of an otherwise empty 18 × 5 grid and the user chooses Duplicate on it
- **THEN** an identical CPU card appears at column 9, row 1, and Duplicate is then disabled on both (no room for a third)

### Requirement: Temperature unit
Canvas ▸ **Temperatures in °F** (a check item) SHALL show every temperature on the panel in °F instead of °C: tiles, one-line readings and the stats of CPU and GPU cards, with the °F unit. It is a display setting: it SHALL work while locked, act at once, and be saved at once with the panel settings (not only on lock). The default is °C; Reset panel puts °C back.

#### Scenario: Show °F
- **WHEN** the user checks Canvas ▸ Temperatures in °F with a Tctl card at 50 °C
- **THEN** the card shows 122°F, and the setting is kept after a restart

### Requirement: Network speed unit
Canvas ▸ **Network in Mbit/s** (a check item, unchecked by default) SHALL show the network download and upload speeds in Mbit/s (KB/s × 8 / 1000) instead of KB/s, wherever they appear. Drive rates stay in MB/s. It is a display setting: it SHALL work while locked, act at once, and be saved at once with the panel settings. Reset panel puts KB/s back.

#### Scenario: Megabits
- **WHEN** the user checks Canvas ▸ Network in Mbit/s while downloading at 1250 KB/s
- **THEN** the download reading shows 10.0 Mbit/s, and the choice is kept after a restart

### Requirement: Peak markers
Canvas ▸ **Show peak markers** (a check item, checked by default) SHALL turn the peak markers on the load gauges and the RAM / VRAM bars on or off. It is a display setting: it SHALL work while locked, act at once, and be saved at once with the panel settings. Reset panel turns them back on.

#### Scenario: Hide peaks
- **WHEN** the user unchecks Canvas ▸ Show peak markers
- **THEN** the gauges and bars show only their current value, and the choice is kept after a restart

### Requirement: Edit outlines
Display ▸ **Show edit outlines** (a check item, checked by default) SHALL show or hide the dashed outlines drawn while unlocked around head stats and free cells (free cells keep their faint fill and "+" / "Click to add"). It is a display setting: it SHALL act at once and be saved at once with the panel settings. Reset panel turns them back on.

#### Scenario: Hide edit outlines
- **WHEN** the user unchecks Display ▸ Show edit outlines while unlocked
- **THEN** no dashed outline is drawn, and the choice is kept after a restart

### Requirement: Clock format
Canvas ▸ **24-hour clock** (a check item, unchecked by default) SHALL show the clock as hours 00–23 without AM/PM ("13:05:09") instead of "1:05:09 PM". It is a display setting: it SHALL work while locked, act at once, and be saved at once with the panel settings. Reset panel puts the 12-hour clock back.

#### Scenario: 24-hour clock
- **WHEN** the user checks Canvas ▸ 24-hour clock at 1:05:09 PM
- **THEN** the clock shows 13:05:09, and the choice is kept after a restart

### Requirement: Brightness
Canvas ▸ **Brightness ▸** SHALL offer 100%, 75%, 50% and 25% (the current level checked; 100% by default). Below 100% the whole panel, background included, SHALL be shown darker in proportion. It is a display setting: it SHALL work while locked, act at once, and be saved at once with the panel settings. A saved value that isn't one of the levels counts as 100%. Reset panel puts 100% back.

#### Scenario: Dim at night
- **WHEN** the user chooses Canvas ▸ Brightness ▸ 25%
- **THEN** the panel is shown at a quarter of its brightness, and stays so after a restart

### Requirement: Renaming labels
While unlocked, the Canvas menu opened on a card SHALL offer **Rename labels…**, a dialog listing every label the card draws at its size (its title, stat labels, the gauge's label, the names of readings shown in it or placed in it), each with a box holding its current text, and **Originals** to put them all back. Saving SHALL show the new texts on that card only; an empty or unchanged box keeps the original. Renamed stat labels SHALL be shown in capitals, and every renamed label SHALL stay in its area (cut with "…" beyond it), so the readability rules still hold. Renames are saved on lock with the card and undoable. A GPU card's full name is renamed under its short label ("GPU 1").

#### Scenario: Rename a stat label
- **WHEN** the user renames CPU TEMP to "Package" on a CPU card
- **THEN** that card shows PACKAGE above its temperature, other cards keep CPU TEMP, and it stays after lock and restart

### Requirement: Text cards
The catalogue's Overviews SHALL offer **Text**: a card (4×1 by default, at least 2×1) showing the user's own text, centred, each typed line on one line, at the largest size from 60 px down to 24 px where all lines fit (lines still too long end with "…"); "Text" in a muted colour while empty. While unlocked, the Canvas menu opened on it SHALL offer **Edit text…**, a dialog where Enter starts a new line. The text is saved on lock with the card and undoable.

#### Scenario: Write a text card
- **WHEN** the user adds Overviews ▸ Text and edits its text to "Gaming rig" and "Room 2" on two lines
- **THEN** the card shows both lines, as large as fits

### Requirement: Right-click menus
While unlocked, a right-click on a card, a CPU / GPU card's load gauge, a head stat, a placed reading or its placeholder, a line or a free cell SHALL open a menu with only that element's options (headed by its name), then **Panel menu…**, which opens the panel menu. A right-click on the background, or anywhere while locked, SHALL open the panel menu: Lock panel, Undo, Redo, **Layout ▸** (Default layout, Blank canvas, Layout presets, My layouts, Fill empty space with, Flip layout, Cell size, Margin), **Display ▸** (Brightness, Temperatures in °F, Network in Mbit/s, 24-hour clock, Show peak markers), **Screen ▸** (Move to monitor, Identify monitors, Rotate screen, Turn panel left on portrait screens), then Restart panel, Restart sensor service, Reset panel, Close panel. Elsewhere in this spec, "Canvas ▸ X" names X in the element's menu, or in the panel menu for layout and display items.

#### Scenario: Right-click a gauge
- **WHEN** the panel is unlocked and the user right-clicks the CPU card's load gauge
- **THEN** the menu shows only "CPU load gauge", Ring, Bar, Rings on every card, Bars on every card and Panel menu…

### Requirement: Gauge-only head
When every head stat a CPU / GPU card's variant shows has been emptied, its head SHALL shrink to the gauge alone (as many columns as rows), drawn centred with the short title, and the stats' columns SHALL become free cells of the card, aligned with the canvas cells, where readings can be placed. The card's menu and its gauge's menu SHALL then offer **Show head stats again**, which puts the default stats back and removes readings placed where they go.

#### Scenario: Use the stats' space for readings
- **WHEN** the user empties CPU TEMP, POWER and RAM MB on a CPU card bigger than its head
- **THEN** the head is only the gauge and the freed columns show "+" cells where readings can be placed
### Requirement: Gauge style
While unlocked, the menu of a CPU / GPU card's load gauge, and the menu of another card that draws a gauge at its size (a percentage reading's gauge, or one placed in it), SHALL offer under a **Gauge style ▸** submenu **Ring / Bar**, the current one checked, plus **Rings on every card** and **Bars on every card**. Ring draws the arc; Bar draws, in the same square, the value and its label over a horizontal bar with the same fill colours and peak line. A reading with a range (RAM and VRAM used, loads, fans, drive use) SHALL offer Gauge style at every size: as a tile or gauge, Ring draws its gauge with its own range and unit (memory in GB) and Bar the tile with its bar; on one line, Ring adds a ring beside the name and value and Bar a bar under them. Readings placed in a card follow the card's style. The style is saved on lock with the card (rings, the default, are not stored) and undoable.

#### Scenario: Show a card's gauge as a bar
- **WHEN** the user picks Bar on the CPU card's load gauge and locks the panel
- **THEN** the CPU load is drawn as a value over a bar, the other cards keep their rings, and the choice is kept after a restart

### Requirement: Total memory
While unlocked, the menu of a card that draws a RAM or VRAM reading at its size (its own reading, a CPU / GPU card's RAM / VRAM stat, or a reading placed in it) SHALL offer **Show total memory**, checked when on. When on, every memory reading on the card SHALL show the used amount and the total in GB ("11.6 / 64 GB"; in a ring, "/64 GB" under the value), its bar keeping the same fill. Cards without memory SHALL NOT offer it. The choice is saved on lock with the card and undoable.

#### Scenario: Show the total on the RAM card
- **WHEN** the user checks Show total memory on a RAM card and locks the panel
- **THEN** the card reads "11.6 / 64 GB" and keeps it after a restart

### Requirement: Moving cards
While the panel is unlocked, dragging a card with the left mouse button SHALL move it. A preview outline snaps to the cell under the card's top-left corner. Releasing SHALL place the card there if it stays inside the grid and overlaps no other card. Otherwise the card SHALL go back where it was. Dragging the header or a free cell SHALL move the panel window, as before.

#### Scenario: Move to free cells
- **WHEN** the user drags a 1×1 card onto a free cell
- **THEN** the card moves to that cell

#### Scenario: Move onto another card
- **WHEN** the user drops a card where it would overlap another card
- **THEN** the card returns to its previous place and nothing else moves

### Requirement: Keyboard editing
While unlocked, pressing a card or a separator SHALL select it (keyboard focus). With a card or separator selected:
- the **arrow keys** SHALL move it one cell in that direction where it stays in the grid and overlaps nothing, and leave it in place otherwise;
- **Delete** SHALL remove it;
- **Ctrl+D** SHALL duplicate it (see "Duplicating cards").

It SHALL stay selected after a move. These changes are undoable like any other. While locked, the keys SHALL do nothing.

#### Scenario: Nudge a card
- **WHEN** the user selects a 2×2 Tctl card at column 1, row 1 and presses Right, then Down
- **THEN** the card is at column 2, row 2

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

### Requirement: Adding, changing and removing cards
While the panel is unlocked, through the Canvas menu:
- opened on a free cell, **Add card** ▸ the catalogue SHALL add a card with its top-left at that cell. It takes the content's default size if it fits there. Otherwise it takes the largest smaller size that fits, down to 2×1. If not even 2×1 fits, nothing is added.
- opened on a card, **Show** ▸ the catalogue (current content checked; the size is kept) and **Remove** SHALL change or remove that card.
- **Default layout** SHALL show a horizontal separator with Uptime, Net ▼, Net ▲, Date and Clock, plus the default cards.
- **Blank canvas** SHALL remove every separator and card.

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

### Requirement: Separators
The panel SHALL offer separators of two kinds, **horizontal** and **vertical**, as many as wanted. A separator is placed on the grid like a card: it covers whole cells, stays inside the grid and overlaps no card or other separator. It SHALL be added from a free cell (Canvas ▸ **Add horizontal separator** / **Add vertical separator**), starting at that cell: a horizontal one as long as fits in its row (up to the full width), a vertical one as tall as fits in its column pair. While unlocked it SHALL be moved by dragging and resized from its edges and corners like a card, to any size from one cell, and duplicated or removed from its Canvas menu (**Fill with**, **Clear readings**, **Size**, **Plain (no colour line)**, **Duplicate**, **Remove**; no Show).

A separator SHALL hold single readings along its length, each covering whole cells along it and its full thickness:
- **Horizontal:** whole columns, at least the smallest card wide; a new reading takes 3 Medium columns (about 205 px), or fewer down to the minimum where there is less room. Shown on one line: the name (24 px) followed by the value (at least 28 px); the clock and date show only their value.
- **Vertical:** whole rows, at least 2 Medium rows (about 133 px), shown as the usual tile. A vertical separator narrower than the smallest card SHALL hold no readings: it is a plain line, and readings it had are removed (logged).

While unlocked:
- every free cell of a separator SHALL be drawn as a dashed "+" square, like a free cell of the grid;
- a click (without moving) on a free cell of a separator, or the Canvas menu opened on it, SHALL offer the single-reading catalogue; a pick SHALL place the reading starting at that cell (further back where the separator ends or another reading follows); pressing and dragging from it SHALL move the separator;
- the Canvas menu opened on a reading in a separator SHALL offer the catalogue and **Empty**;
- the Canvas menu opened on a separator SHALL offer **Clear readings**, which removes all its readings at once (disabled when it has none);
- the Canvas menu opened on a separator SHALL offer **Fill with ▸** one item per single-reading group: it SHALL add the group's readings the separator doesn't show yet, in catalogue order, each in the first free cells where it fits going forwards, until no more fit (disabled on a separator that holds no readings);
- a reading in a separator SHALL be resizable from its two ends (left and right in a horizontal one, top and bottom in a vertical one), snapping to the cells, never below its minimum or over another reading.

When a separator is resized, its readings SHALL take its new thickness, and readings past its end SHALL be cut or removed. While locked, free cells of a separator SHALL be blank. A thin colour rule SHALL run along each separator's long side facing the middle of the panel, unless the separator is plain.

#### Scenario: Header as a separator
- **WHEN** the user adds a horizontal separator from free cell (1, 1) of the blank canvas and fills it with Uptime, Net ▼, Net ▲, Date and Clock
- **THEN** the top row shows them on one line each, each covering 3 columns, and the other columns show dashed "+" cells

#### Scenario: Move and resize
- **WHEN** the user drags a horizontal separator to another row, then drags its top edge up one row
- **THEN** it sits in that row, then covers two rows, and its readings take both rows

#### Scenario: Fill with a group
- **WHEN** the user chooses Fill with ▸ Fans on an empty horizontal separator 18 columns long
- **THEN** the fans appear left to right in catalogue order, 3 columns each, until the separator is full

#### Scenario: Thin vertical separator
- **WHEN** the user resizes a vertical separator to one column
- **THEN** it shows only its colour rule: no readings and no dashed cells

#### Scenario: Tile in a vertical separator
- **WHEN** the user clicks a free cell of a 2-column vertical separator and chooses Temperatures ▸ CPU Tctl
- **THEN** a Tctl tile covers 2 rows of the separator from that cell

#### Scenario: Bars from the previous version
- **WHEN** the settings hold a header bar with a clock and a right vertical bar
- **THEN** the panel shows a horizontal separator across the top row with the clock, a vertical separator in the last two columns under it, and the cards moved down one row

### Requirement: Blank canvas
With no saved layout, and after **Layout ▸ Blank canvas** or **Reset panel**, the panel SHALL show a blank canvas: no separators, no cards, and the grid covering the whole surface. While unlocked, every cell is a dashed placeholder. On first start, the panel SHALL be unlocked, so the placeholders are visible.

#### Scenario: First start
- **WHEN** the panel starts with no settings file
- **THEN** it is unlocked and shows only dashed placeholders over the whole 1280×400 surface

### Requirement: Canvas menu
The panel menu's **Canvas** submenu SHALL be the single place for every change to the canvas. It SHALL contain, in this order:
1. while the panel is unlocked and the menu was opened on an element, a section for that element, headed by its name:
   - **a card** (e.g. "GPU 1 card"): **Show ▸** the catalogue, **Size ▸** (see "Resizing cards"), **Plain (no background)** (see "Plain cards"), **Duplicate**, **Remove**;
   - **a free cell** ("Free cell"): **Add card ▸** the catalogue, **Add horizontal separator**, **Add vertical separator**;
   - **a separator** (e.g. "Horizontal separator"): **Fill with ▸**, **Clear readings**, **Size ▸**, **Plain (no colour line)**, **Duplicate**, **Remove**;
   - **a placeholder in a card or a separator, or a reading in a separator** ("Placeholder"): one submenu per single-reading group (the current reading checked) and, for a filled one, **Empty**;
2. **Lock panel** (see `panel-controls`, "Position lock"), **Undo** and **Redo** (see "Undo and redo");
3. **Default layout**, **Blank canvas**, **Layout presets ▸** (see "Layout presets"), **My layouts ▸** (see "My layouts"), **Fill empty space with ▸** (see "Filling empty space") and **Flip layout ▸** (see "Flipping the layout");
4. **Cell size ▸** Extra small / Small / Medium / Large / Extra large (see "Cell size"), **Temperatures in °F** (see "Temperature unit"), **Network in Mbit/s** (see "Network speed unit"), **Show peak markers** (see "Peak markers"), **24-hour clock** (see "Clock format") and **Brightness ▸** (see "Brightness").

The element section SHALL reflect the element under the pointer when the menu was opened. Opening the menu on the background or with the panel locked SHALL show no element section. Every item SHALL act at once, as described in the requirements below. While locked, items 3 and 4 SHALL be disabled, except Temperatures in °F, Network in Mbit/s, Show peak markers, 24-hour clock, Brightness and My layouts (where only Load is disabled).

#### Scenario: Card actions
- **WHEN** the panel is unlocked and the user right-clicks a Tctl card
- **THEN** Canvas starts with "Tctl card" followed by Show, Size, Plain (no background), Duplicate and Remove, then Lock panel, the layouts and the cell size

#### Scenario: Free cell
- **WHEN** the panel is unlocked and the user right-clicks a free cell
- **THEN** Canvas starts with "Free cell", Add card, Add horizontal separator and Add vertical separator

#### Scenario: Background
- **WHEN** the user right-clicks the panel background
- **THEN** Canvas shows Lock panel, Undo, Redo, Default layout, Blank canvas, Layout presets and Cell size, with no element section

### Requirement: Click to add
While the panel is unlocked, a left click on an empty placeholder SHALL open a menu at the pointer with what can go there, without moving the panel:
- on a free cell of the canvas: the card catalogue (one submenu per group); a pick SHALL add the card at that cell, as Canvas ▸ Add card does;
- on an empty placeholder in a CPU/GPU card or a separator: the single-reading catalogue; a pick SHALL fill that placeholder.

A left click on a card, a filled placeholder or the background SHALL keep its usual behaviour (move the card or the panel). While locked, clicks SHALL open nothing. Empty placeholders SHALL read "Click to add" (a "+" when narrow).

#### Scenario: Place a card from a free cell
- **WHEN** the panel is unlocked and the user clicks a free cell and chooses Temperatures ▸ CPU Tctl
- **THEN** a Tctl card appears with its top-left at that cell

#### Scenario: Fill a placeholder in a card
- **WHEN** the user clicks an empty placeholder of an 8×5 CPU card and chooses Fans ▸ AIO pump
- **THEN** the AIO pump reading shows in that placeholder

### Requirement: Head stats of overview cards
Each stat in the head of a CPU or GPU overview card SHALL be a placeholder that can show any single reading:
- **CPU:** stat 1 temperature, 2 power, 3 RAM (by default CPU, CPU package, RAM used).
- **GPU:** stat 1 temperature, 2 memory temperature, 3 power, 4 power limit, 5 VRAM (by default that GPU's readings).
- **Gauge variant:** stats 1 and 2 (CPU), or 1 and 3 (GPU).
- **Load gauge:** it SHALL stay the card's load.

An emptied stat SHALL show nothing while locked, and a dashed placeholder ("Click to add" or "+") while unlocked. A stat showing its default reading SHALL look as before. A stat showing another reading SHALL show it as a compact tile (name, value with unit) in the stat's area.

While the panel is unlocked:
- each head stat SHALL be outlined with dashes;
- a left click on it, or Canvas opened on it, SHALL offer the single-reading catalogue (the shown reading checked), **Empty** and **Default (<reading>)**;
- a choice SHALL apply at once.

Pressing a head stat SHALL NOT start moving the card. The choices SHALL be saved on lock with the card, and SHALL go back to the defaults when the card shows another content. An unknown saved reading SHALL show the default and be logged.

In a tile too narrow for its value, the number SHALL stay whole first: the unit moves to the name line, and the name ends with "…". The value SHALL be cut with "…" only when the number alone does not fit at 28 px.

#### Scenario: Choose a head stat
- **WHEN** the panel is unlocked and the user clicks POWER on a 6×4 CPU card and chooses Fans ▸ AIO pump
- **THEN** that stat shows the AIO pump speed; CPU TEMP and RAM MB are unchanged

#### Scenario: Back to default
- **WHEN** the user opens Canvas on that stat and chooses Default (CPU package)
- **THEN** it shows POWER as before

#### Scenario: Clear a head stat
- **WHEN** the user clicks CPU TEMP on a CPU card and chooses Empty, then locks the panel
- **THEN** the stat's area is a dashed placeholder while unlocked and blank once locked; the choice is kept after a restart

#### Scenario: Kept on lock
- **WHEN** the user locks the panel and restarts it
- **THEN** the card shows the chosen head stats

#### Scenario: Narrow GPU stat
- **WHEN** a GPU head stat (half width) shows Download at 125000 KB/s
- **THEN** it shows "125000" whole, with KB/s on the name line and the name shortened with "…"

### Requirement: Readings placed in overview cards
A CPU or GPU overview card bigger than its head SHALL draw its head (the richest variant that fits) at its design size in its top-left cells. The rest of the card is its free area, made of the canvas cells.

While the panel is unlocked:
- **Free cells:** every free cell of the free area SHALL be drawn as a dashed "+" placeholder of one cell.
- **Placing a reading:** a click or Canvas on a free cell SHALL offer the single-reading catalogue. Choosing a reading SHALL place it 2×1 from that cell (from the cell to its left when it is the last free cell of its row). Nothing is placed when 2×1 does not fit.
- **Placed readings:**
  - Each SHALL be drawn as a small card at its cells, with the variants of a reading card of that size.
  - Each SHALL have resize grips on its edges and corners, snapped to the cells, at least 2×1. A resize SHALL be refused (red outline) when it would cover the head or another placed reading, or leave the card.
  - Canvas on a placed reading SHALL offer the single-reading catalogue (current checked) and **Empty**, which removes it.

While locked, placed readings SHALL show, and free cells SHALL be blank. Placed readings that no longer fit after the card is resized or shows another content SHALL be removed. Settings with the former placeholder blocks SHALL be converted to placed readings at the same cells.

While unlocked, the Canvas menu opened on a CPU or GPU card with a free area (or with readings placed in it) SHALL also offer **Clear readings**, right after Show, which removes every reading placed in it at once (disabled when there is none).

#### Scenario: Place and resize a reading
- **WHEN** the panel is unlocked, the user clicks the "+" at column 7, row 1 of an 8×5 CPU card, chooses Temperatures ▸ VRM, then drags its bottom edge down two rows
- **THEN** VRM shows 2×1 at that cell, then 2×3

#### Scenario: Refused over the head
- **WHEN** the user drags the left edge of that reading over the head
- **THEN** the outline is red and the reading keeps its size

#### Scenario: Card made smaller
- **WHEN** a 9×5 CPU card with a reading at columns 7–8 is resized to 7×5
- **THEN** that reading is removed; readings that still fit stay

### Requirement: My layouts
Canvas ▸ **My layouts ▸** SHALL offer 3 slots. Each slot's submenu SHALL be named after what it holds ("Slot 1 (empty)", or "Slot 1: 5 cards, Large, 14 Nov 19:55") and contain:
- **Save current layout here**: stores the canvas as shown (cards, separators, their readings and styles, and the cell size) in the slot, replacing what was there. It SHALL be saved at once, also while locked.
- **Load** (enabled while unlocked when the slot holds a layout): replaces the canvas with the slot's layout on its own cell size, like a preset; saved on lock like any edit.
- **Clear** (enabled when the slot holds a layout): empties the slot, at once.

My layouts SHALL also offer **Export current layout to file…**, which writes the canvas as shown (cards, separators, readings, styles, cell size) to a JSON file the user picks, and **Import layout from file…** (enabled while unlocked), which shows the layout of such a file on its own cell size, like Load. A file that can't be read SHALL change nothing; the panel says so and logs why.

#### Scenario: Save and load
- **WHEN** the user saves a layout on Large cells in slot 1, chooses Blank canvas on Medium cells, then loads slot 1
- **THEN** the panel shows the saved cards and separators on Large cells again

### Requirement: Filling empty space
While unlocked, Canvas ▸ **Fill empty space with ▸** SHALL offer one item per single-reading group. Choosing a group SHALL add a card for each of its readings that isn't on the canvas yet, in catalogue order, each at the first free cell (reading order) where it fits at its default size, or the largest smaller size down to the smallest card, until no free cell takes one. Existing cards and separators SHALL not move. While locked, the item SHALL be disabled.

#### Scenario: Fill with fans
- **WHEN** the canvas holds a 6×4 CPU card and a 2×2 CPU fan card, and the user chooses Fill empty space with ▸ Fans
- **THEN** the other fans appear as 2×2 cards in the free cells, left to right then down, and the CPU fan isn't added twice

### Requirement: Undo and redo
While unlocked, every change to the canvas (adding, moving, resizing, removing or changing cards, separators and their readings, layouts, presets, cell size) SHALL be undoable: Canvas ▸ **Undo** (Ctrl+Z) SHALL put back the canvas as it was before the last change, and **Redo** (Ctrl+Y) SHALL apply again the last undone change, up to 30 steps. An action that changes nothing (a drop or resize that doesn't fit) SHALL not count. A new change SHALL drop what could be redone. While locked, or with nothing to undo or redo, the items SHALL be disabled. Reset panel clears the history. Undone changes are saved on lock like any edit.

#### Scenario: Undo a change
- **WHEN** the user adds a Tctl card, makes it plain, then chooses Undo
- **THEN** the Tctl card is shown with its usual style again, and Redo makes it plain again

### Requirement: Flipping the layout
While unlocked, Canvas ▸ **Flip layout ▸** SHALL offer **Left ↔ right** and **Top ↔ bottom**. Each SHALL move every card and separator to its mirror cells across the grid. The readings along a separator in that direction SHALL be mirrored too; CPU and GPU cards SHALL keep their head top-left with their placed readings where they were. Contents, sizes, styles and readings are kept. Flipping twice in the same direction gives the layout back. While locked, the item SHALL be disabled.

#### Scenario: Flip left to right
- **WHEN** an 8×4 CPU card is at column 1 and a 2×2 VRM card at column 17 of the 18 × 5 grid, and the user chooses Flip layout ▸ Left ↔ right
- **THEN** the CPU card is at column 11 and the VRM card at column 1

### Requirement: Layout presets
The panel SHALL offer 11 predefined layouts in Canvas ▸ **Layout presets ▸**, in this order: Gaming, Streaming, AI server, Rendering, Overclocking, Thermals, Storage, Downloads, Desk clock, Dashboard, Local AI. Local AI SHALL be written directly as cards and lines on Extra small cells and converted to the current cell size like any grid. Each item SHALL show a one-line tooltip saying what the preset is for.

While the panel is unlocked, choosing a preset SHALL replace the cards and separators at once with the preset's:
- its separators and their readings (written as the former header, footer and vertical bar, each becoming a separator at its place);
- the cards, at their cells;
- readings placed inside overview cards;
- head stats at their defaults.

Choosing a preset SHALL keep the current cell size. Presets are defined on Medium cells. On another cell size, their cards SHALL be converted as in "Cards kept when the cell size changes".

The new layout SHALL be saved on lock, like any other edit. While locked, the presets SHALL be disabled.

Every preset SHALL fit exactly the grid it was written for (the former bars' grid on Medium cells); on today's grid its cards are converted past its separators, and those that don't fit are left out (logged). Every preset SHALL use only known contents and readings. Every preset SHALL meet the readability rules with worst-case and missing values: text ≥ 24 px, values ≥ 28 px, nothing overlapping or leaving its card.

#### Scenario: Apply a preset
- **WHEN** the panel is unlocked and the user chooses Canvas ▸ Layout presets ▸ AI server
- **THEN** the panel shows the AI server separators and cards: both GPU cards, the loaded model, the GPU fans and drive reads

#### Scenario: Saved on lock
- **WHEN** the user applies Desk clock, then locks the panel and restarts it
- **THEN** the panel shows the Desk clock layout

#### Scenario: Locked
- **WHEN** the panel is locked and the user opens Canvas ▸ Layout presets
- **THEN** every preset is disabled

#### Scenario: Preset with a footer
- **WHEN** the user applies Overclocking on Medium cells
- **THEN** the panel shows a separator at the top with every temperature, one at the bottom with every power reading and limit, and three overview cards between them

#### Scenario: Preset on another cell size
- **WHEN** the cell size is Large and the user applies Gaming
- **THEN** the panel stays on Large cells and shows the Gaming separator and its cards converted to the 14 × 4 grid

### Requirement: Value and maximum
While unlocked, the menu of a card that draws a number reading other than memory SHALL offer **Show maximum**, checked when on; when on, each such reading SHALL show its value against its maximum ("62 / 95°C") in the shown unit. The maximum SHALL be the card's own (single reading cards: **Set maximum…**, empty for the default), else the part's rated maximum (CPU 95 °C / 230 W, GPU 87 °C / 180 W, drives 70 °C and their sequential speeds), else the reading's range. Turning it on for a reading with no known maximum SHALL ask for one first, and cancelling leaves it off. A reading drawn with a ring or a bar SHALL have the gauge end at the maximum and show the maximum at the gauge's end instead of after the value: under the ring's end, right-aligned above or under the bar's right end. Otherwise, on a narrow card the maximum SHALL get shorter before it is left out (" / 2500 rpm", "/2500 rpm", "/2500"). A card too narrow to show even the shortest form without cutting the name SHALL show the value and unit only. The menu of a head stat or a placed reading SHALL also offer its card's **Show maximum on this card** (and **Show total memory on this card** when the card shows memory), as a card filled with them has no other spot to right-click. Saved on lock with the card and undoable.

#### Scenario: CPU temperature against its maximum
- **WHEN** the user checks Show maximum on the CPU temperature card
- **THEN** it reads "62 / 95°C"

#### Scenario: A fan's maximum at the gauge's end
- **WHEN** the CPU fan card has the Ring or Bar style and shows its maximum
- **THEN** "2500" sits at the end of the ring or bar, which is full at 2500 rpm, and the value reads without "/ 2500"

#### Scenario: A fan in the Drives card's stats
- **WHEN** the user right-clicks the CPU fan stat of a Drives card and checks Show maximum on this card
- **THEN** the fan stat reads its value with "/2500"

### Requirement: Small temperature cards
On Extra small cells, every reading card (temperatures, fans, loads, power, memory, storage, network, system), the CPU and GPU overview cards (showing their load) and the text card SHALL also fit two smaller shapes: name over value ("mini", 2×2 cells) and name and value on one line ("strip", 3×1 cells). A number SHALL always be whole (24 px or more): its unit is dropped when there is no room beside it, and a name too long to fit whole beside or above it (24 px) SHALL be hidden, never cut, with the name in the card's tooltip and the value centred. Only a text reading too long for the card ends with "…". A card size SHALL be accepted when some variant of its content fits it; resizing, the Size menu and adding follow that rule, and converting to another cell size grows such a card to the nearest size that fits. Other cell sizes keep their smallest card.

#### Scenario: A temperature on one line
- **WHEN** the user resizes the Tctl card to 3×1 on Extra small cells
- **THEN** it shows "Tctl 105°C" on one line

#### Scenario: A name too long for a small card
- **WHEN** the MP700 PRO temperature card is 3×1 or 2×2 on Extra small cells
- **THEN** it shows only the temperature, and hovering it shows "MP700 PRO"

#### Scenario: A fan in a small square card
- **WHEN** the user resizes the CPU fan card to 2×2 on Extra small cells
- **THEN** it shows its speed whole ("9999"), without "rpm" when the unit doesn't fit

#### Scenario: Every card fits 2×2 and 3×1
- **WHEN** the user resizes any reading card, the CPU or a GPU card, or a text card on Extra small cells
- **THEN** 2×2 and 3×1 are accepted, and 2×1 is not

### Requirement: Cell size
The panel SHALL offer five cell sizes in Canvas ▸ **Cell size ▸**: Extra small, Small, Medium, Large and Extra large. The current size is checked. Medium is the default. Each size sets the minimum cell width and height:
- **Extra small:** 36 px;
- **Small:** 48 px;
- **Medium:** 62 px;
- **Large:** 80 px;
- **Extra large:** 104 px.

While unlocked, choosing a size SHALL rebuild the grid and its free-cell placeholders at once. While locked, the sizes SHALL be disabled.

#### Scenario: Grid per cell size
- **WHEN** the panel shows a layout
- **THEN** the grid is 30 × 9 on Extra small cells, 23 × 7 on Small, 18 × 5 on Medium, 14 × 4 on Large and 11 × 3 on Extra large

#### Scenario: Placeholders follow the size
- **WHEN** the panel is unlocked on the blank canvas and the user chooses Canvas ▸ Cell size ▸ Large
- **THEN** the whole surface shows 14 × 4 larger dashed "+" placeholders, and Large is checked

#### Scenario: Locked
- **WHEN** the panel is locked and the user opens Canvas ▸ Cell size
- **THEN** every size is disabled

### Requirement: Margin
Canvas ▸ **Margin ▸** SHALL offer Default (10 px at the sides, 6 px at the top and bottom), 0, 20, 40 and 60 px (the current one checked). A margin in px applies to all four sides. The grid SHALL fill the area inside the margin with as many cells as fit at the cell size; while unlocked, choosing a margin SHALL move every card, separator and line to the cells nearest its pixel position, as a cell-size change does (logged). The margin is part of the layout: it SHALL be saved on lock, restored at start, undone and redone with the grid, and disabled while locked. A saved value that isn't offered counts as the default.

#### Scenario: Wider margin
- **WHEN** the user chooses Canvas ▸ Margin ▸ 40 px on Medium cells
- **THEN** the grid spans x 40–1240 and y 40–360 with 17 × 4 cells, and the cards are moved to the nearest of them

### Requirement: Cell counts at other cell sizes
Card sizes in cells in this spec (the 2×1 smallest card, variant minimums, default sizes, the cards of the default layout and presets) SHALL be the Medium sizes. At another cell size, each width and height SHALL be the fewest cells that span at least the same pixels as on Medium. Both spans are measured on a fixed reference grid (the former grid under a 48 px header, x 10–1270, y 52–394). Every content therefore keeps its readability rules at every cell size.

#### Scenario: Smallest card on Small cells
- **WHEN** the cell size is Small and the user opens a card's Size menu
- **THEN** the smallest size offered is 3×2

#### Scenario: Smallest card on Extra small cells
- **WHEN** the cell size is Extra small and the user opens a card's Size menu
- **THEN** the smallest size offered is 4×2

#### Scenario: Head on Extra large cells
- **WHEN** the cell size is Extra large and a CPU overview card is 4×3
- **THEN** it shows the full head

#### Scenario: Medium unchanged
- **WHEN** the cell size is Medium
- **THEN** the smallest card is 2×1, the CPU head needs 6×4 and a reading is added at 2×2, as before

### Requirement: Cards kept when the cell size changes
When the cell size changes, every card SHALL move to the cells nearest its current pixel position and edges. It is grown to the smallest card if needed. Readings placed in overview cards SHALL be converted the same way, inside their card. A card or placed reading that would then leave the grid or overlap an earlier one SHALL be dropped. Contents, head stats and separator readings SHALL be kept. Each change SHALL be logged.

#### Scenario: Reading card to Large cells
- **WHEN** a 2×2 Tctl card is at column 1, row 1 on Medium cells and the user chooses Large
- **THEN** it is a 2×2 Tctl card at column 1, row 1 of the 14 × 4 grid

#### Scenario: No room left
- **WHEN** the user chooses a larger cell size and two cards end up on the same cells
- **THEN** the later card is dropped, and the log says so
