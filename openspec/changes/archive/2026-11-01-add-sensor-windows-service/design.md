# Design

## Context

The panel (`src/PcStatDisplay`, WPF on net10.0-windows) does all of its work in one elevated process today:

- `PanelRuntime` starts `SensorService`, which owns the LibreHardwareMonitor `Computer`, polls it every 1 s on a background loop and raises `PanelSnapshot` records.
- `PeakTracker` folds each snapshot into peaks, and `MainViewModel.ApplySnapshot` renders it.
- The panel itself also handles `LmStudioClient`, the clock and uptime (`Environment.TickCount64`).
- `SensorMap` loads `sensors.json`. It also carries two options: `network.adapter`, used by the sensor side, and `window.topmost`, used by the window.
- `AsusEc`, `DriveStats`, `NetworkSelector` and `SensorDump` (`--dump`) are pure sensor-side code.
- `Log` appends to `PcStatDisplay.log` next to the exe, with no size limit.

The manifest is `requireAdministrator`. The "PcStatDisplay" scheduled task starts `publish\PcStatDisplay.exe` with highest privileges. Elevation is needed because LibreHardwareMonitor talks to the PawnIO driver (CPU MSRs, Nuvoton SuperIO, ASUS EC). See proposal.md for why this moves to a service. The specs under `specs/` define the required behavior.

## Goals / Non-Goals

**Goals:**

- The sensor-reading code moves almost unchanged. The snapshot record stays the single contract between the two sides.
- The panel builds and runs with no reference to LibreHardwareMonitor and no elevation.
- The project still runs as plain `dotnet build` and `dotnet test`. The service can also run as a console app for debugging.

**Non-Goals:**

- Remote viewing or any network listener. The channel is local only.
- Control commands from the panel to the service (fan control, remapping at runtime, reload). The channel is one-way.
- Moving peak tracking or LM Studio polling into the service. Peaks keep their "since the panel started" meaning, so the peak-tracking spec doesn't change.
- An installer package (MSI/MSIX). PowerShell install scripts are enough for one PC.

## Decisions

### 1. Three projects: Core, Service, Panel

- **`src/PcStatDisplay.Core`** (class library, net10.0-windows) holds `PanelSnapshot`, `GpuReading`, `DriveReading`, the protocol envelope and its `System.Text.Json` source-generated context, and the pipe name and version constants.
- **`src/PcStatDisplay.Service`** (worker, net10.0-windows, references Core and LibreHardwareMonitorLib 0.9.6) receives `SensorService`, `SensorMap`, `SensorDump`, `AsusEc`, `NetworkSelector`, `DriveStats` and `sensors.json`.
- **`src/PcStatDisplay`** (panel) references Core only.
- Tests split along the same lines: sensor tests reference the Service project, and UI and protocol tests reference the panel and Core.
- *Alternative:* one exe with a `--service` switch. Rejected because the panel would still carry LibreHardwareMonitor and the PawnIO loader, and one binary would need both manifests.

### 2. Hosting: Generic Host with `UseWindowsService`

- `Program.Main` handles `--dump` first: it runs the existing `SensorDump` and returns, without building a host.
- Otherwise it builds a host with `AddWindowsService(o => o.ServiceName = "PcStatDisplaySensors")` and one `BackgroundService` that owns `SensorService` and the pipe publisher.
- When it is not started by the Service Control Manager, the same exe runs as a console app (Ctrl+C to stop). That is the dev and debug mode, and it needs an elevated console.
- *Alternative:* `ServiceBase` by hand. Rejected because the Generic Host gives SCM integration, logging and graceful stop for free.

### 3. Transport: named pipe `\\.\pipe\PcStatDisplay.Sensors`, newline-delimited JSON, server-to-client only

- The service keeps up to 8 server instances listening.
- On connect it immediately writes the latest envelope, then each new one as it is produced.
- Envelope: `{"v":1,"seq":<n>,"at":"<UTC ISO time>","snapshot":{…PanelSnapshot…}}` followed by `\n`.
- `v` is the protocol version (spec: Versioned snapshot format). `seq` lets the client detect a stall.
- Serialization uses the source-generated context in Core, so both sides share the exact shape.
- A client whose write blocks for more than 2 s (a hung panel) is dropped, so one slow client can't stall the others or the poll loop.
- Each client has a bounded queue of 1 entry: the latest envelope wins.
- *Alternatives:*
  - Loopback HTTP or WebSocket. Rejected: it opens a TCP port and needs an ACL; a pipe is local by construction.
  - A memory-mapped file, as AIDA64 does. Rejected: no connect/disconnect signal, it needs a separate stale-data flag, and the ACL is harder to get right.
  - gRPC. Rejected as too heavy for one message type.

### 4. Pipe security

- The pipe is created with `NamedPipeServerStreamAcl.Create`, direction `Out`, and this DACL:
  - SYSTEM and Administrators: full control.
  - Authenticated Users: read and synchronize only, which is enough to connect for reading but not to create a server instance.
  - NETWORK (S-1-5-2): explicit deny.
- With the deny entry and the server's reject-remote-clients behaviour, remote connections fail (spec: Local read-only access).
- Server direction `Out` means the service never reads anything a client sends.
- Against pipe-name squatting, where another process creates the pipe first:
  - The service creates its first instance at startup with `FirstPipeInstance` and logs an error if the name is already taken.
  - The client calls `GetNamedPipeServerProcessId` after connecting and checks that the PID is the `PcStatDisplaySensors` service's PID (`QueryServiceStatusEx`). If not, it disconnects and reports "Sensor service not running".

