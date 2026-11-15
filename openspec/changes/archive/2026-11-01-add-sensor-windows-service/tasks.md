# Tasks

## 1. Project split

- [x] 1.1 Create `src/PcStatDisplay.Core` (class library, net10.0-windows) and move `PanelSnapshot`, `GpuReading`, `DriveReading` and `Peaks` into it. Reference it from the panel and tests, and verify that `dotnet build PcStatDisplay.sln` and `dotnet test` still pass
- [x] 1.2 Create `src/PcStatDisplay.Service` (worker, net10.0-windows) with `Microsoft.Extensions.Hosting.WindowsServices` and `LibreHardwareMonitorLib` 0.9.6 (pinned). Move `SensorService`, `SensorMap`, `SensorDump`, `AsusEc`, `NetworkSelector`, `DriveStats` and `sensors.json` into it, and give it a copy of `Log`. Verify that the solution builds and the panel project no longer references LibreHardwareMonitorLib (`dotnet list src/PcStatDisplay package`)
- [x] 1.3 Move the sensor-side tests (SensorMap, AsusEc, NetworkSelector, DriveStats, shipped `sensors.json`) into `tests/PcStatDisplay.Service.Tests`, and verify that both test projects pass with the same total count as before the split

## 2. Snapshot protocol (Core)

- [x] 2.1 Add the envelope record (`v`, `seq`, `at`, `snapshot`), the pipe name and protocol-version constants, and a source-generated `JsonSerializerContext`. Verify with a round-trip test that a fully populated snapshot (all GPU, drive and fan fields) serializes and deserializes to an equal value as one line of NDJSON
- [x] 2.2 Add a line reader that rejects envelopes with an unknown `v` as a distinct "version mismatch" result rather than an error. Verify with tests for v1 OK, v2 mismatch, and malformed JSON → error

## 3. Sensor service

- [x] 3.1 Implement `Program.Main`: `--dump` runs `SensorDump` and returns 0 without building a host; otherwise build the Generic Host with `AddWindowsService` (service name `PcStatDisplaySensors`). Verify that `PcStatDisplay.Service.exe --dump` in an elevated console prints the sensor list to stdout and writes `sensors-dump.txt`, including the ASUS EC section
- [x] 3.2 Implement the `BackgroundService` that runs `SensorService` and hands each snapshot to the publisher. Verify in console mode (elevated, `dotnet run`) that the service log shows startup and the ASUS EC line, and that Ctrl+C stops it cleanly
- [x] 3.3 Implement the pipe publisher: `NamedPipeServerStreamAcl` with the DACL from design Decision 4, `FirstPipeInstance` on the first instance, up to 8 instances, the latest envelope sent on connect, a 1-deep per-client queue, and a client dropped after a 2 s blocked write. Verify with an integration test (in-process server, two clients) that both receive the first envelope within 1 s and increasing `seq`, and that disposing one client leaves the other receiving
- [x] 3.4 Verify the pipe ACL: a test reads the created pipe's security descriptor and asserts Authenticated Users have read only, NETWORK is denied, and only SYSTEM and Administrators can create instances. A test also checks that a second server with the same name fails while the first is alive
- [x] 3.5 Add size-based log rotation (1 MB → `.1`) to `Log` with a configurable path. The service logs to `%ProgramData%\PcStatDisplay\service.log`. Verify with a test that writing 3 MB leaves at most 2 files with a combined size of about 2 MB or less
- [x] 3.6 Session 0 check: install the service temporarily with `sc.exe create` pointing at the build output, start it, and compare its first logged snapshot values (CPU load, Tctl, both GPU temperatures and VRAM used, board temperature, CPU OPT fan, network) with a console-mode run. Verify they agree, especially D3D dedicated VRAM, then delete the temporary service

## 4. Panel as a pipe client

