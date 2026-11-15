# Tasks

## 1. Toolchain and scaffolding

- [x] 1.1 Install the .NET 10 SDK (`winget install Microsoft.DotNet.SDK.10`) and verify that `dotnet --list-sdks` shows a 10.x SDK
- [x] 1.2 Create `PcStatDisplay.sln`, the WPF project `src/PcStatDisplay` (net10.0-windows) and the xUnit project `tests/PcStatDisplay.Tests`, then verify that `dotnet build` succeeds on the empty template
- [x] 1.3 Add the NuGet packages `LibreHardwareMonitorLib` (pinned version) and `CommunityToolkit.Mvvm`, then verify that `dotnet build` restores and builds
- [x] 1.4 Add `app.manifest` with `requireAdministrator` and PerMonitorV2 DPI awareness, then verify that launching the built exe shows a UAC prompt
- [x] 1.5 Add `.gitignore` (bin/obj/publish) and verify that `git status` (after `git init`, if the user wants a repo) shows no build output

## 2. Sensor discovery and mapping

- [x] 2.1 Implement the `--dump` mode in `App.OnStartup` (AttachConsole, with `sensors-dump.txt` as fallback) that lists hardware, sensors, types, identifiers and values, then exits with code 0. Verify by running it elevated and getting the list for CPU, motherboard, both GPUs, storage, memory and network
- [x] 2.2 Run `--dump` on this PC with AIDA64 open side by side, and identify the identifiers for every tile in the `hardware-sensors` spec (including which Nuvoton fan channel is which fan and which GPU is the Asus). Verify that each mapped value matches AIDA64 at the same moment
- [x] 2.3 Write `sensors.json` (tile ID → identifier, plus `network.adapter` and `window.topmost` options), copied to the output folder. Verify that the file is present next to the built exe
- [x] 2.4 Implement the `sensors.json` loader (missing file, invalid JSON and unknown keys all give null mappings and a logged warning), and verify with unit tests for valid, missing and malformed files
- [x] 2.5 Add a short README section on `--dump`, editing `sensors.json`, the admin requirement and the PawnIO antivirus note, and verify that the documented commands run as written

## 3. Theme and controls

- [x] 3.1 Create `Theme/Colors.xaml` (every gen_panel.py colour) and `Theme/Fonts.xaml` (Segoe UI, Bahnschrift, pt × 4/3 sizes and the shared TextBlock style), and verify that the brushes resolve in a design-time preview
- [x] 3.2 Implement the threshold colour helpers (bar limits and gauge 0.78/0.90 steps), and verify with unit tests at each boundary (79/80/90/95% and 77/78/89/90%)
- [x] 3.3 Implement `RingGauge` (270° arc from 135°, round caps, continuous fill, centred value, "%" label, peak tick), and verify in a design-time mock at 0, 37, 80, 93 and 100% with a peak at 96%
- [x] 3.4 Implement `MeterBar` (track, fill, limit colours, optional peak line extending 3 px above and below), and verify in the mock at 46, 85, 91 and 97% with a peak line
- [x] 3.5 Implement `CardHeader` (centred title measured with FormattedText, colour bars, 7 px gap, subtitle) and `Divider`, and verify that the title bars match the screenshot for "Asus ProArt X870E-Creator"
- [x] 3.6 Implement `StatCell` (muted label + bold value + unit), the right-aligned value + unit pair and `FanCard`, and verify against the screenshot in the mock
- [x] 3.7 Implement value formatting ("--" for null, °C, " W" with 2 decimals, " MB", " GB", " KB/s" with 1 decimal, " RPM"), and verify with unit tests

## 4. Panel layout

- [x] 4.1 Create a `PanelSnapshot` record and a design-time mock snapshot that holds the values from `docs/reference-panel.png`, and verify that the designer and runtime mock mode render the values
- [x] 4.2 Build the header (title, UPTIME, date, clock) and the four card backgrounds (radius 14, CARD and CARD_EDGE colours, header divider at y=93) on a 1280×400 Canvas, and verify the positions against the screenshot
- [x] 4.3 Build the system card (CPU gauge and temperatures, MEMORY, STORAGE rows, NETWORK, section dividers at 175/226/299), and verify by overlaying the screenshot at 50% opacity
- [x] 4.4 Build both GPU cards (gauge, temperatures, POWER/Board, VRAM section), and verify with the 50% overlay
- [x] 4.5 Build the AI INFORMATION card (MODEL line centred with its label, VRAM POOL, COMPUTE, POWER and limit %), and verify with the 50% overlay
- [x] 4.6 Build the fan row (7 FanCards at FAN_RECTS, y=330) and verify with the 50% overlay
- [x] 4.7 Add a debug toggle (for example F12) that shows `docs/reference-panel.png` at 50% opacity under the Canvas, and use it to tune the text Y offsets until no element is visibly off. Capture a side-by-side screenshot as the check

