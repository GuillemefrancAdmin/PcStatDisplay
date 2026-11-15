# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking anywhere on the panel SHALL open a menu at the pointer with the items "Lock position", "Move to monitor", "Identify monitors", "Rotate screen", "Turn panel left on portrait screens", "Restart panel", "Restart sensor service" and "Close panel", styled to match the panel's dark theme. Pressing Esc or clicking elsewhere SHALL close it without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks a tile on the panel
- **THEN** the menu opens at the pointer with the eight items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

### Requirement: Manual positioning
While the position is unlocked, dragging the panel with the left mouse button SHALL move it, keeping its current size while dragged; when released on a monitor, the panel SHALL be fitted to that monitor with the drop point as its top-left corner. Double-clicking SHALL put it back on its assigned monitor (or the automatic placement when none is assigned).

#### Scenario: Drag
- **WHEN** the position is unlocked and the user drags the panel
- **THEN** the panel follows the pointer at its current size and stays where it is released

#### Scenario: Drop on another monitor
- **WHEN** the user drags the panel from a 1280×400 monitor and releases it on a 1920×1080 monitor
- **THEN** the panel becomes 1920×600 with its top-left corner where it was released

#### Scenario: Double-click
- **WHEN** the position is unlocked and the user double-clicks a panel that was dragged
- **THEN** it returns to the top-left corner of its assigned monitor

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

## ADDED Requirements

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
