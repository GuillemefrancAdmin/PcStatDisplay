# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking the panel SHALL open a menu at the pointer, styled to match the panel's dark theme, with the items:
- "Lock panel"
- "Layout"
- "Move to monitor"
- "Identify monitors"
- "Rotate screen"
- "Turn panel left on portrait screens"
- "Reset panel"
- "Restart panel"
- "Restart sensor service"
- "Close panel"

While the panel is unlocked, right-clicking a card title or a placeholder SHALL open that element's own menu instead (see `panel-card-layout`). Pressing Esc or clicking elsewhere SHALL close any menu without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks the header, or anything while the panel is locked
- **THEN** the menu opens at the pointer with the ten items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

### Requirement: Position lock
"Lock panel" SHALL be a check item that locks the whole panel. While it is checked:
- the panel SHALL NOT move by user action: dragging and double-clicking do nothing, and "Move to monitor" is disabled;
- the card layout SHALL NOT change: "Layout" is disabled, card titles and placeholders open the panel menu, and empty placeholders are hidden.

Checking it SHALL save the card layout. Unchecking it SHALL re-enable all of the above.

#### Scenario: Locked panel ignores dragging
- **WHEN** "Lock panel" is checked and the user drags or double-clicks the panel
- **THEN** the panel does not move

#### Scenario: Monitor and layout choices disabled while locked
- **WHEN** "Lock panel" is checked and the user opens the menu
- **THEN** "Move to monitor" and "Layout" are shown disabled and their submenus cannot be opened

#### Scenario: Unlock
- **WHEN** the user unchecks "Lock panel"
- **THEN** dragging moves the panel again, "Move to monitor" and "Layout" are enabled, and empty placeholders show as dashed outlines

### Requirement: Saved layout
The lock state, the assigned monitor and a dragged position SHALL be saved for the current Windows user as soon as they change. The card layout SHALL be saved when the panel is locked. All of them SHALL be saved durably enough to survive a reboot, a panel crash or a PC crash, and restored when the panel starts. A saved monitor or position SHALL be ignored, and logged, when that monitor is no longer connected.

#### Scenario: Survives a restart
- **WHEN** the user assigns the panel to monitor 2, changes the card layout, locks it, and logs on again later
- **THEN** the panel starts on monitor 2, still locked, with the same card layout

#### Scenario: PC crash
- **WHEN** the user moves and locks the panel and the PC then loses power or crashes
- **THEN** after the PC restarts and the user logs on, the panel appears at the same position and is still locked

#### Scenario: Monitors rearranged
- **WHEN** the panel was dragged onto a monitor, and after a reboot that monitor sits elsewhere in the desktop layout (another monitor came or went)
- **THEN** the panel appears at the same spot on that monitor

#### Scenario: Monitor gone
- **WHEN** the saved monitor is disconnected and the panel starts
- **THEN** the panel uses the automatic placement and the log records that the saved monitor was not found

#### Scenario: Unreadable settings
- **WHEN** the saved settings file is missing or cannot be read
- **THEN** the panel starts unlocked with the automatic placement and the default card layout, and the problem is logged if the file existed

## ADDED Requirements

### Requirement: Reset panel
"Reset panel" SHALL open a submenu with one confirming item, "Reset layout, position and settings". Choosing it SHALL put every saved panel setting back to its default, exactly as if `panel-settings.json` had been deleted:
- the default card layout;
- unlocked;
- automatic monitor placement, with no dragged position;
- clockwise turn on portrait screens;
- no remembered screen orientations.

The panel SHALL then redraw and move to its automatic placement at once. It SHALL record the current orientation of its monitor again, and log the reset. The screen's orientation in Windows SHALL NOT be changed. "Reset panel" SHALL be enabled while the panel is locked.

#### Scenario: Reset a customised panel
- **WHEN** the panel is locked on monitor 2 with a 1-card layout, and the user chooses Reset panel ▸ Reset layout, position and settings
- **THEN** the panel shows the default 3-card layout, unlocked, at the automatic placement, and a restart shows the same

#### Scenario: Cancel
- **WHEN** the user opens Reset panel and then presses Esc or clicks elsewhere
- **THEN** nothing changes