### 5. Panel client

- `SensorPipeClient` runs on a background task:
  - It connects with a 2 s timeout, retrying every 2 s.
  - It reads lines and deserializes envelopes.
  - It raises `SnapshotReceived(PanelSnapshot)` or `StatusChanged(Connected | NotRunning | VersionMismatch)`.
- `PanelRuntime` swaps `SensorService` for this client. The existing `PeakTracker → Dispatcher.InvokeAsync → ApplySnapshot` path stays the same.
- A watchdog on the clock tick applies `PanelSnapshot.Empty` and the notice when the last envelope is more than 3 s old (spec: Stale data).
- The panel shows these notices in the existing `Notice` slot, which replaces the old "Not running as administrator" text:
  - "Sensor service not running"
  - "Panel and sensor service versions don't match"
- `Elevation.cs` and the panel's elevation notice are deleted.

### 6. Configuration split

- `sensors.json` (the tile map and `network.adapter`) lives next to the service exe and is read at service start (spec: Editable sensor mapping).
- `window.topmost` is a panel concern, so it becomes a panel command-line switch, `--topmost`, used in the autostart entry. `SensorMap` logs `window.topmost` as an ignored option (not an error), so old files still load.
- *Alternative:* a separate `panel.json`. Rejected because one switch doesn't justify a file.

### 7. Install locations and autostart

- `scripts/install-service.ps1` (elevated):
  1. Stops and removes any existing `PcStatDisplaySensors` service.
  2. Copies `publish\Service\*` to `C:\Program Files\PcStatDisplay\Service\` and `publish\Panel\*` to `C:\Program Files\PcStatDisplay\Panel\`. If a `sensors.json` is already installed, it keeps it.
  3. Registers the service with `New-Service`: Automatic start, LocalSystem, a description. It adds `sc.exe failure … actions= restart/5000/restart/5000/restart/60000 reset= 86400` (spec: Failure recovery) and starts the service.
  4. Removes the old elevated "PcStatDisplay" scheduled task, if present.
  5. Sets `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\PcStatDisplay` to `"C:\Program Files\PcStatDisplay\Panel\PcStatDisplay.exe"`.
- Why Program Files: a LocalSystem service whose binary sits in a user-writable folder (`D:\Github\…\publish`) lets any process running as the user replace it and gain SYSTEM. Program Files is writable only by admins.
- `scripts/uninstall-service.ps1` reverses all of this, with an option to keep `sensors.json`.
- *Alternative:* keep a scheduled task for the panel. Rejected because the Run key is the standard non-elevated logon start, and the 15 s delay is no longer needed: the panel just shows the notice until the service is up.

### 8. Logging

- `Log` gets a configurable path and size-based rotation: at 1 MB, rename to `.1` and start a new file, so total size stays at most about 2 MB per log (spec: Service logging).
- The service logs to `%ProgramData%\PcStatDisplay\service.log`. The folder is created by the service with the inherited ProgramData ACL, which lets users read.
- The panel logs to `%LocalAppData%\PcStatDisplay\panel.log`, because Program Files isn't writable for the user.

### 9. `--dump` alongside the running service

- `--dump` opens its own LibreHardwareMonitor `Computer`. LibreHardwareMonitor serializes ISA bus, PCI and EC access across processes with global mutexes, and PawnIO allows several handles. So a dump while the service runs is safe; it's the same situation as AIDA64 and LibreHardwareMonitor running side by side today.
- The dump writes `sensors-dump.txt` next to the exe in Program Files (the console is elevated) and to stdout. A normal console process needs no `AttachConsole` trick.

## Risks / Trade-offs

- [Session 0 differences: LibreHardwareMonitor or PawnIO might behave differently as LocalSystem, for example NVAPI GPU readings in a service session] → The first implementation task runs the service in console mode as admin and then as a service, and compares a dump of both against today's values. NVAPI and D3D GPU counters are known to work from services, but the D3D "Dedicated Memory Used" counter must be checked explicitly.
- [Pipe-name squatting by a user-level process] → Use `FirstPipeInstance` on the service side and check the server PID against the service on the client side (Decision 4).
- [Breaking install change: the old task, exe path and `sensors.json` location all move] → The install script migrates: it copies the existing `publish\sensors.json` if Program Files has none, removes the task and sets the Run key. The uninstall script restores nothing automatically; the README documents how to roll back.
- [Two processes to keep in step] → The protocol version is checked on every envelope (spec: Versioned snapshot format), and the install script always deploys both together.
- [Service holds PawnIO and LibreHardwareMonitor open permanently, even with no panel connected] → This costs about 1 s of polling per second with small CPU use (measured under 1 % in the panel today). Acceptable, and it keeps the first snapshot immediate.
- [The CPU OPT fan and the ASUS EC are read alongside AIDA64's own EC access] → Unchanged from today. Both tools use the EC bus mutex.

## Migration Plan

1. Publish both projects, then run `scripts/install-service.ps1` from an elevated PowerShell. It installs the service and panel, starts the service, removes the old task and sets the Run key.
2. Start the panel from the Run-key path, or log off and on, and check live values with no UAC prompt.
3. Rollback: the project has no git history, so before migrating, copy the current `publish\` folder and `scripts\install-task.ps1` to `legacy\`. To roll back, run `scripts/uninstall-service.ps1`, then run `legacy\install-task.ps1 -ExePath legacy\publish\PcStatDisplay.exe` elevated. `install-task.ps1` is deleted from `scripts\` in this change.
