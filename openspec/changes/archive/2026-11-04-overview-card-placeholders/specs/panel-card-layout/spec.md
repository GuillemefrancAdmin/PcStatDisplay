# Spec Delta

## ADDED Requirements

### Requirement: Placeholders in overview cards
A CPU or GPU overview card SHALL draw its head (the richest variant that fits, see "Responsive card content") at its design size in its top-left cells, and SHALL turn every other cell of the card into a placeholder inside the card. Placeholders are numbered row by row.

While the panel is unlocked:
- an empty placeholder SHALL be drawn as a dashed outline with "Right-click to add";
- right-clicking a placeholder SHALL open a menu with the single-reading catalogue (one submenu per group, the current reading checked) and **Empty**;
- choosing a reading SHALL show it as a 1×1 tile in that cell at once.

While locked, filled placeholders SHALL show their tiles and empty ones SHALL be blank. Right-clicking the head area SHALL still open the card's menu. Dragging anywhere on the card SHALL move the card.

#### Scenario: Big CPU card
- **WHEN** a CPU overview card is 4×3 and the panel is unlocked
- **THEN** it shows the full head at its normal size in its top-left 3×2 cells and 6 dashed placeholders: the fourth column of the first two rows, and the whole third row

#### Scenario: Fill a placeholder
- **WHEN** the user right-clicks a placeholder in a GPU 1 card and chooses Temperatures ▸ VRM
- **THEN** the placeholder shows the VRM temperature tile inside the GPU 1 card

#### Scenario: Locked card with empty placeholders
- **WHEN** a 3×3 CPU card has one filled placeholder of three and the panel is locked
- **THEN** the card shows its head, the one tile, and blank space where the empty placeholders were

## MODIFIED Requirements

### Requirement: Responsive card content
Each content SHALL define variants, each with a design size and a minimum size in cells. A card SHALL show the richest variant whose minimum size fits the card. For single readings, the card SHALL scale that variant uniformly to fill the card, centred, never below its design size. CPU and GPU overviews SHALL draw it at its design size, and their remaining cells become placeholders (see "Placeholders in overview cards"). All text SHALL keep the readability rules at design size: labels ≥ 24 px, main values ≥ 40 px, nothing overlapping or clipped. The variants are:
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

#### Scenario: Bigger overview keeps its head size
- **WHEN** a GPU 1 overview card is 4×3
- **THEN** it shows the full head at the same size as at 3×2, and placeholders in its other cells

#### Scenario: Bigger reading is larger
- **WHEN** a Tctl card is 3×3
- **THEN** it shows the Tctl tile scaled up to fill the card

#### Scenario: Group too small
- **WHEN** a Fans card is 3×1
- **THEN** it shows the first two fans and its third cell reads "+5"

### Requirement: Layout saved on lock
Locking the panel SHALL save the card grid for the current Windows user, durably, with the rest of the panel settings. The grid includes every card's content, position and size, and the reading in each of its placeholders. Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved grid, or the default grid when none is saved or it can't be read. A layout saved by an earlier version (presets and placeholders) SHALL be ignored and logged once.

The default grid is three columns of three cells:
- **Columns 0–2:** CPU overview 3×2, then AIO pump, CPU fan and CPU OPT at 1×1.
- **Columns 3–5:** GPU 1 overview 3×2, then GPU 1 fan, Chassis 3 and 990 PRO temperature.
- **Columns 6–8:** GPU 2 overview 3×2, then GPU 2 fan, Chassis 5 and MP700 PRO temperature.

When loading, these SHALL be dropped and logged:
- a card with an unknown content, outside the grid, or overlapping an earlier card;
- a placeholder with an unknown reading (it is left empty).

A card SHALL keep its placeholder readings when it is resized or shows another content, so they come back when it grows again or shows an overview again.

#### Scenario: Lock saves
- **WHEN** the user moves, resizes and adds cards, fills placeholders, locks the panel, and restarts it
- **THEN** the panel shows the same cards at the same places and sizes, with the same placeholder readings

#### Scenario: Restart while unlocked
- **WHEN** the user unlocks the panel, changes the grid, and the panel restarts before it is locked
- **THEN** the panel shows the last locked grid, and is unlocked

#### Scenario: First start
- **WHEN** no grid has ever been saved
- **THEN** the panel shows the default grid

#### Scenario: Settings from the previous version
- **WHEN** the settings file holds a preset `layout` from the previous version and no grid
- **THEN** the panel shows the default grid and logs that the old layout was not converted

#### Scenario: Shrink and grow back
- **WHEN** a 4×3 CPU card with filled placeholders is resized to 3×2 and back to 4×3
- **THEN** its placeholders show the same readings again
