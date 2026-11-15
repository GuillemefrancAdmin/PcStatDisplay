# Spec Delta

## Purpose

Gives the borderless panel its own controls: a right-click menu to lock it, put it on a monitor, restart it or the sensor service, and close it, plus a per-user saved layout so it comes back where it was put.

## ADDED Requirements

### Requirement: Right-click menu
Right-clicking anywhere on the panel SHALL open a menu at the pointer with the items "Lock position", "Move to monitor", "Restart panel", "Restart sensor service" and "Close panel", styled to match the panel's dark theme. Pressing Esc or clicking elsewhere SHALL close it without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks a tile on the panel
- **THEN** the menu opens at the pointer with the five items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

### Requirement: Manual positioning
While the position is unlocked, dragging the panel with the left mouse button SHALL move it, keeping it 1280×400 physical pixels, and double-clicking SHALL put it back on its assigned monitor (or the automatic placement when none is assigned).

#### Scenario: Drag
- **WHEN** the position is unlocked and the user drags the panel
- **THEN** the panel follows the pointer and stays where it is released

#### Scenario: Double-click
- **WHEN** the position is unlocked and the user double-clicks a panel that was dragged
- **THEN** it returns to the top-left corner of its assigned monitor

### Requirement: Position lock
"Lock position" SHALL be a check item. While it is checked, the panel SHALL NOT move by user action: dragging and double-clicking do nothing, and "Move to monitor" is disabled. Unchecking it re-enables all three.

#### Scenario: Locked panel ignores dragging
- **WHEN** "Lock position" is checked and the user drags or double-clicks the panel
- **THEN** the panel does not move

#### Scenario: Monitor choice disabled while locked
- **WHEN** "Lock position" is checked and the user opens the menu
- **THEN** "Move to monitor" is shown disabled and its submenu cannot be opened

#### Scenario: Unlock
- **WHEN** the user unchecks "Lock position"
- **THEN** dragging moves the panel again and "Move to monitor" is enabled

### Requirement: Monitor assignment
While the position is unlocked, "Move to monitor" SHALL list every connected monitor with its number, resolution and whether it is primary, plus "Automatic", with a check on the current choice. Choosing a monitor SHALL place the panel at that monitor's top-left corner and assign it there; "Automatic" SHALL return to the default placement.

#### Scenario: Move to another monitor
- **WHEN** the user chooses monitor 2 in "Move to monitor"
- **THEN** the panel moves to monitor 2's top-left corner, covering the whole monitor if it is 1280×400, and monitor 2 is shown checked

#### Scenario: Back to automatic
- **WHEN** the user chooses "Automatic"
- **THEN** the panel is placed as it is when no monitor is assigned, and "Automatic" is shown checked

### Requirement: Saved layout
The lock state, the assigned monitor and a dragged position SHALL be saved for the current Windows user as soon as they change, durably enough to survive a reboot, a panel crash or a PC crash, and restored when the panel starts. A saved monitor or position SHALL be ignored, and logged, when that monitor is no longer connected.

#### Scenario: Survives a restart
- **WHEN** the user assigns the panel to monitor 2, locks it, and logs on again later
- **THEN** the panel starts on monitor 2 and is still locked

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
- **THEN** the panel starts unlocked with the automatic placement, and the problem is logged if the file existed

### Requirement: Restart panel
"Restart panel" SHALL close the panel and start a new instance with the same command-line switches, without a UAC prompt.

#### Scenario: Restart with switches
- **WHEN** the panel was started with `--topmost` and the user chooses "Restart panel"
- **THEN** a new panel appears with `--topmost` in effect, at the saved layout, and the old one is gone

### Requirement: Restart sensor service
"Restart sensor service" SHALL stop and start the sensor service without a UAC prompt. While the restart runs the item SHALL be disabled; the panel shows its usual service notice and resumes live values when the service is back. A failure SHALL be shown on the panel and logged.

#### Scenario: Successful restart
- **WHEN** the user chooses "Restart sensor service"
- **THEN** the service stops and starts again, and the panel shows live values again within a few seconds without being restarted

#### Scenario: Not allowed
- **WHEN** the service was installed by a version of the install script that didn't grant this right, and the user chooses "Restart sensor service"
- **THEN** the panel shows that the service could not be restarted and how to fix it, and nothing else changes

### Requirement: Close panel
"Close panel" SHALL exit the panel. The sensor service keeps running.

#### Scenario: Close
- **WHEN** the user chooses "Close panel"
- **THEN** the panel window disappears, the panel process exits, and the sensor service is still running
