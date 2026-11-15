# Design

## Context

The menu is built in code in `MainWindow.BuildMenu()`. Monitors come from `MonitorPlacement.Monitors()` (EnumDisplayMonitors + GetMonitorInfo), which already gives each monitor's bounds in physical pixels, whether it is primary, and its GDI device name (`\\.\DISPLAY2`). `MonitorPlacement.Numbered()` gives the "Move to monitor" numbering (left to right, then top to bottom). GetMonitorInfo does not give the model name; the app is PerMonitorV2 DPI-aware and places windows with SetWindowPos in physical pixels.

## Goals / Non-Goals

**Goals:**
- Same numbering in the labels as in "Move to monitor", from one shared source.
- Labels readable on both the 1280×400 panel monitor and large monitors, whatever their DPI scale.
- No focus stealing, no input blocking, nothing saved.

**Non-Goals:**
- Making the labels clickable (e.g. "click a label to move the panel there").
- Changing the "Move to monitor" item labels.
- Following monitor changes while the labels are shown: a monitor plugged in during the 10 seconds gets no label until the item is chosen again.

## Decisions

### Model name from the Windows display configuration API
Use `QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS)`, then for each path `DisplayConfigGetDeviceInfo` with `DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME` (gives the GDI name `\\.\DISPLAYn`) and `DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME` (gives `monitorFriendlyDeviceName`, e.g. "DELL U2720Q"). Build a map GDI name → friendly name and match it to `MonitorRect.Device`. Any failure (API error, empty name, no match) falls back to the device name without the `\\.\` prefix and is logged once at debug/info level, never shown as an error.

Alternatives: WMI `WmiMonitorID` (needs WMI, slow, and its instance names don't map cleanly to GDI names); `EnumDisplayDevices` with the monitor's device name (often returns only "Generic PnP Monitor"). The display configuration API is what Windows Settings uses and returns the EDID name.

Lives in `MonitorPlacement` as `FriendlyNames()` returning `IReadOnlyDictionary<string, string>`, next to the other user32 imports.

### Label text as a pure function
`MonitorPlacement.IdentifyText(int number, MonitorRect m, string? friendlyName)` returns e.g. "2 · DELL U2720Q · 2560×1440" (the number shown large, the rest below it in the overlay). A helper `DisplayName(MonitorRect m, string? friendlyName)` does the fallback (`\\.\DISPLAY3` → "DISPLAY3"). Both are unit-tested like the existing `Label()`.

### One overlay window per monitor
A small code-only WPF window class `IdentifyOverlay` (in `Hosting/`): `WindowStyle=None`, `AllowsTransparency=True`, transparent background with a rounded card in the panel's `Card`/`CardEdge`/`Text` brushes and `UiFont`, `Topmost=True`, `ShowActivated=False`, `ShowInTaskbar=False`. Content is inside a `Viewbox` so the card scales to the window.

After `SourceInitialized`, set extended styles `WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TRANSPARENT` (click-through, no Alt-Tab entry, no activation), then place it with SetWindowPos in physical pixels: centred on the monitor, size = min(560, 60 % of monitor width) × min(240, 60 % of monitor height). On the 1280×400 monitor that gives 560×240, so it fits. Using physical pixels with a Viewbox avoids DPI arithmetic, as the panel window already does.

Alternative: one full-screen transparent window per monitor — rejected, a full-screen layered topmost window costs more and can trigger full-screen detection in games/apps.

### A coordinator owns the overlays and the 10 s timer
`MonitorIdentifier` (in `Hosting/`) has `Show()`: closes any overlays still open, enumerates `Monitors()` + `Numbered()` + `FriendlyNames()`, opens one `IdentifyOverlay` per monitor, and (re)starts a 10 s `DispatcherTimer` that closes them. Calling `Show()` again therefore restarts the timer with a single set of labels. The duration is a constant `IdentifyDuration = 10 s`.

`MainWindow` owns one `MonitorIdentifier`, adds the "Identify monitors" menu item after "Move to monitor" (always enabled, unaffected by the lock), and closes the overlays in its `Closed` handler so "Close panel"/"Restart panel" never leave labels behind.

## Risks / Trade-offs

- [Display configuration API fails on some drivers / remote sessions] → fallback to the device name; the feature still works.
- [WS_EX_TRANSPARENT ignored without WS_EX_LAYERED] → `AllowsTransparency=True` makes WPF create a layered window, so the flag is honoured; verified manually by clicking through a label.
- [A full-screen exclusive game hides the overlay] → acceptable; the user picks the item from the desktop.
- [Topmost panel (`--topmost`) on the same monitor] → the overlay is shown after the panel and is also topmost, so it ends up above it.
