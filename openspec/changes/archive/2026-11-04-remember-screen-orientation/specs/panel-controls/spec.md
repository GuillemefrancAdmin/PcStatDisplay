# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
