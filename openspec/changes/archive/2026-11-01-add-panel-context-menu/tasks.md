# Tasks

## 1. Monitors and saved layout

- [x] 1.1 Switch `MonitorPlacement.Monitors()` to `MONITORINFOEX` so it returns each monitor's device name. Add the menu label (left-to-right, then top-to-bottom numbering: `2: 1280Ã—400 at (2560, 0)`, `1: 2560Ã—1440 (primary)`). Verify with a unit test of the numbering and labels, and a test that `Monitors()` on this PC returns `\\.\DISPLAYâ€¦` names
- [x] 1.2 Add `PanelSettings` (locked, monitor {device, bounds}, position) for `%LocalAppData%\PcStatDisplay\panel-settings.json`, saved through a temp file that replaces the real one. Verify with tests: round-trip; a missing file gives defaults with no log line; a corrupt file gives defaults with one log line; a save over a corrupt file succeeds
- [x] 1.3 Add `PanelLayout`, which picks where the window goes: the saved position if it is on a connected monitor, then the assigned monitor (matched by device name, then exact bounds), then automatic `Target()`. Verify with tests over fake monitor lists: precedence, device renamed but same bounds, saved monitor gone (logged), position off every monitor, and no settings (same result as today)
- [x] 1.4 Route `MainWindow` through `PanelLayout`, replacing `_userMoved`:
  - startup, DPI changes and display changes use the layout;
  - releasing a drag saves the physical position (`GetWindowRect`);
  - double-click clears the saved position.

  Verify by hand: drag the panel, restart it, and check it reopens at the dragged spot. Then double-click it, restart it, and check it is back at the automatic placement

- [x] 1.5 Make the settings save survive a PC crash or power cut: flush the temp file to disk (`Flush(true)`) before it replaces the real one. Verify with a test that a save leaves no `.tmp` file and the content round-trips, and by reading the code path: write → flush to disk → move

- [x] 1.6 Save a dragged position together with the monitor showing most of the panel, and restore it relative to that monitor's current top-left corner. Fall back to the absolute position while it is still on screen, then the monitor's origin, then automatic. Verify with tests: a monitor moved in the layout (DISPLAY1 from -1920 to 0 keeps the same offset), a monitor gone but the position still on screen, and the choice of monitor under a straddling panel; then by hand with the saved layout

## 2. Right-click menu

- [x] 2.1 Add `Theme/Menu.xaml` (ContextMenu, MenuItem and Separator in the card, edge and text colours) and the window's `ContextMenu` with the five items and separators from design Decision 1. Verify by hand: a right-click on any tile opens the themed menu at the pointer while the values keep updating, and Esc or a click elsewhere closes it with no effect
- [x] 2.2 Implement "Lock position" as a check item saved in `PanelSettings`, gating drag and double-click. Verify by hand: when locked, a drag and a double-click do nothing; after a panel restart it is still locked; when unlocked, dragging works again
- [x] 2.3 Implement the "Move to monitor" submenu, rebuilt on open: every monitor plus "Automatic", with the current choice checked. Choosing a monitor assigns it, clears the saved position and places the panel at the monitor's origin. Verify by hand on each connected monitor and "Automatic", including the check marks and that the choice survives a panel restart
- [x] 2.4 Implement "Restart panel": start `Environment.ProcessPath` with the original arguments (kept by `App`), then shut down. Verify: start with `--topmost`, choose Restart panel, and check that `panel.log` shows a new `Starting (args: --topmost)`, the old PID is gone, and the new panel is at the saved layout
- [x] 2.5 Implement "Close panel". Verify that the panel process exits and `Get-Service PcStatDisplaySensors` is still Running

- [x] 2.6 Disable "Move to monitor" while "Lock position" is checked, refreshed each time the menu opens. Verify by hand: when locked, the item shows disabled and its submenu doesn't open; when unlocked, it works again

## 3. Restarting the sensor service from the panel

- [x] 3.1 Add the `System.ServiceProcess.ServiceController` package and a service restarter: stop, wait up to 20 s for Stopped, start, wait up to 20 s for Running, on a background task, with errors mapped to a short message (access denied gets the "re-run install-service.ps1 as admin" text). Verify with unit tests of the error mapping and of the timeout path through an injectable service-control seam
- [x] 3.2 Add the action notice to `MainViewModel`: shown for 10 s, taking priority over the feed notice, then the feed notice returns. Verify with a view-model test
- [x] 3.3 Wire "Restart sensor service" (disabled while a restart runs) to the restarter and the action notice. Verify against the currently installed service, which has no user right yet: choosing it shows the access-denied notice, `panel.log` records it, and the service is untouched

## 4. Service permission for the panel user

- [x] 4.1 In `install-service.ps1`, after `New-Service`, insert `(A;;CCLCSWRPWPLOCRRC;;;<SID>)` into the service DACL with `sc.exe sdshow`/`sdset`. The SID is the console user, or the user given with `-User DOMAIN\name`; with no console user it falls back to the identity running the script, with a warning. Verify by running it elevated, then checking that `sc.exe sdshow PcStatDisplaySensors` contains exactly that ACE once, for your SID, and that re-running doesn't duplicate it
- [x] 4.2 Verify from a non-elevated PowerShell:
  - `Restart-Service PcStatDisplaySensors` succeeds with no UAC prompt;
  - `sc.exe config PcStatDisplaySensors start= demand` fails with access denied;
  - `sc.exe delete PcStatDisplaySensors` fails with access denied;
  - the service is unchanged afterwards (Automatic, Running).
- [x] 4.3 Update the README:
  - add a "Right-click menu" section: lock, monitors, both restarts, close;
  - replace the drag and double-click rows;
  - document `panel-settings.json` (delete it to reset the layout);
  - document `-User` for another account.

  Verify that every new command runs as written

## 5. Integration

- [x] 5.1 Publish both projects and re-run `install-service.ps1`. From the installed panel, choose "Restart sensor service". Verify that there is no UAC prompt, the panel shows the not-running notice, live values return within a few seconds without a panel restart, and the service log shows the stop and start
- [ ] 5.2 Assign the panel to a monitor, lock it, then sign out and back in (or reboot). Verify that the panel comes back on that monitor and locked
- [x] 5.3 Edit `panel-settings.json` so the saved monitor's device name and bounds match no monitor, then restart the panel. Verify that it uses the automatic placement and `panel.log` records that the saved monitor was not found

## Workflow follow-up

- Archive the change with `/opsx:archive` once the tasks are verified.
