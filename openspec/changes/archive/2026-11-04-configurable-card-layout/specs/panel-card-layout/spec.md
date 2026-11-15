# Spec Delta

## ADDED Requirements

### Requirement: Preset main-card layouts
The system SHALL offer preset layouts of 1, 2 or 3 main cards side by side, of equal width, between the header and the bottom of the panel (y 52–396). The cards are 10 px from the canvas edges and 8 px apart. The 3-card preset uses today's widths (416, 414, 414 px). The user SHALL choose the preset from the **Layout** submenu of the right-click menu while the panel is unlocked, and the panel SHALL redraw at once.

#### Scenario: Switch to two cards
- **WHEN** the panel is unlocked and the user chooses Layout ▸ 2 cards
- **THEN** two main cards of equal width fill the area under the header, showing the first two main types of the previous layout

#### Scenario: Locked panel
- **WHEN** the panel is locked and the user opens the menu
- **THEN** the Layout submenu is shown disabled

### Requirement: Main card types
Each main card SHALL show one main type: **CPU**, **GPU 1** or **GPU 2**. Each type has a fixed head at the card's top-left: a title with an accent pill, a 206 px load gauge, and big stats.
- **CPU head:** CPU temperature, package power, RAM used with a bar.
- **GPU head:** GPU and memory temperatures, board power, power-limit %, VRAM used with a bar.

While unlocked, right-clicking a card's title SHALL open a menu with the three types, with the current one checked. Choosing a type shown by another card SHALL swap the two cards, including their secondary cards. A type SHALL never appear twice.

#### Scenario: Change a card's type
- **WHEN** the panel is unlocked with cards CPU, GPU 1, GPU 2, and the user right-clicks the first card's title and chooses GPU 2
- **THEN** the cards become GPU 2, GPU 1, CPU, and each keeps its own secondary cards

### Requirement: Placeholders from card width
Each main card SHALL have placeholders for secondary cards, computed from its width so that every placeholder is at least 130 px wide:
- a strip of `floor((W − 16) / 130)` placeholders, 92 px tall, under the head (from y 252 in the card);
- for cards wider than the head, a grid of 2 rows × `floor((W − 430) / 130)` columns to the right of the head (x 422 to W − 8).

Placeholders in a row SHALL share the row's width evenly.

#### Scenario: Three cards
- **WHEN** the layout has 3 cards
- **THEN** each card has 3 placeholders in its bottom strip and none beside the head

#### Scenario: One card
- **WHEN** the layout has 1 card (1260 px)
- **THEN** it has 9 placeholders in its bottom strip and 2 rows of 6 beside the head

### Requirement: Secondary card catalogue
The system SHALL offer, as secondary cards, every reading the panel receives:
- **Fans:** AIO pump, CPU, CPU OPT, Chassis 3, Chassis 5, GPU 1, GPU 2.
- **Temperatures:** CPU, Tctl, board, VRM, GPU 1, GPU 1 VRAM, GPU 2, GPU 2 VRAM, 990 PRO, MP700 PRO.
- **Load:** CPU, GPU 1, GPU 2.
- **Power:** CPU, GPU 1, GPU 2, GPU 1 limit, GPU 2 limit.
- **Memory:** RAM used, GPU 1 VRAM, GPU 2 VRAM.
- **Storage:** read, write, used % and free GB for each drive.
- **Network:** down, up.
- **Other:** uptime, LM Studio model.

A secondary card SHALL show its name (24 px, in its component's accent colour, or neutral grey for chassis fans and system readings) and its value (40 px) with a muted 24 px unit. Fans, loads, memory and drive usage SHALL also have a bar, using the existing bar threshold rules. Missing readings show "--" and an empty bar.

#### Scenario: Every reading is offered
- **WHEN** the user opens a placeholder's menu
- **THEN** the menu lists the groups above, each with its readings, plus **Empty**

#### Scenario: Value too long
- **WHEN** a value doesn't fit its secondary card at 40 px (e.g. "125000.0 KB/s" in a 130 px card)
- **THEN** the unit moves to the name line, and the value is drawn smaller, never under 28 px, so it is not cut off

#### Scenario: LM Studio model
- **WHEN** the "LM Studio model" card is placed and a model is loaded
- **THEN** it shows the model id and quantization on up to two 24 px lines, ending with "…" if longer

### Requirement: Assigning secondary cards
While the panel is unlocked, right-clicking a placeholder SHALL open a menu with the catalogue (one submenu per group), the current choice checked, and **Empty**. Choosing an entry SHALL show that secondary card in the placeholder at once. The same reading MAY be placed in more than one placeholder.

#### Scenario: Add a temperature
- **WHEN** the panel is unlocked and the user right-clicks an empty placeholder in the CPU card and chooses Temperatures ▸ Tctl
- **THEN** the placeholder shows "Tctl" with the live temperature in °C

#### Scenario: Clear a placeholder
- **WHEN** the user right-clicks a filled placeholder and chooses Empty
- **THEN** the placeholder becomes empty

### Requirement: Edit mode while unlocked
While the panel is unlocked, empty placeholders SHALL be drawn as dashed outlines with "Right-click to add". Right-clicking a placeholder or a card title SHALL open its own menu. Right-clicking anywhere else SHALL open the panel menu. While locked:
- empty placeholders SHALL NOT be drawn;
- the filled secondary cards of each row SHALL share the row's width evenly;
- right-clicking anywhere SHALL open the panel menu.

#### Scenario: Locked view
- **WHEN** a GPU card has 3 placeholders with two fans in the first two and the panel is locked
- **THEN** the two fans share the strip's width and no empty outline is shown

#### Scenario: Unlocked view
- **WHEN** the user unlocks the panel
- **THEN** the empty third placeholder appears as a dashed outline and the fans go back to one third of the strip each

### Requirement: Layout saved on lock
Locking the panel SHALL save the card layout (preset, main card types, and the secondary card in every placeholder) for the current Windows user, durably, with the rest of the panel settings. Changes made while unlocked SHALL NOT be saved until the panel is locked. At start, the panel SHALL show the last saved layout, or the default layout when none is saved or it can't be read.

The default layout is 3 cards:
- **CPU:** AIO pump, CPU and CPU OPT fans.
- **GPU 1:** GPU 1 fan and Chassis 3.
- **GPU 2:** GPU 2 fan and Chassis 5.

The GPU cards' third placeholders are empty.

Secondary card choices SHALL be kept per main type even when a preset change hides some placeholders, so switching back shows them again. An unknown card id in the saved layout SHALL load as an empty placeholder and be logged.

#### Scenario: Lock saves
- **WHEN** the user changes the layout, locks the panel, and restarts it
- **THEN** the panel shows the changed layout

#### Scenario: Restart while unlocked
- **WHEN** the user unlocks the panel, changes the layout, and the panel restarts before it is locked
- **THEN** the panel shows the last locked layout, and is unlocked

#### Scenario: First start
- **WHEN** no layout has ever been saved
- **THEN** the panel shows the default layout, which looks like today's panel

#### Scenario: Back to three cards
- **WHEN** the CPU card had 21 placeholders filled in the 1-card preset and the user switches to 3 cards
- **THEN** the CPU card shows the cards of its first 3 strip placeholders, and switching back to 1 card shows all 21 again
