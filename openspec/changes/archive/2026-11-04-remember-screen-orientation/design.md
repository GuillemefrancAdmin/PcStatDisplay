# Design

## Context

- `ScreenRotation.Rotate(device, clockwise, out description)` turns a monitor by 90° with `ChangeDisplaySettingsEx(..., CDS_UPDATEREGISTRY)`; it reads the current mode with `EnumDisplaySettingsEx`, whose `dmDisplayOrientation` gives the current orientation (DMDO 0–3).
- `MonitorPlacement.FriendlyNames()` already walks the active display paths with `QueryDisplayConfig` and calls `DisplayConfigGetDeviceInfo(GET_TARGET_NAME)`, whose result also holds `monitorDevicePath` (e.g. `\\?\DISPLAY#GSM5B7F#5&1a2b&0&UID4353#{e6f07b5f-…}`): stable for a monitor on a given port across reboots, unlike `\\.\DISPLAYn`.
- `PanelSettings` is a JSON record saved atomically on every change; missing properties load as defaults. `MainWindow` applies the layout in `SourceInitialized` and again on `DisplaySettingsChanged`.

## Goals / Non-Goals

**Goals:**
- Re-apply a lost orientation at start without ever touching the wrong monitor.
- Follow deliberate orientation changes instead of fighting them.
- Keep the decision logic pure and unit-tested.

**Non-Goals:**
- Watching for Windows losing the orientation while the panel runs (it only happens at boot/driver reload in practice; the next panel start fixes it).
- Remembering resolution, refresh rate or position of monitors — only orientation.
- A menu item to forget a saved orientation (deleting `panel-settings.json` resets everything).

## Decisions

### Monitor identity: the monitor device path
`MonitorPlacement.MonitorInfos()` returns, per GDI device name, `(FriendlyName, DevicePath)` from the same `QueryDisplayConfig` walk; `FriendlyNames()` becomes a thin wrapper over it. Saved entries are matched by `DevicePath` only (case-insensitive). The GDI name is saved alongside for the log, never for matching: re-applying an orientation to whatever monitor is now `DISPLAY2` could turn the main screen. If the device path can't be read, nothing is recorded or re-applied for that monitor.

Alternative: EDID manufacturer/product codes — two identical monitors would collide; the device path includes the connector instance.

### Saved data
`PanelSettings` gains `IReadOnlyList<SavedOrientation>? Orientations = null` with `record SavedOrientation(string MonitorPath, string Device, int Orientation)` (DMDO 0–3; `Device` for logs). Lists don't take part in record equality by value, so tests compare the entries.

### Pure plan
`OrientationMemory.Plan(saved, current)` where `current` is the connected monitors as `(MonitorPath, Device, Orientation)`:
- `Apply`: saved entries whose monitor is connected with a different orientation;
- `Missing`: saved entries whose monitor isn't connected (logged, kept);
and `OrientationMemory.Record(saved, monitorPath, device, orientation)` returns the list with that monitor's entry added or replaced. Both unit-tested.

### When things happen (MainWindow)
1. **Start** (`SourceInitialized`, before the first `ApplyLayout`): plan; for each `Apply`, `ScreenRotation.SetOrientation(device, orientation, out description)` — an absolute version of `Rotate` that swaps width/height when the parity changes — then log `Restored \\.\DISPLAY2 to 270° (400×1280 → 1280×400).`; failures are logged and shown with `ShowNotice`. `Missing` entries are logged once.
2. **After the layout is applied at start**: if the panel's monitor has no entry, record its current orientation.
3. **"Rotate screen"** success: record the monitor's new orientation.
4. **`DisplaySettingsChanged`**: for each remembered connected monitor whose orientation now differs from the saved one, record the new value (a deliberate change made while the panel runs). Runs before `ApplyLayout` in the same handler.

Re-applying at start fires `DisplaySettingsChanged`; step 4 then sees the saved value already in place and records nothing new.

### ScreenRotation additions
`Current(device) → int?` (DMDO from `EnumDisplaySettingsEx`, null on failure) and `SetOrientation(device, orientation, out description)`; `Rotate` becomes `SetOrientation(device, Next(current, clockwise), …)`, keeping its behaviour and tests.

## Risks / Trade-offs

- [A monitor unplugged and replugged while the panel runs comes back at 0° and step 4 records 0°] → the user rotates it again once; rare, and safer than fighting every runtime change.
- [Windows lost the orientation before this version first ran] → step 2 records the lost value; the user rotates once with "Rotate screen" and it is remembered from then on.
- [Device path changes when the monitor moves to another port or GPU] → treated as a new monitor: the old entry is kept (harmless), the new one is recorded on first run.
- [Rotating at start costs a mode change (screen flickers once)] → only when Windows actually lost the orientation.
