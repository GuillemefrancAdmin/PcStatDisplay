# Spec Delta

## MODIFIED Requirements

### Requirement: Target monitor placement
On start, the system SHALL place the window from the saved layout when it still applies: a dragged position (kept relative to the monitor it was dropped on) that is still on screen, otherwise the top-left corner of the assigned monitor if it is connected. Without a usable saved layout, it SHALL find the monitor whose bounds are 1280×400 and size and place the window to cover exactly that monitor.

#### Scenario: Small monitor present
- **WHEN** no layout is saved and a 1280×400 monitor is connected next to the main monitor
- **THEN** the panel window opens on that monitor, at its origin, covering all of it

#### Scenario: Small monitor absent
- **WHEN** no layout is saved and no monitor has 1280×400 bounds
- **THEN** the window opens at 1280×400 on the primary monitor, so the panel can still be seen

#### Scenario: Assigned monitor
- **WHEN** the panel was assigned to a monitor that is still connected
- **THEN** the window opens at that monitor's top-left corner, even if another monitor is 1280×400

#### Scenario: Saved dragged position
- **WHEN** the panel was last dragged onto a monitor that is still connected
- **THEN** the window opens at the same spot on that monitor, even if the monitor has moved in the desktop layout
