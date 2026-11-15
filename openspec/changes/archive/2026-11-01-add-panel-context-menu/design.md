# Design

## Context

- The panel is a borderless WPF tool window. There is no taskbar or Alt-Tab entry.
- `MainWindow` handles input today:
  - Left drag calls `DragMove` and sets `_userMoved`.
  - Double-click clears `_userMoved` and calls `Place()`.
  - DPI and display changes re-place the window unless `_userMoved` is set.
- Nothing is saved. Every start goes through `MonitorPlacement.Place`: the 1280×400 monitor, or else the primary
  monitor's origin.
- `MonitorPlacement.Monitors()` returns bounds only, through `GetMonitorInfo` with `MONITORINFO`. It returns no device
  name.
- The panel runs unelevated (asInvoker) and logs to `%LocalAppData%\PcStatDisplay\panel.log`.
- `PcStatDisplaySensors` is created by `install-service.ps1` with the default service security descriptor:
  ```
  D:(A;;CCLCSWRPWPDTLOCRRC;;;SY)(A;;CCDCLCSWRPWPDTLOCRSDRCWDWO;;;BA)(A;;CCLCSWLOCRRC;;;IU)(A;;CCLCSWLOCRRC;;;SU)
  ```
  Interactive users can query the service but not start or stop it.
- The panel already reconnects by itself when the service goes away and comes back (`SensorPipeClient`, `SensorFeed`).
- The panel's theme colours are in `Theme/Colors.xaml` (`CardColor`, `CardEdgeColor`, `TextColor`, `MutedColor`).

## Goals / Non-Goals

**Goals:**
- Build the menu, the lock, monitor assignment, the saved layout, and the panel and service restarts in the panel
  only.
- Make one install-script change: a narrowly scoped service permission.
- Keep today's behaviour exactly when no settings file exists.

**Non-Goals:**
- No settings dialog and no other menu items: no topmost toggle and no opacity.
- No change to the service code or to the pipe protocol.
- No single-instance enforcement for the panel.
- No matching of the monitor numbers in Windows Settings (see Open Questions).

## Decisions

### 1. WPF `ContextMenu` with a panel-themed style

- The window gets a `ContextMenu`, opened on right-button up. A new `Theme/Menu.xaml` dictionary styles `ContextMenu`,
  `MenuItem` and `Separator` with the card and edge colours and the Segoe UI font.
- Menu items, in order:
  - Lock position (checkable)
  - Move to monitor ▸
  - separator
  - Restart panel
  - Restart sensor service
  - separator
  - Close panel
- The "Move to monitor" submenu is rebuilt on `SubmenuOpened`, so it always lists the monitors connected right now.
- *Alternative:* a native `TrackPopupMenu`. It can't be themed to match the dark panel, and it mixes Win32 menus into
  a WPF window. Rejected.

### 2. Monitor identity: device name, with the bounds as a backup

- `Monitors()` switches to `MONITORINFOEX` and also returns `szDevice` (e.g. `\\.\DISPLAY2`).
- A saved monitor is matched by device name first, then by exact bounds. If neither matches, it is ignored and logged
  as not found.
- Menu labels number the monitors left to right, then top to bottom. For example: `2: 1280×400 at (2560, 0)`, or
  `1: 2560×1440 (primary)`.
- *Alternative:* the `DisplayConfig` API, which gives the friendly names and numbers that Windows Settings shows. It is
  much more code for a label. It is deferred (see Open Questions).

### 3. Per-user settings file, one source of truth for placement

- The file is `%LocalAppData%\PcStatDisplay\panel-settings.json`, read and written with System.Text.Json:
  ```json
  { "locked": true,
    "monitor": { "device": "\\\\.\\DISPLAY2", "x": 2560, "y": 0, "width": 1280, "height": 400 },
    "position": { "x": 2600, "y": 20 } }
  ```
- Positions are in physical pixels, read with `GetWindowRect` after `DragMove` returns.
- Each change is written straight away to a temp file. The temp file is flushed to disk (`Flush(true)`, past the
  Windows write cache) and then replaces the real one. A panel crash, a PC crash or a power cut therefore leaves either
  the old or the new settings, never half a file or an empty one.
- A new `PanelLayout` class decides where the window goes: the saved position, then the assigned monitor's origin, then
  today's automatic `Target()`.
  - A dragged position is restored relative to the monitor it was dropped on: its offset from that monitor's saved
    top-left corner is applied to the monitor's current corner. Monitors can move in the desktop layout when another
    one comes or goes, for example at a reboot, so the absolute coordinates alone would put the panel on the wrong
    spot or off-screen. If that monitor is gone, the absolute position is used while it is still on screen.
  - `Place()`, double-click, DPI changes and display changes all go through it, which replaces the `_userMoved` flag.
