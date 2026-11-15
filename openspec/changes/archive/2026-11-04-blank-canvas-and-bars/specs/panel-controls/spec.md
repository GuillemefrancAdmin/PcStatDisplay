# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking the panel SHALL open a menu at the pointer, styled to match the panel's dark theme, with the items:
- "Lock panel"
- "Layout" (▸ "Default layout", "Blank canvas", "Header bar", "Footer bar", "Vertical bar")
- "Move to monitor"
- "Identify monitors"
- "Rotate screen"
- "Turn panel left on portrait screens"
- "Reset panel"
- "Restart panel"
- "Restart sensor service"
- "Close panel"

While the panel is unlocked, right-clicking a card, a free grid cell or a bar placeholder SHALL open that element's own menu instead (see `panel-card-layout`). Pressing Esc or clicking elsewhere SHALL close any menu without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks the panel background, or anything while the panel is locked
- **THEN** the menu opens at the pointer with the ten items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

### Requirement: Manual positioning
While the panel is unlocked, dragging a bar, a free grid cell or the panel background with the left mouse button SHALL move the panel. Dragging a card SHALL move that card on the grid instead (see `panel-card-layout`). While the panel moves, it SHALL keep its current size. When released on a monitor, the panel SHALL be fitted to that monitor with the drop point as its top-left corner. Double-clicking a bar, a free cell or the background SHALL put the panel back on its assigned monitor (or the automatic placement when none is assigned).

#### Scenario: Drag
- **WHEN** the panel is unlocked and the user drags a free cell or a bar
- **THEN** the panel follows the pointer at its current size and stays where it is released

#### Scenario: Drag a card
- **WHEN** the panel is unlocked and the user drags a card
- **THEN** the card moves on the grid and the panel window stays where it is

#### Scenario: Drop on another monitor
- **WHEN** the user drags the panel from a 1280×400 monitor and releases it on a 1920×1080 monitor
- **THEN** the panel becomes 1920×600 with its top-left corner where it was released

#### Scenario: Double-click
- **WHEN** the panel is unlocked and the user double-clicks a free cell of a panel that was dragged
- **THEN** it returns to the top-left corner of its assigned monitor

### Requirement: Reset panel
"Reset panel" SHALL open a submenu with one confirming item, "Reset layout, position and settings". Choosing it SHALL put every saved panel setting back to its default, exactly as if `panel-settings.json` had been deleted:
- the blank canvas (no bars, no cards);
- unlocked;
- automatic monitor placement, with no dragged position;
- clockwise turn on portrait screens;
- no remembered screen orientations.

The panel SHALL then redraw and move to its automatic placement at once. It SHALL record the current orientation of its monitor again, and log the reset. The screen's orientation in Windows SHALL NOT be changed. "Reset panel" SHALL be enabled while the panel is locked.

#### Scenario: Reset a customised panel
- **WHEN** the panel is locked on monitor 2 with bars and cards, and the user chooses Reset panel ▸ Reset layout, position and settings
- **THEN** the panel shows the blank canvas, unlocked, at the automatic placement, and a restart shows the same

#### Scenario: Cancel
- **WHEN** the user opens Reset panel and then presses Esc or clicks elsewhere
- **THEN** nothing changes
