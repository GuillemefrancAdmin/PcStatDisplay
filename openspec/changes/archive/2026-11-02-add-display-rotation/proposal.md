# Proposal

## Why

1280×400 bar screens are often reported by Windows in the wrong orientation (as 400×1280, or upside down after mounting), and fixing that today means opening Windows display settings, finding the right one among several monitors, and changing its orientation. The panel already knows which monitor it is on, so it can offer the rotation directly from its right-click menu.

## What Changes

- New right-click submenu **Rotate screen**, placed after "Identify monitors", with two items: **90° right** and **90° left**.
- Choosing one changes the Windows orientation of the monitor the panel is on (the same setting as Settings → Display → Display orientation): the picture on that screen turns 90° clockwise ("right") or counter-clockwise ("left") from its current orientation. Four steps in the same direction bring it back.
- Windows keeps the new orientation across restarts and reboots; the panel saves nothing extra.
- After the rotation the panel puts itself back on that monitor as it does after any display change.
- It works as a normal user, without a UAC prompt. If Windows or the graphics driver refuses the rotation, the panel shows why and logs it, and nothing changes.
- Only the monitor the panel is on is rotated; other monitors are not touched.

Assumptions (minor, recorded here):
- The submenu stays enabled while the position is locked: the lock is about dragging the panel, not about the monitor's settings.
- There is no "Keep these changes?" countdown as in Windows Settings: the panel and its menu stay on the rotated screen, so the opposite item undoes it.

## Capabilities

### New Capabilities

_None._

### Modified Capabilities

- `panel-controls`: the right-click menu gains a "Rotate screen" submenu, and a new requirement describes the rotation.

This change builds on `add-monitor-identify` (which adds "Identify monitors" to the same menu requirement). Archive `add-monitor-identify` first.

## Impact

- `src/PcStatDisplay/MainWindow.xaml.cs`: new submenu and handlers.
- New `src/PcStatDisplay/Hosting/ScreenRotation.cs`: reads and changes a monitor's orientation (Windows `EnumDisplaySettingsEx` / `ChangeDisplaySettingsEx`).
- `tests/PcStatDisplay.Tests`: orientation step and size-swap tests.
- `README.md`: menu table gains the new item.
- No change to the sensor service, the saved settings file or the installer.