- [x] 4.1 Implement `SensorPipeClient`: connect with a 2 s timeout and retry every 2 s, read envelopes, raise `SnapshotReceived` and `StatusChanged` (Connected / NotRunning / VersionMismatch), and check the server PID against the `PcStatDisplaySensors` service (design Decision 4). Verify with tests against an in-process server: connect, server stop → NotRunning, server restart → reconnects, v2 → VersionMismatch
- [x] 4.2 Replace `SensorService` in `PanelRuntime` with the client, keeping `PeakTracker` and the dispatcher path. Add the 3 s stale-data watchdog on the clock tick and the notices "Sensor service not running" and "Panel and sensor service versions don't match". Verify with a view-model test that a stale snapshot clears tiles to "--" and sets the notice, and that a fresh snapshot clears the notice
- [x] 4.3 Remove `Elevation.cs`, the elevation notice and the `--dump` switch from the panel. Switch its manifest to `asInvoker` and delete `app.asInvoker.manifest` and the `AsInvoker` build property. Verify that double-clicking the built panel exe opens it with no UAC prompt
- [x] 4.4 Replace `window.topmost` with a `--topmost` panel switch; `SensorMap` logs a leftover `window.topmost` key as ignored. Move the panel log to `%LocalAppData%\PcStatDisplay\panel.log` with rotation. Verify with tests for the ignored key and by checking that the panel log appears in LocalAppData
- [x] 4.5 End-to-end check, with the service running in console mode and the panel unelevated: live values within about 1 s of panel start, stopping the service shows the notice and "--" within about 3 s, and restarting the service brings values back without restarting the panel

## 5. Packaging and install

- [x] 5.1 Add publish profiles for `publish\Service\` (Release, win-x64, framework-dependent, `sensors.json` copied) and `publish\Panel\`. Verify that both folders contain their exe and that `publish\Panel\` contains no LibreHardwareMonitorLib.dll
- [x] 5.2 Copy the current `publish\` and `scripts\install-task.ps1` to `legacy\` (rollback, design Migration Plan) and add `legacy/` to `.gitignore`. Verify that `legacy\publish\PcStatDisplay.exe` exists
- [x] 5.3 Write `scripts/install-service.ps1` as in design Decision 7: admin check; stop and remove any existing service; copy to `C:\Program Files\PcStatDisplay\{Service,Panel}` keeping an installed `sensors.json`, or taking `publish\sensors.json` the first time; `New-Service` Automatic/LocalSystem; `sc.exe failure` restart actions; start; remove the old "PcStatDisplay" task; set the HKCU Run entry. Verify by running it elevated, then checking `Get-Service PcStatDisplaySensors` (Running, Automatic), `sc.exe qfailure PcStatDisplaySensors`, `Get-ScheduledTask PcStatDisplay` (absent) and the Run value
- [x] 5.4 Write `scripts/uninstall-service.ps1` (stop and delete the service, remove the Run entry, delete the Program Files folder, with a `-KeepConfig` switch that preserves `sensors.json`). Verify by running it elevated, checking that the service and Run entry are gone, then reinstalling with 5.3
- [x] 5.5 Delete `scripts/install-task.ps1` and rewrite the README:
  - architecture (service plus panel);
  - install and uninstall;
  - `--dump` from an elevated console against the Program Files exe;
  - editing `sensors.json` and running `Restart-Service PcStatDisplaySensors`;
  - service and panel log locations;
  - the PawnIO note;
  - the `--topmost`, `--mock` and `--render` switches;
  - rollback.

  Verify that every documented command runs as written

## 6. System verification

- [x] 6.1 Reboot and log on: the service is running before logon (check its start time in the service log), the panel appears with live values without a UAC prompt, and no PowerShell or console window is visible
- [x] 6.2 Failure recovery: `Stop-Process` the service process from an elevated shell. Verify that Windows restarts it within 1 minute and that the open panel resumes live values without being restarted
- [x] 6.3 Two panels: start a second instance with `--topmost` and check that both update, then close one and check that the other keeps updating
- [x] 6.4 Run `--dump` from an elevated console while the service is running, and check that the dump completes and the panel keeps updating every second during it
- [x] 6.5 Remap check: change `board.temp` in the installed `sensors.json` to a different sensor, run `Restart-Service PcStatDisplaySensors`, and check that the panel shows the new reading without being restarted. Then restore the file
