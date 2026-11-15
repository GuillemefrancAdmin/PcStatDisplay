# Design

## Context

The menu is built in code in `MainWindow.BuildMenu()`; failures are shown with `ShowNotice()` (10 s action notice on the panel) and written with `Log`. Monitors come from `MonitorPlacement.Monitors()` with their GDI device name (`\\.\DISPLAY2`), which is also what the Windows display-settings API takes. `PanelLayout.MonitorUnder()` finds the monitor showing most of the panel. The panel already re-places itself on `SystemEvents.DisplaySettingsChanged` (`ApplyLayout`), and a saved monitor is matched by device name first, so it survives the monitor's size swapping from 1280×400 to 400×1280.

## Goals / Non-Goals

**Goals:**
- Change one monitor's orientation the way Windows Settings does, saved by Windows, as a normal user.
- Keep the direction logic ("right" = clockwise) in a pure, unit-tested function.

**Non-Goals:**
- Rotating the panel's own picture: the panel still draws 1280×400; on a monitor left in portrait it is cut off, as it is today on any monitor that isn't 1280×400.
- 180° in one step, or choosing an absolute orientation (landscape/portrait) — two clicks give 180°.
- A "Keep these changes?" revert countdown.
- Rotating a monitor other than the one showing the panel.

## Decisions

### Which monitor
The monitor under the panel (`PanelLayout.MonitorUnder` at the window's current position); if the panel is on none (off screen), the submenu items are disabled. Resolved when the item is clicked, not when the menu was built, so a panel moved since still rotates the right screen.

### Windows API: `EnumDisplaySettingsEx` + `ChangeDisplaySettingsEx`
New static class `Hosting/ScreenRotation`:
1. `EnumDisplaySettingsEx(device, ENUM_CURRENT_SETTINGS, ref DEVMODE)` reads `dmDisplayOrientation`, `dmPelsWidth`, `dmPelsHeight`.
2. Sets the new orientation, swaps width and height (every 90° step does), sets `dmFields = DM_DISPLAYORIENTATION | DM_PELSWIDTH | DM_PELSHEIGHT`.
3. `ChangeDisplaySettingsEx(device, ref dm, 0, CDS_UPDATEREGISTRY, 0)`: applies it now and saves it for this user, so it survives reboots. No `CDS_GLOBAL` (that writes for all users and needs administrator rights).
4. Returns `null` on `DISP_CHANGE_SUCCESSFUL`, otherwise a message per code: `BADMODE` "the graphics driver doesn't support this orientation", `RESTART` "Windows needs a restart to apply it", `NOTUPDATED` "the setting couldn't be saved", others "Windows refused the change (code N)". `MainWindow` logs and shows it with `ShowNotice`.

Alternative: the newer `SetDisplayConfig` API (rotation in `DISPLAYCONFIG_PATH_TARGET_INFO`) — more code (full path/mode arrays), no benefit for one monitor. `ChangeDisplaySettingsEx` is the documented way to rotate one display and is what most rotation tools use.

### Direction mapping as a pure function
`ScreenRotation.Next(int orientation, bool clockwise)` over the `DMDO_*` values 0–3. Windows' `DMDO_90` turns the picture counter-clockwise on most drivers (it is "Portrait", the Ctrl+Alt+← orientation), so clockwise = `(o + 3) % 4` and counter-clockwise = `(o + 1) % 4`. This is checked on the real monitor in the tasks; if the driver turns the other way, only this function flips.

### Driver check without changing the screen
`ChangeDisplaySettingsEx` with `CDS_TEST` asks the driver whether a mode is accepted without applying it. `ScreenRotation.Test(device, clockwise)` uses it, so an automated test can check every monitor on this PC accepts both rotations without turning anyone's screens.

### Menu
"Rotate screen" submenu after "Identify monitors", with "90° right" and "90° left"; its `IsEnabled` is refreshed in the menu's `Opened` handler (false only when the panel is on no monitor). Not tied to the lock. After a successful change nothing else is needed: `DisplaySettingsChanged` triggers `ApplyLayout`. Logged: `Rotated \\.\DISPLAY2 to 90° (1280×400 → 400×1280).`

## Risks / Trade-offs

- [Some drivers (e.g. basic display adapter, some DisplayLink/USB screens) don't support rotation] → `BADMODE` is reported on the panel and nothing changes.
- [Rotating the primary monitor turns the user's whole desktop] → intended: it rotates the monitor the panel is on, and the opposite item undoes it from the same menu.
- [Direction differs between drivers] → mapping isolated in `Next()` and verified on the target hardware.
- [The panel ends up 1280×400 on a 400×1280 screen] → shown cut off, as for any non-1280×400 monitor; the user rotates again. Rotating the panel's own picture is a possible later change.
