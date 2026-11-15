# Design

## Context

- `PanelLayout.Resolve(settings, monitors)` returns only a top-left corner (`LayoutResult(X, Y, Source, Warning)`); the size is the constant `MonitorPlacement.PanelWidth/PanelHeight` (1280×400), used by `PlaceAt`, `KeepPanelSize`, `MonitorUnder` and `IsVisibleOn`.
- `MainWindow.xaml` already wraps `PanelView` (fixed 1280×400 logical) in a `Viewbox Stretch="Uniform"`, so any window size scales the picture; the window background is `Bg`, the panel's own background colour.
- `MainWindow` re-applies the layout on `DisplaySettingsChanged` and on `DpiChanged` (unless dragging, where it calls `KeepPanelSize`). After a drag it saves the drop position and the monitor under it, without re-applying the layout.
- `PanelSettings` is a JSON record (`JsonSerializerDefaults.Web`); a property missing from an older file takes its default.

## Goals / Non-Goals

**Goals:**
- One pure function decides the panel's size and turn for a monitor, unit-tested like the rest of `PanelLayout`.
- Old settings files keep working; nothing changes on a 1280×400 monitor.

**Non-Goals:**
- Stretching or re-flowing the panel's layout to another aspect ratio (it is only scaled and turned).
- Scaling the fallback placement on the primary monitor.
- 180° turns of the picture (use Windows' orientation for upside-down mounting).

## Decisions

### Fit rule in `PanelLayout`
`PanelLayout.Fit(MonitorRect m, bool turnLeft) → PanelFit(int Width, int Height, PanelTurn Turn)` with `PanelTurn { None, Clockwise, CounterClockwise }`:
- Landscape or square (`m.Width >= m.Height`): no turn; scale `s = min(W/1280, H/400)`; size = `(round(1280·s), round(400·s))`.
- Portrait: turn (clockwise unless `turnLeft`); `s = min(W/400, H/1280)`; size = `(round(400·s), round(1280·s))`.
- Rounded sizes are clamped to the monitor so a rounding pixel never spills onto the next screen.

`LayoutResult` gains `Width`, `Height`, `Turn`. Each branch of `Resolve` fits to its monitor: the drop monitor for a dragged position (the saved monitor, or the monitor under the point when that one is gone), the assigned monitor, or the automatic target. The automatic fallback (no 1280×400 or 400×1280 monitor) returns 1280×400, `None`, as today. `Target()` looks for 1280×400, then 400×1280, then the primary monitor.

`MonitorUnder` and `IsVisibleOn` take the panel's size instead of the constants.

### Turning the picture
`PanelView` gets a `LayoutTransform` of `RotateTransform(90)` (clockwise in WPF) or `RotateTransform(-90)`, or none. A layout transform (not a render transform) makes the Viewbox see a 400×1280 child and scale it to the window. Set in `MainWindow.ApplyLayout` from `LayoutResult.Turn`. The F12 reference overlay is inside `PanelView`, so it turns too. `--render` (PanelRenderer) doesn't use the window and is unchanged.

Alternative: a separate portrait layout of the tiles — rejected, it would mean a second panel design; the request is "try to fit".

### Window sizing
`MonitorPlacement.PlaceAt(hwnd, x, y, width, height, topmost)` and `KeepPanelSize(hwnd, width, height)` take the size. `MainWindow` keeps the last applied size in a field; during a drag a DPI change restores that size, so the panel keeps its size while dragged.

### Drop
After `DragMove`, the monitor under the panel (with its current size) is saved with the position as today, then `ApplyLayout()` runs: the panel keeps the drop point as its top-left corner and takes the drop monitor's fit. Double-click is unchanged (clears the position, applies the layout).

### Turn direction setting
`PanelSettings` gains `bool PortraitTurnLeft = false`, saved like the lock. Menu check item "Turn panel left on portrait screens" after "Rotate screen", handled like "Lock position" (Checked/Unchecked, synced in `Opened`); on change: save, then `ApplyLayout()`. Not tied to the lock.

### Monitor changes
Nothing new: `DisplaySettingsChanged → ApplyLayout()` re-resolves, so a rotated or re-sized monitor re-fits the panel (including after "Rotate screen").

## Risks / Trade-offs

- [A large assigned monitor gets a large panel (e.g. 3840×1200 on 4K) covering the top of that screen] → that is what assigning means now; "Automatic" or the 1280×400 screen behave as before.
- [Rounding leaves the picture 1 px short of the window] → the window background is the panel background, so the strip is invisible.
- [Clockwise default is wrong for the user's mounting] → the check item flips it, saved.
- [Several changes edit the same menu requirement] → archive order: `add-monitor-identify`, `add-display-rotation`, then this one.
