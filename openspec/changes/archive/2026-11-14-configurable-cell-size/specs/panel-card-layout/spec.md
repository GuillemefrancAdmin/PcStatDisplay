## ADDED Requirements

### Requirement: Cell size
The panel SHALL offer four cell sizes in Canvas ▸ **Cell size ▸**: Small, Medium, Large and Extra large. The current size is checked. Medium is the default. Each size sets the minimum cell width and height:
- **Small:** 48 px;
- **Medium:** 62 px;
- **Large:** 80 px;
- **Extra large:** 104 px.

While unlocked, choosing a size SHALL rebuild the grid and its free-cell placeholders at once. While locked, the sizes SHALL be disabled.

#### Scenario: Grid per cell size under a header bar
- **WHEN** only the header bar is on
- **THEN** the grid is 23 × 6 on Small cells, 18 × 5 on Medium, 14 × 4 on Large and 11 × 3 on Extra large

#### Scenario: Placeholders follow the size
- **WHEN** the panel is unlocked on the blank canvas and the user chooses Canvas ▸ Cell size ▸ Large
- **THEN** the whole surface shows 14 × 4 larger dashed "+" placeholders, and Large is checked

#### Scenario: Locked
- **WHEN** the panel is locked and the user opens Canvas ▸ Cell size
- **THEN** every size is disabled

### Requirement: Cell counts at other cell sizes
Card sizes in cells in this spec (the 2×1 smallest card, variant minimums, default sizes, the cards of the default layout and presets) SHALL be the Medium sizes. At another cell size, each width and height SHALL be the fewest cells that span at least the same pixels as on Medium. Both spans are measured on the grid under a header bar. Every content therefore keeps its readability rules at every cell size.

#### Scenario: Smallest card on Small cells
- **WHEN** the cell size is Small and the user opens a card's Size menu
- **THEN** the smallest size offered is 3×2

#### Scenario: Head on Extra large cells
- **WHEN** the cell size is Extra large and a CPU overview card is 4×3
- **THEN** it shows the full head

#### Scenario: Medium unchanged
- **WHEN** the cell size is Medium
- **THEN** the smallest card is 2×1, the CPU head needs 6×4 and a reading is added at 2×2, as before

### Requirement: Cards kept when the cell size changes
When the cell size changes, every card SHALL move to the cells nearest its current pixel position and edges. It is grown to the smallest card if needed. Readings placed in overview cards SHALL be converted the same way, inside their card. A card or placed reading that would then leave the grid or overlap an earlier one SHALL be dropped. Contents, head stats and bar readings SHALL be kept. Each change SHALL be logged.

#### Scenario: Reading card to Large cells
- **WHEN** a 2×2 Tctl card is at column 1, row 1 on Medium cells and the user chooses Large
- **THEN** it is a 2×2 Tctl card at column 1, row 1 of the 14 × 4 grid

#### Scenario: No room left
- **WHEN** the user chooses a larger cell size and two cards end up on the same cells
- **THEN** the later card is dropped, and the log says so

## MODIFIED Requirements

### Requirement: Card grid
The card grid SHALL fill the panel surface left by the bars with nearly square cells, 6 px apart. The cell size (see "Cell size") sets the minimum cell width and height:
- **Number of columns:** as many as fit with each cell at least the minimum width.
- **Number of rows:** as many as fit with each cell at least the minimum height.

The cells fill the area exactly. On Medium cells (62 px), without bars, the grid spans x 10–1270 and y 6–394 and is 18 × 5. With a header bar it is 18 × 5 (cells ≈ 64 × 64), with header and footer 18 × 4, and with a vertical bar it has 16 columns.

Each card SHALL occupy a rectangle of whole cells: a column and row for its top-left cell, and a size from the smallest card (**2×1** on Medium cells, see "Cell counts at other cell sizes") to the grid size. Cards SHALL stay inside the grid and SHALL NOT overlap. A card spanning several cells SHALL also cover the gaps between them.

When a bar change makes the grid smaller:
- a card that no longer fits SHALL be shrunk to fit at its place, never below the smallest card;
- a card that can't keep the smallest card size there, or whose top-left cell is gone, SHALL be removed;
- each change SHALL be logged.

#### Scenario: Grid sizes
- **WHEN** only the header bar is on, on Medium cells
- **THEN** the grid is 18 × 5 with cells of about 64 × 64 px
- **WHEN** the header and footer bars are on, on Medium cells
- **THEN** the grid is 18 × 4
- **WHEN** a vertical bar is on, on Medium cells
- **THEN** the grid has 16 columns

#### Scenario: Overlap refused
- **WHEN** a saved grid has two cards covering the same cell
- **THEN** the later one is dropped when the grid is loaded, and the log says so

#### Scenario: Smallest card
- **WHEN** the user opens a card's Size menu on Medium cells
- **THEN** the smallest size offered is 2×1

### Requirement: Layout saved on lock
Locking the panel SHALL save the panel layout for the current Windows user, durably, with the rest of the panel settings. The layout covers:
- which bars are on, and the reading in each bar placeholder;
- the cell size;
- every card's content, position and size;
- the reading in each card placeholder;
- the grid's cell version.

Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved layout, or the blank canvas when none is saved or it can't be read. A layout saved by an earlier version (presets and placeholders) SHALL be ignored and logged once. A grid saved before bars existed SHALL load with no bars. A layout saved without a cell size SHALL load on Medium cells. An unknown cell size SHALL load as Medium, and the log says so.