- How the actions change the saved layout:

  | Action | Saved position | Assigned monitor |
  | --- | --- | --- |
  | Drag | Set to where the panel is released | Set to the monitor showing most of the panel |
  | Double-click | Cleared | Unchanged |
  | Choose a monitor in the menu | Cleared | Set to that monitor |
  | Choose "Automatic" | Cleared | Cleared |

- A missing file uses the defaults. A file that can't be read uses the defaults, is logged once, and is overwritten the
  next time anything is saved.
- *Alternative:* the registry under HKCU. A JSON file next to `panel.log` is easier to inspect and reset (delete the
  file), and matches `sensors.json`.

### 4. Lock = no user moves

- `Locked` is checked in the left-button handler: when locked, drag and double-click do nothing.
- When locked, "Move to monitor" is disabled. Its `IsEnabled` is refreshed each time the menu opens, so nothing the
  user does moves a locked panel.
- The lock doesn't change automatic re-placement when the displays change: a locked panel still follows its saved
  monitor or position, falling back while that monitor is missing.

### 5. Restart panel: start the replacement, then shut down

- `Process.Start(Environment.ProcessPath, <original args>)` runs first, then `Application.Current.Shutdown()`.
- The arguments are the panel's own `e.Args`, kept by `App`, so `--topmost` and `--mock` carry over.
- Both instances run for a moment. The service accepts 8 clients, and nothing in the panel is exclusive.
- *Alternative:* a helper process that waits for this one to exit. It is more moving parts, and nothing needs the old
  instance gone first.

### 6. Restart sensor service: `ServiceController` on a background task

- Add the `System.ServiceProcess.ServiceController` package.
- The restart runs on a background task. While it runs, the menu item is disabled:
  1. `Stop()`, then wait up to 20 s for Stopped.
  2. `Start()`, then wait up to 20 s for Running.
- The panel's existing feed shows "Sensor service not running" during the restart, then reconnects.
- Failures are logged and shown in the panel's notice area for 10 s through a new "action notice" on `MainViewModel`.
  While it is showing, it takes priority over the feed notice.
  - Access denied (Win32 error 5) shows: "Service restart denied: re-run install-service.ps1 as admin".
  - A timeout or any other error shows a short "Service restart failed" plus the cause.
  - Messages stay within about 60 characters, the width of the panel's notice line, which ends in "…" if longer.
- *Alternative:* a `MessageBox`. It blocks, sits badly on a borderless dashboard, and may open on the wrong monitor.
  Rejected.
- *Alternative:* P/Invoke through `ControlService`/`StartService`, as `SensorPipeClient` already does for its query. The
  package is Microsoft's, small, and handles waiting for states and dependent services.

### 7. Service permission: one ACE for the installed-for user

- After `New-Service`, `install-service.ps1` reads the descriptor with `sc.exe sdshow`, inserts
  `(A;;CCLCSWRPWPLOCRRC;;;<user SID>)` into the DACL (before any `S:` part), and writes it back with `sc.exe sdset`.
  - The new ACE has the rights the built-in Interactive Users ACE already has, plus RP (start) and WP (stop).
  - It deliberately does **not** include DC (change config), SD (delete), WD/WO (rewrite the descriptor or take
    ownership) or DT (pause). Any of those would let a standard user run their own program as LocalSystem.
- The user is the console session's user from `(Get-CimInstance Win32_ComputerSystem).UserName`, translated to a
  SID. It can be overridden with `-User DOMAIN\name`.
  - If there is no console user, for example over RDP, it falls back to the identity running the script, with a
    warning.
- Re-running the script recreates the service, so the ACE is never duplicated.
- *Alternative:* a UAC prompt on every restart. The user chose no prompt.
- *Alternative:* granting Interactive Users. That would let any user who logs on stop the service. Rejected.

## Risks / Trade-offs

- [Display device names can change after a driver update or GPU reset] → The match falls back to exact bounds, then
  to automatic placement, and the log says so. Assigning the monitor again fixes it.
- [Two panels write `panel.log` during a restart] → `Log` already ignores I/O failures. A lost line during the overlap
  is acceptable.
- [The ACE is tied to one SID: another Windows user on this PC gets "can't restart"] → This is intended (see the spec).
  The README explains running the script with `-User`.
- [An older install has no ACE] → The access-denied notice tells the user to re-run the install script. Task 3.3
  verifies it.
- [A standard user can now stop the sensor service] → It only stops monitoring for that user's own panel. They can't
  reconfigure the service or take it over, and the spec scenario checks that.

## Migration Plan

1. Publish both projects, then run `scripts\install-service.ps1` once, elevated. It keeps `sensors.json` and adds the
   ACE.
2. Restart the panel. With no settings file, it behaves as before.
3. Rollback: re-run the previous `install-service.ps1`, or `sc.exe sdset` the default descriptor shown under Context,
   and delete `panel-settings.json`.

## Open Questions

- Should the menu use Windows' own display numbers and names, through `DisplayConfig`, instead of left-to-right
  numbering? This only changes labels, not behaviour or tasks.
