# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking the panel SHALL open a menu at the pointer, styled to match the panel's dark theme, with the items:
- "Lock panel"
- "Layout" (▸ "Restore default cards", "Remove all cards")
- "Move to monitor"
- "Identify monitors"
- "Rotate screen"
- "Turn panel left on portrait screens"
- "Reset panel"
- "Restart panel"
- "Restart sensor service"
- "Close panel"

While the panel is unlocked, right-clicking a card or a free grid cell SHALL open that element's own menu instead (see `panel-card-layout`). Pressing Esc or clicking elsewhere SHALL close any menu without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks the header, or anything while the panel is locked
- **THEN** the menu opens at the pointer with the ten items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

### Requirement: Manual positioning
While the panel is unlocked, dragging the header or a free grid cell with the left mouse button SHALL move the panel. Dragging a card SHALL move that card on the grid instead (see `panel-card-layout`). While the panel moves, it SHALL keep its current size. When released on a monitor, the panel SHALL be fitted to that monitor with the drop point as its top-left corner. Double-clicking the header or a free cell SHALL put the panel back on its assigned monitor (or the automatic placement when none is assigned).

#### Scenario: Drag
- **WHEN** the panel is unlocked and the user drags its header
- **THEN** the panel follows the pointer at its current size and stays where it is released

#### Scenario: Drag a card
- **WHEN** the panel is unlocked and the user drags a card
- **THEN** the card moves on the grid and the panel window stays where it is

#### Scenario: Drop on another monitor
- **WHEN** the user drags the panel by its header from a 1280×400 monitor and releases it on a 1920×1080 monitor
- **THEN** the panel becomes 1920×600 with its top-left corner where it was released

#### Scenario: Double-click
- **WHEN** the panel is unlocked and the user double-clicks the header of a panel that was dragged
- **THEN** it returns to the top-left corner of its assigned monitor

### Requirement: Position lock
"Lock panel" SHALL be a check item that locks the whole panel. While it is checked:
- the panel SHALL NOT move by user action: dragging and double-clicking do nothing, and "Move to monitor" is disabled;
- the card grid SHALL NOT change: "Layout" is disabled, cards can't be dragged, cards and free cells open the panel menu, and free cells are hidden.

Checking it SHALL save the card grid. Unchecking it SHALL re-enable all of the above.

#### Scenario: Locked panel ignores dragging
- **WHEN** "Lock panel" is checked and the user drags or double-clicks the panel or a card
- **THEN** neither the panel nor the card moves

#### Scenario: Monitor and layout choices disabled while locked
- **WHEN** "Lock panel" is checked and the user opens the menu
- **THEN** "Move to monitor" and "Layout" are shown disabled and their submenus cannot be opened

#### Scenario: Unlock
- **WHEN** the user unchecks "Lock panel"
- **THEN** dragging moves the panel or a card again, "Move to monitor" and "Layout" are enabled, and free cells show as dashed outlines
