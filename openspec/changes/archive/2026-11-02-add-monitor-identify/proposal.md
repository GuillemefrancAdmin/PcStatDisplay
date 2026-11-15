# Proposal

## Why

"Move to monitor" lists monitors as "2: 1280×400 at (2560, 0)", which doesn't tell the user which physical screen is which, especially with several monitors of the same resolution. An "Identify monitors" item, like the Identify button in Windows display settings, shows the number and name on each screen so the right one can be picked.

## What Changes

- New right-click menu item **Identify monitors**, placed just after "Move to monitor".
- Choosing it shows, for 10 seconds, a large label on every connected monitor with its number (the same numbering as "Move to monitor"), its name (the monitor's friendly name, e.g. "DELL U2720Q", falling back to the device name such as `DISPLAY2`), and its resolution.
- The labels disappear on their own after 10 seconds; choosing the item again while they are shown restarts the 10 seconds instead of stacking a second set.
- The item works whether the position is locked or not: it only shows information and never moves the panel.
- The labels never take focus, never cover the whole screen, and let clicks pass through, so other apps keep working while they are shown.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-controls`: the right-click menu gains a sixth item, "Identify monitors", and a new requirement describes the 10-second identification labels.

## Impact

- `src/PcStatDisplay/MainWindow.xaml.cs`: new menu item and handler.
- `src/PcStatDisplay/Hosting/MonitorPlacement.cs`: monitor friendly-name lookup (Windows display configuration API).
- New overlay window for the label shown on each monitor, styled with the panel theme (`Theme/Colors.xaml`, `Theme/Fonts.xaml`).
- `tests/PcStatDisplay.Tests`: label text and name fallback tests.
- `README.md`: menu table gains the new item.
- No change to the sensor service, the saved settings file or the installer.