## 5. Services and data flow

- [x] 5.1 Implement `SensorService` (LHM Computer with only the needed hardware types, a 1 s PeriodicTimer on a background thread, identifier lookup, snapshot build), and verify that values change every second at runtime without the UI freezing
- [x] 5.2 Implement `DriveStats` (C: and D: used %, free GB = bytes / 1024³), and verify that C: matches Explorer's free space and used %
- [x] 5.3 Implement active network adapter selection (Up, not loopback or tunnel, highest traffic, `network.adapter` override), and verify that a download raises ▼ KB/s
- [x] 5.4 Implement `PeakTracker` (max since start for the six metrics, nulls ignored), and verify with unit tests for spike-then-drop, new max and null reading
- [x] 5.5 Implement `LmStudioClient` (5 s poll, 2 s timeout, first loaded llm/vlm, Loaded/NoModel/Offline), and verify with unit tests on canned JSON (loaded, several loaded, embedding only, none loaded, HTTP error, timeout)
- [x] 5.6 Wire `MainViewModel` (snapshot + peaks marshalled once per tick, LM Studio state, a separate clock and uptime timer), and verify that every tile updates live and the clock ticks every second
- [x] 5.7 Add the not-elevated check (on-screen notice or log, no crash), and verify by running the exe through a non-elevated path (for example, with the manifest temporarily overridden in a debug build)

## 6. Window hosting and startup

- [ ] 6.1 Implement monitor discovery (EnumDisplayMonitors and GetMonitorInfo, physical 1280×400 bounds) with SetWindowPos placement and a primary-monitor fallback, and verify that the window covers the small monitor exactly
- [x] 6.2 Make the window borderless (WindowStyle None, NoResize, ShowInTaskbar False, WS_EX_TOOLWINDOW, optional topmost from `sensors.json`), and verify that there is no title bar, taskbar button or Alt-Tab entry
- [x] 6.3 Add the `dotnet publish` profile (Release, win-x64, framework-dependent) to `publish/`, and verify that the published exe runs elevated from that folder
- [x] 6.4 Write `scripts/install-task.ps1` (task "PcStatDisplay": logon trigger, 15 s delay, RunLevel Highest, no time limit, pointing at the published exe), document it in the README, and verify that `Get-ScheduledTask PcStatDisplay` shows the settings
- [x] 6.5 Write `scripts/disable-aida64-tasks.ps1` (disables, never deletes, "AIDA64 SensorPanel" and "AIDA64 Peak Helper", and prompts before acting) without running it, and verify by reading the script that it only calls `Disable-ScheduledTask` on those two names

## 7. End-to-end verification

- [ ] 7.1 Compare the running panel side by side with `docs/reference-panel.png`: positions, colours, title bars and dividers should match, with no TRIAL text
- [ ] 7.2 Cross-check CPU and GPU loads and temperatures (including the GPU core temperature) with AIDA64 and `nvidia-smi`, plus fan RPM, VRAM used, power and drive used %
- [ ] 7.3 Run a CPU load spike, check that the gauge rises and that the peak tick stays at the maximum after the load drops. Then copy a large file to C: and check that the 990 PRO read/write rates move
- [ ] 7.4 LM Studio: with a model loaded, check that its name and quantization show. Unload it and check for "No model loaded". Close LM Studio and check for "LM Studio offline", then start it again and check that it recovers
- [ ] 7.5 Reboot or log off and on, then check that the panel starts by itself on the 1280×400 screen after about 15 s, with no UAC prompt
- [ ] 7.6 Ask the user whether to disable (not delete) the "AIDA64 SensorPanel" and "AIDA64 Peak Helper" tasks. Only if they confirm, run `scripts/disable-aida64-tasks.ps1`, and verify the tasks' state with `Get-ScheduledTask`

## Workflow follow-up

- Archive the change with `/opsx:archive` after verification is complete.
