# Spec Delta

## ADDED Requirements

### Requirement: Panel bars
The panel SHALL offer three optional bars, which can be combined:
- a **header bar**: a 48 px strip across the top;
- a **footer bar**: the same strip across the bottom;
- a **vertical bar**: a 150 px column on the left or the right, between the header and footer bars.

Each bar SHALL hold placeholders:
- **Header and footer:** 6 placeholders, side by side.
- **Vertical bar:** as many as fit, each at least 100 px tall.

While unlocked:
- an empty bar placeholder SHALL be drawn as a dashed outline with "Right-click to add";
- right-clicking a bar placeholder SHALL open the single-reading catalogue (one submenu per group) and **Empty**.

How a placed reading looks:
- **Header and footer:** one line, with the name (24 px) followed by the value. The value is at least 28 px; the clock and date show only their value.
- **Vertical bar:** the usual 1×1 tile.

While locked, empty bar placeholders SHALL be blank, and a thin colour rule SHALL separate each bar from the grid.

#### Scenario: Header bar like the old header
- **WHEN** the user turns the header bar on and fills it with Uptime, Net ▼, Net ▲, Date and Clock
- **THEN** the top strip shows them on one line each, like the former header

#### Scenario: Combined bars
- **WHEN** the header bar, the footer bar and a left vertical bar are on
- **THEN** the header and footer span the full width, the vertical bar sits between them on the left, and the grid fills the rest

### Requirement: Blank canvas
With no saved layout, and after **Layout ▸ Blank canvas** or **Reset panel**, the panel SHALL show a blank canvas: no bars, no cards, and the grid covering the whole surface. While unlocked, every cell is a dashed placeholder. On first start, the panel SHALL be unlocked, so the placeholders are visible.

#### Scenario: First start
- **WHEN** the panel starts with no settings file
- **THEN** it is unlocked and shows only dashed placeholders over the whole 1280×400 surface

## MODIFIED Requirements

### Requirement: Card grid
The card grid SHALL fill the panel surface left by the bars, with 8 px between cells and between the grid and the bars:
- **Number of columns:** as many as fit with each cell at least 130 px wide, up to 9.
- **Number of rows:** as many as fit with each cell at least 105 px tall, up to 3.

Without bars, the grid spans x 10–1270 and y 6–394 (9 × 3). Each card SHALL occupy a rectangle of whole cells: a column and row for its top-left cell, and a size from 1×1 to the grid size. Cards SHALL stay inside the grid and SHALL NOT overlap. A card spanning several cells SHALL also cover the gaps between them.

When a bar change makes the grid smaller:
- a card that no longer fits SHALL be shrunk to fit at its place;
- a card whose top-left cell is gone SHALL be removed;
- each change SHALL be logged.

#### Scenario: Grid sizes
- **WHEN** only the header bar is on
- **THEN** the grid is 9 × 3, from y 52 to 394
- **WHEN** the header and footer bars are on
- **THEN** the grid is 9 × 2
- **WHEN** a vertical bar is on
- **THEN** the grid has 8 columns

#### Scenario: Overlap refused
- **WHEN** a saved grid has two cards covering the same cell
- **THEN** the later one is dropped when the grid is loaded, and the log says so

#### Scenario: Card no longer fits
- **WHEN** a 3×3 card sits in the first column and the user turns the footer bar on
- **THEN** the card becomes 3×2

### Requirement: Adding, changing and removing cards
While the panel is unlocked:
- right-clicking a free cell SHALL open **Add card** ▸ the catalogue. The new card SHALL take the content's default size if it fits at that cell. Otherwise it SHALL take the largest smaller size that fits, down to 1×1.
- right-clicking a card SHALL open its menu with **Show** ▸ the catalogue (current content checked; the size is kept), **Size** (see "Resizing cards") and **Remove**.
- the panel menu's **Layout** submenu SHALL offer:
  - **Default layout:** a header bar with Uptime, Net ▼, Net ▲, Date and Clock, plus the default cards;
  - **Blank canvas;**
  - **Header bar** and **Footer bar** (check items);
  - **Vertical bar** ▸ None / Left / Right.

#### Scenario: Add an overview where space is short
- **WHEN** the user adds a CPU overview on a free cell with only 2×2 free from there
- **THEN** a 2×2 CPU card appears there, showing the gauge with temperature and power

#### Scenario: Change content
- **WHEN** the user right-clicks a 1×1 Tctl card and chooses Show ▸ Fans ▸ AIO pump
- **THEN** the same card shows the AIO pump fan, still 1×1

#### Scenario: Remove
- **WHEN** the user chooses Remove on a card
- **THEN** its cells become free and show as dashed outlines

#### Scenario: Default layout
- **WHEN** the user chooses Layout ▸ Default layout
- **THEN** the panel shows a header bar (uptime, network, date, clock) and the default cards, as before this change

### Requirement: Layout saved on lock
Locking the panel SHALL save the panel layout for the current Windows user, durably, with the rest of the panel settings. The layout covers:
- which bars are on, and the reading in each bar placeholder;
- every card's content, position and size;
- the reading in each card placeholder.

Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved layout, or the blank canvas when none is saved or it can't be read. A layout saved by an earlier version (presets and placeholders) SHALL be ignored and logged once. A grid saved before bars existed SHALL load with no bars.

The default layout (Layout ▸ Default layout) is a header bar with Uptime, Net ▼, Net ▲, an empty placeholder, Date and Clock, plus three columns of three cells:
- **Columns 0–2:** CPU overview 3×2, then AIO pump, CPU fan and CPU OPT at 1×1.
- **Columns 3–5:** GPU 1 overview 3×2, then GPU 1 fan, Chassis 3 and 990 PRO temperature.
- **Columns 6–8:** GPU 2 overview 3×2, then GPU 2 fan, Chassis 5 and MP700 PRO temperature.

When loading, the following SHALL be dropped and logged:
- a card with an unknown content, outside the grid, or overlapping an earlier card;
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

#### Scenario: Settings from the previous version
- **WHEN** the settings file holds a preset `layout` from the previous version and no grid
- **THEN** the panel shows the blank canvas and logs that the old layout was not converted
