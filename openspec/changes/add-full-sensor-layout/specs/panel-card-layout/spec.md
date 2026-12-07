# panel-card-layout Spec Delta

## MODIFIED Requirements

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
- **Additionally:** after the conversion, Tctl, Board and VRM temperatures are added beside the CPU overview, drive 1's used and free space and read and write throughput beside GPU 1, and drive 2's beside GPU 2. An overview wider than its head, whose free cells are too thin for a placed reading, is cut to its head's width, and its readings share the freed columns' full height, top to bottom. Readings that find no room are left out and logged. Only Extra small cells leave such room; on Small, Medium, Large and Extra large cells the layout is unchanged.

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

### Requirement: Layout presets
The panel SHALL offer 12 predefined layouts in Canvas ▸ **Layout presets ▸**, in this order: Gaming, Streaming, AI server, Rendering, Overclocking, Thermals, Storage, Downloads, Desk clock, Dashboard, Local AI, Full stats. Local AI SHALL be written directly as cards and lines on Extra small cells and converted to the current cell size like any grid. Full stats SHALL be written directly as cards on Extra small cells (30 × 9, no bars, no separators) and converted to the current cell size like any grid. Each item SHALL show a one-line tooltip saying what the preset is for.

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

#### Scenario: Full stats preset
- **WHEN** the panel is unlocked and the user chooses Canvas ▸ Layout presets ▸ Full stats on Extra small cells
- **THEN** the panel shows every reading of the catalogue except the per-core loads, each once: the three overviews, Tctl/Board/VRM inside the CPU card's free area, both drives' used/free/read/write/temperature, the LM Studio model, CPU and GPU clock frequency and CCD temperatures, with every cell used

#### Scenario: Full stats on another cell size
- **WHEN** the cell size is Large and the user applies Full stats
- **THEN** the panel stays on Large cells and shows the Full stats cards converted to the 14 × 4 grid

#### Scenario: Default layout extras on Extra small cells
- **WHEN** the user chooses Canvas ▸ Default layout on Extra small cells
- **THEN** the panel shows the header separator, the three overviews at their head's width and the compact cards, with Tctl, Board and VRM in a column beside the CPU card and each drive's used/free/read/write beside GPU 1 and GPU 2, and no cell left free

#### Scenario: Default layout on Medium
- **WHEN** the user chooses Canvas ▸ Default layout on Medium cells
- **THEN** the panel shows the header separator and the three overviews with their full head, and the log names the extras left out (likewise on Small, Large and Extra large cells)

#### Scenario: Local AI preset
- **WHEN** the user applies Local AI
- **THEN** the panel shows the local-AI cards and lines: the LM Studio model, the loaded GGUF, context tokens, and the loaded model's source path