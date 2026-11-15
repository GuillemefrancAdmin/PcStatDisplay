# panel-controls Specification

## Purpose

Gives the borderless panel its own controls: a right-click menu to lock it, put it on a monitor, restart it or the sensor service, and close it, plus a per-user saved layout so it comes back where it was put.

## Requirements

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

### Requirement: Monitor assignment
While the position is unlocked, "Move to monitor" SHALL list every connected monitor with its number, resolution and whether it is primary, plus "Automatic", with a check on the current choice. Choosing a monitor SHALL place the panel at that monitor's top-left corner, fitted to that monitor, and assign it there; "Automatic" SHALL return to the default placement.

#### Scenario: Move to another monitor
- **WHEN** the user chooses monitor 2 in "Move to monitor"
- **THEN** the panel moves to monitor 2's top-left corner, fitted to it (covering the whole monitor if it is 1280×400 or 400×1280), and monitor 2 is shown checked

#### Scenario: Move to a large monitor
- **WHEN** the user chooses a 2560×1440 monitor
- **THEN** the panel is 2560×800 at that monitor's top-left corner

#### Scenario: Back to automatic
- **WHEN** the user chooses "Automatic"
- **THEN** the panel is placed as it is when no monitor is assigned, and "Automatic" is shown checked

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

### Requirement: Identify monitors
"Identify monitors" SHALL show, on every connected monitor, a label with that monitor's number (as in "Move to monitor"), its name and its resolution, for 10 seconds. The name SHALL be the monitor's model name when Windows reports one, otherwise its display device name. The labels SHALL not take focus or block clicks, and SHALL NOT move the panel.

#### Scenario: Show the labels
- **WHEN** two monitors are connected and the user chooses "Identify monitors"
- **THEN** each monitor shows a label such as "2 · DELL U2720Q · 2560×1440", whose number matches that monitor's entry in "Move to monitor"

#### Scenario: Labels go away
- **WHEN** the labels have been shown for 10 seconds
- **THEN** they all disappear without any user action

#### Scenario: Chosen again while shown
- **WHEN** the labels are shown and the user chooses "Identify monitors" again
- **THEN** a single set of labels stays on screen and they disappear 10 seconds after the second choice

#### Scenario: No model name
- **WHEN** Windows reports no model name for a monitor
- **THEN** its label shows the display device name, such as "DISPLAY3", instead

#### Scenario: Works while locked
- **WHEN** "Lock position" is checked and the user chooses "Identify monitors"
- **THEN** the labels are shown and the panel stays where it is

#### Scenario: Other apps keep working
- **WHEN** the labels are shown and the user clicks or types in another application
- **THEN** that application receives the input and keeps focus

### Requirement: Rotate screen
"Rotate screen" SHALL offer "90° right" and "90° left". Choosing one SHALL change the Windows orientation of the monitor showing the panel by 90°, clockwise for right and counter-clockwise for left, as a normal user without a UAC prompt, and leave other monitors unchanged. The new orientation SHALL be kept after a restart, as described in "Remembered screen orientation". The panel SHALL then place itself on that monitor again.

#### Scenario: Rotate right
- **WHEN** the panel is on a monitor in landscape orientation and the user chooses "Rotate screen" → "90° right"
- **THEN** that monitor's picture turns 90° clockwise, its resolution reads with width and height swapped, and the other monitors are unchanged

#### Scenario: Rotate left undoes rotate right
- **WHEN** the user chooses "90° right" and then "90° left"
- **THEN** the monitor is back in its original orientation and resolution

#### Scenario: Full turn
- **WHEN** the user chooses "90° right" four times
- **THEN** the monitor is back in its original orientation

#### Scenario: Survives a reboot
- **WHEN** the user rotates the panel's monitor and restarts the PC
- **THEN** after logon the monitor has the rotated orientation and the panel appears on it

#### Scenario: Panel follows the rotation
- **WHEN** the panel's monitor is rotated
- **THEN** the panel is placed at that monitor's top-left corner, or at its saved position on that monitor, as after any display change

#### Scenario: Rotation refused
- **WHEN** the graphics driver or Windows refuses the new orientation
- **THEN** the panel shows that the screen could not be rotated and why, the refusal is logged, and the monitor's orientation does not change

#### Scenario: Works while locked
- **WHEN** "Lock position" is checked and the user chooses "90° left"
- **THEN** the monitor is rotated

### Requirement: Portrait turn direction
"Turn panel left on portrait screens" SHALL be a check item, unchecked by default. When checked, the panel's picture on a portrait monitor SHALL be turned 90° counter-clockwise instead of clockwise. The choice SHALL be saved with the layout and restored at start, and SHALL take effect at once. It SHALL work while the position is locked.

#### Scenario: Turn left
- **WHEN** the panel is on a 400×1280 monitor turned clockwise and the user checks "Turn panel left on portrait screens"
- **THEN** the picture is turned counter-clockwise instead, still covering the monitor

#### Scenario: No effect on landscape
- **WHEN** the panel is on a landscape monitor and the user checks the item
- **THEN** the panel does not change, and it is turned counter-clockwise when it later goes to a portrait monitor

#### Scenario: Remembered
- **WHEN** the user checks the item and the panel is restarted
- **THEN** the item is still checked and the picture is turned counter-clockwise on a portrait monitor

#### Scenario: Older settings file
- **WHEN** the saved settings were written by a version without this item
- **THEN** the panel starts with the item unchecked and the rest of the layout restored

### Requirement: Remembered screen orientation
The panel SHALL save, per monitor identified by its hardware identity, the orientation chosen with "Rotate screen", any orientation change of a remembered monitor made while the panel runs, and, for a monitor the panel runs on without a saved orientation, its current orientation. At start it SHALL re-apply each saved orientation that differs from the current one on a connected monitor, and log it.

#### Scenario: Windows lost the orientation
- **WHEN** the bar screen was set to 270° and, after a reboot, Windows shows it at 0° (400×1280)
- **THEN** the panel turns it back to 270° (1280×400) when it starts, logs it, and appears on it

#### Scenario: Orientation kept by Windows
- **WHEN** the saved orientation matches what Windows reports at start
- **THEN** the panel changes nothing and logs nothing about it

#### Scenario: Changed in Windows Settings
- **WHEN** the panel is running and the user changes a remembered monitor's orientation in Windows Settings
- **THEN** the new orientation is saved, and the panel does not undo it at the next start

#### Scenario: First run on a monitor
- **WHEN** the panel starts on a monitor that has no saved orientation
- **THEN** that monitor's current orientation is saved and nothing on screen changes

#### Scenario: Monitors renumbered
- **WHEN** after a reboot Windows gives the bar screen another `DISPLAYn` number
- **THEN** the saved orientation is still applied to the bar screen, and to no other monitor

#### Scenario: Monitor not connected
- **WHEN** a remembered monitor is not connected at start
- **THEN** it is skipped, the skip is logged, and its saved orientation is kept for when it comes back

#### Scenario: Re-apply refused
- **WHEN** the driver refuses to re-apply a saved orientation at start
- **THEN** the panel shows that the screen could not be rotated and why, the refusal is logged, and the panel starts normally

#### Scenario: Older settings file
- **WHEN** the settings file was written by a version that didn't save orientations
- **THEN** the panel starts with the rest of the layout restored and records the current orientation of its monitor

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
