# Proposal

## Why

The bar screen (`\\.\DISPLAY2`) is reported by Windows as 400×1280 and has to be turned (to 270° on this PC) for the 1280×400 panel to fit. Windows normally keeps that orientation, but some drivers and display layouts restore the default orientation after a reboot, a driver update or a monitor reconnect, and then the panel no longer fits its screen. The panel should remember the orientation chosen for its screen and put it back when it starts.

## What Changes

- The panel saves, per monitor, the orientation chosen for it, in `panel-settings.json`, as soon as it changes:
  - when the user turns the panel's monitor with **Rotate screen**;
  - when the orientation of an already remembered monitor is changed while the panel runs (e.g. in Windows Settings), so a deliberate change is followed, not undone;
  - the first time the panel runs on a monitor it has no saved orientation for, it records that monitor's current orientation (so the 270° set today is remembered once this version is installed).
- At start, for every remembered monitor that is connected, the panel re-applies the saved orientation if Windows reports a different one, and logs it. Failures are logged and shown on the panel; nothing else changes.
- Monitors are identified by their hardware identity (the monitor's EDID-based device path), not by the `DISPLAYn` number, which Windows can renumber after a reboot; a monitor that isn't found is skipped and logged.
- Deleting `panel-settings.json` forgets the saved orientations along with the rest of the layout.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-controls`: "Rotate screen" no longer relies only on Windows to keep the orientation; a new requirement covers remembering and re-applying it.

`fit-panel-to-monitor` (in progress) also extends `panel-settings.json`; the two changes add different fields and don't edit the same requirements.

## Impact

- `src/PcStatDisplay/Hosting/PanelSettings.cs`: new list of saved orientations (old files still load).
- `src/PcStatDisplay/Hosting/MonitorPlacement.cs`: monitor hardware path read with the existing display-configuration query.
- `src/PcStatDisplay/Hosting/ScreenRotation.cs`: read a monitor's orientation; set an absolute orientation.
- `src/PcStatDisplay/MainWindow.xaml.cs`: re-apply at start, record after "Rotate screen" and on display changes.
- `tests/PcStatDisplay.Tests`: settings round trip, re-apply decisions.
- `README.md`: saved settings and reset notes.
- No change to the sensor service or the installer.
