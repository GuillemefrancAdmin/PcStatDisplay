# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking anywhere on the panel SHALL open one menu at the pointer, styled to match the panel's dark theme, with the items:
- "Canvas" (see `panel-card-layout`, "Canvas menu")
- "Move to monitor"
- "Identify monitors"
- "Rotate screen"
- "Turn panel left on portrait screens"
- "Reset panel"
- "Restart panel"
- "Restart sensor service"
- "Close panel"

Cards, free cells, placeholders and bars SHALL NOT have menus of their own. What was right-clicked only decides the first section of "Canvas". Pressing Esc or clicking elsewhere SHALL close the menu without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks a card, a free cell, a bar or the background
- **THEN** the same menu opens at the pointer with the nine items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

### Requirement: Position lock
"Canvas ▸ Lock panel" SHALL be a check item that locks the whole panel. While it is checked:
- the panel SHALL NOT move by user action: dragging and double-clicking do nothing, and "Move to monitor" is disabled;
- the canvas SHALL NOT change: in "Canvas", the layout and bar items are disabled and no section for the right-clicked element is shown; cards can't be dragged; free cells and empty placeholders are hidden.

Checking it SHALL save the layout. Unchecking it SHALL re-enable all of the above.

#### Scenario: Locked panel ignores dragging
- **WHEN** "Lock panel" is checked and the user drags or double-clicks the panel or a card
- **THEN** neither the panel nor the card moves

#### Scenario: Choices disabled while locked
- **WHEN** "Lock panel" is checked and the user right-clicks a card
- **THEN** "Move to monitor" is disabled, and "Canvas" shows "Lock panel" checked with the layout and bar items disabled and no card actions

#### Scenario: Unlock
- **WHEN** the user unchecks "Lock panel"
- **THEN** dragging moves the panel or a card again, "Move to monitor" and the Canvas items are enabled, and free cells show as dashed outlines
