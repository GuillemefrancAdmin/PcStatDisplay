# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

### Requirement: Resizing cards
While the panel is unlocked, the Canvas menu opened on a card SHALL have **Size ▸** every size from 1×1 to the grid size that keeps the card's top-left cell. Sizes that would leave the grid or overlap another card SHALL be shown disabled. The current size is checked. Choosing a size SHALL resize the card at once, and its content SHALL switch variant as needed.

#### Scenario: Size blocked by a neighbour
- **WHEN** a 1×1 card has another card directly to its right
- **THEN** in its Size menu, 2×1 is disabled and 1×2 is enabled if the cell below is free

### Requirement: Adding, changing and removing cards
While the panel is unlocked, through the Canvas menu:
- opened on a free cell, **Add card** ▸ the catalogue SHALL add a card there. It takes the content's default size if it fits at that cell. Otherwise it takes the largest smaller size that fits, down to 1×1.
- opened on a card, **Show** ▸ the catalogue (current content checked; the size is kept) and **Remove** SHALL change or remove that card.
- **Default layout** SHALL show a header bar with Uptime, Net ▼, Net ▲, Date and Clock, plus the default cards.
- **Blank canvas** SHALL remove every bar and card.

#### Scenario: Add an overview where space is short
- **WHEN** the user opens Canvas on a free cell with only 2×2 free from there and adds a CPU overview
- **THEN** a 2×2 CPU card appears there, showing the gauge with temperature and power

#### Scenario: Change content
- **WHEN** the user opens Canvas on a 1×1 Tctl card and chooses Show ▸ Fans ▸ AIO pump
- **THEN** the same card shows the AIO pump fan, still 1×1

#### Scenario: Remove
- **WHEN** the user opens Canvas on a card and chooses Remove
- **THEN** its cells become free and show as dashed outlines

#### Scenario: Default layout
- **WHEN** the user chooses Canvas ▸ Default layout
- **THEN** the panel shows a header bar (uptime, network, date, clock) and the default cards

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

### Requirement: Placeholders in overview cards
A CPU or GPU overview card SHALL draw its head (the richest variant that fits, see "Responsive card content") at its design size in its top-left cells, and SHALL turn every other cell of the card into a placeholder inside the card. Placeholders are numbered row by row.

While the panel is unlocked:
- an empty placeholder SHALL be drawn as a dashed outline with "Right-click to add";
- the Canvas menu opened on a placeholder SHALL offer the single-reading catalogue (one submenu per group, the current reading checked) and **Empty**;
- choosing a reading SHALL show it as a 1×1 tile in that cell at once.

While locked, filled placeholders SHALL show their tiles and empty ones SHALL be blank. The Canvas menu opened on the head area SHALL show the card's actions. Dragging anywhere on the card SHALL move the card.

#### Scenario: Big CPU card
- **WHEN** a CPU overview card is 4×3 and the panel is unlocked
- **THEN** it shows the full head at its normal size in its top-left 3×2 cells and 6 dashed placeholders: the fourth column of the first two rows, and the whole third row

#### Scenario: Fill a placeholder
- **WHEN** the user opens Canvas on a placeholder in a GPU 1 card and chooses Temperatures ▸ VRM
- **THEN** the placeholder shows the VRM temperature tile inside the GPU 1 card

#### Scenario: Locked card with empty placeholders
- **WHEN** a 3×3 CPU card has one filled placeholder of three and the panel is locked
- **THEN** the card shows its head, the one tile, and blank space where the empty placeholders were

### Requirement: Panel bars
The panel SHALL offer three optional bars, which can be combined:
- a **header bar**: a 48 px strip across the top;
- a **footer bar**: the same strip across the bottom;
- a **vertical bar**: a 150 px column on the left or the right, between the header and footer bars.

They are turned on and off in the Canvas menu. Each bar SHALL hold placeholders:
- **Header and footer:** 6 placeholders, side by side.
- **Vertical bar:** as many as fit, each at least 100 px tall.

While unlocked:
- an empty bar placeholder SHALL be drawn as a dashed outline with "Right-click to add";
- the Canvas menu opened on a bar placeholder SHALL offer the single-reading catalogue (one submenu per group) and **Empty**.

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