A grid saved on the former large cells (9 × 3) SHALL be converted when loaded, and the conversion logged:
- columns ×2;
- rows scaled to the current number of rows, rounded to whole cells;
- cards grown to at least 2×1 where there is room, or dropped otherwise;
- contents and placeholder readings kept.

The default layout (Canvas ▸ Default layout) is a header bar with Uptime, Net ▼, Net ▲, an empty placeholder, Date and Clock, plus the following cards on Medium cells (on another cell size they are converted as in "Cards kept when the cell size changes"):
- **Columns 1–6:** CPU overview 6×4, then AIO pump, CPU fan and CPU OPT as 2×1 compact cards.
- **Columns 7–12:** GPU 1 overview 6×4, then GPU 1 fan, Chassis 3 and 990 PRO temperature.
- **Columns 13–18:** GPU 2 overview 6×4, then GPU 2 fan, Chassis 5 and MP700 PRO temperature.

When loading, the following SHALL be dropped and logged:
- a card with an unknown content, outside the grid, overlapping an earlier card, or smaller than the smallest card;
- a placeholder (in a card or a bar) with an unknown reading, which is left empty.

A card SHALL keep its placeholder readings when it is resized or shows another content.

#### Scenario: Lock saves
- **WHEN** the user turns on bars, fills their placeholders, adds cards, locks the panel and restarts it
- **THEN** the panel shows the same bars, readings and cards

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
- **THEN** the panel shows a CPU card at column 1, row 1, 6 columns wide, spanning rows 1–3 of the 18 × 5 grid, and the log records the conversion

#### Scenario: Settings from the previous version
- **WHEN** the settings file holds a preset `layout` from the previous version and no grid
- **THEN** the panel shows the blank canvas and logs that the old layout was not converted

### Requirement: Canvas menu
The panel menu's **Canvas** submenu SHALL be the single place for every change to the canvas. It SHALL contain, in this order:
1. while the panel is unlocked and the menu was opened on an element, a section for that element, headed by its name:
   - **a card** (e.g. "GPU 1 card"): **Show ▸** the catalogue, **Size ▸** (see "Resizing cards"), **Remove**;
   - **a free cell** ("Free cell"): **Add card ▸** the catalogue;
   - **a placeholder in a card or a bar** ("Placeholder"): one submenu per single-reading group (the current reading checked) and **Empty**;
2. **Lock panel** (see `panel-controls`, "Position lock");
3. **Default layout**, **Blank canvas** and **Layout presets ▸** (see "Layout presets");
4. **Header bar** and **Footer bar** (check items), **Vertical bar ▸** None / Left / Right, and **Cell size ▸** Small / Medium / Large / Extra large (see "Cell size").

The element section SHALL reflect the element under the pointer when the menu was opened. Opening the menu on the background or with the panel locked SHALL show no element section. Every item SHALL act at once, as described in the requirements below. While locked, items 3 and 4 SHALL be disabled.

#### Scenario: Card actions
- **WHEN** the panel is unlocked and the user right-clicks a Tctl card
- **THEN** Canvas starts with "Tctl card" followed by Show, Size and Remove, then Lock panel, the layouts, the bars and the cell size

#### Scenario: Free cell
- **WHEN** the panel is unlocked and the user right-clicks a free cell
- **THEN** Canvas starts with "Free cell" and Add card

#### Scenario: Background
- **WHEN** the user right-clicks the panel background
- **THEN** Canvas shows Lock panel, Default layout, Blank canvas, Layout presets, the bars and Cell size, with no element section

### Requirement: Layout presets
The panel SHALL offer 10 predefined layouts in Canvas ▸ **Layout presets ▸**, in this order: Gaming, Streaming, AI server, Rendering, Overclocking, Thermals, Storage, Downloads, Desk clock, Dashboard. Each item SHALL show a one-line tooltip saying what the preset is for.

While the panel is unlocked, choosing a preset SHALL replace the cards and bars at once with the preset's:
- the bars and their readings;
- the cards, at their cells;
- readings placed inside overview cards;
- head stats at their defaults.

Choosing a preset SHALL keep the current cell size. Presets are defined on Medium cells. On another cell size, their cards SHALL be converted as in "Cards kept when the cell size changes".

The new layout SHALL be saved on lock, like any other edit. While locked, the presets SHALL be disabled.

On Medium cells, every preset SHALL fit the grid its bars leave: no card is dropped or shrunk when it is applied. Every preset SHALL use only known contents and readings. Every preset SHALL meet the readability rules with worst-case and missing values: text ≥ 24 px, values ≥ 28 px, nothing overlapping or leaving its card.

#### Scenario: Apply a preset
- **WHEN** the panel is unlocked and the user chooses Canvas ▸ Layout presets ▸ AI server
- **THEN** the panel shows the AI server bars and cards: both GPU cards, the loaded model, the GPU fans and drive reads

#### Scenario: Saved on lock
- **WHEN** the user applies Desk clock, then locks the panel and restarts it
- **THEN** the panel shows the Desk clock layout

#### Scenario: Locked
- **WHEN** the panel is locked and the user opens Canvas ▸ Layout presets
- **THEN** every preset is disabled

#### Scenario: Preset with a footer
- **WHEN** the user applies Overclocking on Medium cells
- **THEN** the panel shows a header with every temperature, a footer with every power reading and limit, and three overview cards on the 18 × 4 grid between them

#### Scenario: Preset on another cell size
- **WHEN** the cell size is Large and the user applies Gaming
- **THEN** the panel stays on Large cells and shows the Gaming bars and its cards converted to the 14 × 4 grid
