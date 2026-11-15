# Proposal

## Why

The panel is always drawn 1280×400 physical pixels. Assigned to any other monitor it sits small in the corner of a large screen, and on the bar screen when Windows reports it as portrait (400×1280, as here on `\\.\DISPLAY2`) it doesn't fit at all — and "Automatic" doesn't even recognise that screen as the panel's. Assigning a monitor should make the panel use that screen.

## What Changes

- On its monitor (assigned with "Move to monitor", or found by "Automatic"), the panel is scaled to the largest size that fits the screen without distortion, and its window is only as big as the scaled picture, at the monitor's top-left corner. The rest of the screen stays desktop. Example: 1920×1080 → 1920×600; 2560×1440 → 2560×800; 1280×400 → unchanged.
- On a portrait monitor (taller than wide) the panel's picture is turned 90° to fit: 400×1280 → covers the screen exactly. The default turn is clockwise.
- New menu check item **Turn panel left on portrait screens**: turns the picture counter-clockwise instead (it depends on how the screen is mounted). Saved with the other layout settings.
- **Automatic** looks for a 1280×400 monitor, then a 400×1280 one, then falls back to today's 1280×400 on the primary monitor (not scaled, not turned).
- Dragging keeps the panel's current size; dropped on a monitor, the panel takes that monitor's size and turn, keeping the drop point as its top-left corner. Double-click puts it back at the top-left corner of its monitor, as today.
- When the monitor's resolution or orientation changes (e.g. with "Rotate screen"), the panel resizes and turns to match.

Assumptions (minor, recorded here):
- The fallback on the primary monitor stays 1280×400 unscaled, so a missing bar screen doesn't cover the top of the main screen.
- The new check item works while the position is locked (it doesn't move the panel's top-left corner) and is enabled even when the panel is on a landscape monitor, so it can be set in advance.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `display-hosting`: "Target monitor placement" — the panel is sized and turned to its monitor, and Automatic also recognises a 400×1280 monitor.
- `panel-controls`: "Right-click menu" gains the check item; "Manual positioning" no longer fixes the size at 1280×400; "Monitor assignment" scales the panel to the chosen monitor; a new requirement covers the turn direction.

This change builds on `add-monitor-identify` and `add-display-rotation`, which also modify "Right-click menu". Archive them first.

## Impact

- `src/PcStatDisplay/Hosting/PanelLayout.cs`: layout result gains size and turn; new fit rule; Automatic finds 400×1280; visibility and "monitor under" checks use the real size.
- `src/PcStatDisplay/Hosting/MonitorPlacement.cs`: placement and drag size-keeping take a size instead of the 1280×400 constant.
- `src/PcStatDisplay/Hosting/PanelSettings.cs`: new saved flag for the turn direction (old settings files still load).
- `src/PcStatDisplay/MainWindow.xaml(.cs)`: picture turned with a rotate transform inside the existing Viewbox; new menu item; drop applies the monitor's size.
- `tests/PcStatDisplay.Tests/PanelLayoutTests.cs`: fit and turn cases, settings round trip.
- `README.md`: menu table and layout notes.
- No change to the sensor service or the installer.
