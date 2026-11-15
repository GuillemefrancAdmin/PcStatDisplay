# Proposal

## Why

The panel currently reads the hardware itself, so the whole WPF app must run as administrator. It starts through a UAC prompt or an elevated logon task, and a panel restart also restarts the sensor driver. That is the pattern the user wants to avoid: a single elevated user-session process taking the role of the old "AIDA64 Peak Helper" PowerShell loop. Moving hardware access into a Windows service gives one long-lived, system-managed sensor source that starts at boot. The panel becomes an ordinary, non-elevated app that only displays what the service sends.

## What Changes

- New Windows service **PcStatDisplay Sensor Service**: a .NET worker hosted as a service that runs as LocalSystem, starts automatically at boot and restarts on failure. It owns LibreHardwareMonitor, the ASUS EC reader, the `sensors.json` mapping, drive stats and network-adapter selection. Once per second it builds the same `PanelSnapshot` the panel uses today.
- The service publishes each snapshot over a local named pipe to any number of panel clients. The pipe accepts only local connections, and clients can only read; they never send commands that touch hardware.
- **BREAKING:** the panel no longer requires administrator rights. Its manifest changes from `requireAdministrator` to `asInvoker`, and it stops opening LibreHardwareMonitor. It connects to the pipe, reconnects automatically, and shows a "Sensor service not running" notice with "--" tiles while there is no connection.
- **BREAKING:** the panel starts at logon as a normal user process (per-user Run entry), not from the elevated "PcStatDisplay" scheduled task. The install script removes that task.
- `--dump` moves to the service executable, which is run from an elevated console. `sensors.json` lives next to the service executable; after editing it, restart the service.
- Unchanged in the panel: peak tracking, LM Studio polling, the clock and uptime, layout, F12 overlay and dragging.
- New scripts `scripts/install-service.ps1` and `scripts/uninstall-service.ps1`. The publish layout gains separate `publish\Service\` and `publish\Panel\` folders.

## Capabilities

### New Capabilities

- `sensor-service`: the background Windows service that reads the hardware and delivers sensor snapshots to local panel clients. It covers lifecycle (boot start, recovery), the local IPC contract, access restrictions and service logging.

### Modified Capabilities

- `display-hosting`: drops the requirement that the panel run as administrator. The elevated scheduled-task autostart becomes a non-elevated per-user logon start.
- `hardware-sensors`: periodic refresh is performed by the service and delivered to the panel. The elevated-execution check becomes a service-connection status. `--dump` and `sensors.json` belong to the service.

## Impact

- **Code:**
  - New projects `src/PcStatDisplay.Service` (worker plus Windows service hosting) and `src/PcStatDisplay.Core` (shared snapshot models and the pipe protocol).
  - `SensorService`, `SensorMap`, `SensorDump`, `AsusEc`, `NetworkSelector` and `DriveStats` move from the panel to the service.
  - The panel gains a pipe client that replaces `SensorService` in `PanelRuntime`.
- **Dependencies:** `Microsoft.Extensions.Hosting.WindowsServices`. `LibreHardwareMonitorLib` moves to the service project only.
- **System:**
  - A new service is registered.
  - The PawnIO driver and LibreHardwareMonitor now run in session 0 as LocalSystem.
  - The existing elevated "PcStatDisplay" logon task is removed and replaced by an HKCU Run entry.
  - The AIDA64 tasks are untouched.
- **Docs:** README sections on install, `--dump`, `sensors.json` and the admin requirement.
- **Tests:** existing sensor tests move with their code. New tests cover the pipe protocol and the client's reconnect and stale-data handling.
