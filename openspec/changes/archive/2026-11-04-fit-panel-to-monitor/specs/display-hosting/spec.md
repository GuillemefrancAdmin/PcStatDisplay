# Spec Delta

## MODIFIED Requirements

### Requirement: Target monitor placement
On start, the system SHALL place the window from the saved layout when it still applies: a dragged position (kept relative to the monitor it was dropped on) that is still on screen, otherwise the top-left corner of the assigned monitor if it is connected. Without a usable saved layout, it SHALL use the monitor whose bounds are 1280×400, else one whose bounds are 400×1280, placing the window at its top-left corner. On a monitor used this way the panel SHALL be fitted to it as described in "Fit to monitor".

#### Scenario: Small monitor present
- **WHEN** no layout is saved and a 1280×400 monitor is connected next to the main monitor
- **THEN** the panel window opens on that monitor, at its origin, covering all of it

#### Scenario: Small monitor reported as portrait
- **WHEN** no layout is saved, no monitor is 1280×400, and a monitor is 400×1280
- **THEN** the panel opens on that monitor with its picture turned, covering all of it

#### Scenario: Small monitor absent
- **WHEN** no layout is saved and no monitor has 1280×400 or 400×1280 bounds
- **THEN** the window opens at 1280×400, not scaled or turned, on the primary monitor, so the panel can still be seen

#### Scenario: Assigned monitor
- **WHEN** the panel was assigned to a monitor that is still connected
- **THEN** the window opens at that monitor's top-left corner, fitted to it, even if another monitor is 1280×400

#### Scenario: Saved dragged position
- **WHEN** the panel was last dragged onto a monitor that is still connected
- **THEN** the window opens at the same spot on that monitor, fitted to that monitor, even if the monitor has moved in the desktop layout

## ADDED Requirements

### Requirement: Fit to monitor
On its monitor, the panel SHALL be scaled, keeping its proportions, to the largest size that fits the monitor, and the window SHALL be exactly the size of the scaled picture. On a monitor taller than wide, the picture SHALL be turned 90° first (clockwise, or counter-clockwise when chosen in the menu). When the monitor's resolution or orientation changes, the panel SHALL be fitted again.

#### Scenario: Larger landscape monitor
- **WHEN** the panel is assigned to a 1920×1080 monitor
- **THEN** the window is 1920×600 at the monitor's top-left corner, the picture is undistorted, and the rest of the screen shows the desktop

#### Scenario: Exact panel monitor
- **WHEN** the panel is on a 1280×400 monitor
- **THEN** the window is 1280×400 and the picture is not turned

#### Scenario: Portrait monitor
- **WHEN** the panel is on a 400×1280 monitor
- **THEN** the window is 400×1280 covering the monitor, with the picture turned 90° clockwise so that it reads from top to bottom

#### Scenario: Large portrait monitor
- **WHEN** the panel is on a 1080×1920 monitor
- **THEN** the window is 600×1920 at the monitor's top-left corner with the picture turned

#### Scenario: Monitor rotated while shown
- **WHEN** the panel is fitted to a 1280×400 monitor and that monitor is rotated to 400×1280
- **THEN** the panel turns its picture and resizes to 400×1280 without being restarted
