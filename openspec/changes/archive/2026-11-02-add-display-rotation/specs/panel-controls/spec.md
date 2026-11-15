# Spec Delta

## MODIFIED Requirements

### Requirement: Right-click menu
Right-clicking anywhere on the panel SHALL open a menu at the pointer with the items "Lock position", "Move to monitor", "Identify monitors", "Rotate screen", "Restart panel", "Restart sensor service" and "Close panel", styled to match the panel's dark theme. Pressing Esc or clicking elsewhere SHALL close it without doing anything.

#### Scenario: Open the menu
- **WHEN** the user right-clicks a tile on the panel
- **THEN** the menu opens at the pointer with the seven items, and the panel keeps updating behind it

#### Scenario: Dismiss the menu
- **WHEN** the menu is open and the user presses Esc
- **THEN** the menu closes and nothing else changes

## ADDED Requirements

### Requirement: Rotate screen
"Rotate screen" SHALL offer "90° right" and "90° left". Choosing one SHALL change the Windows orientation of the monitor showing the panel by 90°, clockwise for right and counter-clockwise for left, as a normal user without a UAC prompt, and leave other monitors unchanged. Windows SHALL keep the new orientation after a restart. The panel SHALL then place itself on that monitor again.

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
