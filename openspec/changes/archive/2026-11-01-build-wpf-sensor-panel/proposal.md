# Proposal

## Why

The 1280×400 SensorPanel built in AIDA64 works, but the AIDA64 trial hides several readings (they show "TRIAL"). The peak marks and the live LM Studio model name can't be wired up either, because the IDs of AIDA64's registry-import items are undocumented. A native .NET app gets past both limits. It reads sensors directly through LibreHardwareMonitor, tracks peaks itself and asks LM Studio which model is loaded, all while matching the current panel design pixel for pixel.

## What Changes

- New WPF app `PcStatDisplay` (net10.0-windows) in the empty repo `D:\Github\PcStatDisplay`, with `PcStatDisplay.sln` and `src/PcStatDisplay/`. It runs elevated (manifest `requireAdministrator`) because the LibreHardwareMonitor driver needs admin rights.
- Hardware readings from `LibreHardwareMonitorLib`, refreshed every 1 s on a background thread. Covered: CPU, motherboard SuperIO (temperatures and fans), 2× RTX 5060 Ti, NVMe drives, memory and network.
- A `--dump` command-line mode that lists every hardware item, sensor name and identifier. Its output fills an editable `sensors.json` that maps each panel tile to a sensor identifier, so remapping needs no rebuild.
- Peaks tracked in the app: the maximum per metric since the app started. This replaces the external `peak-helper.ps1` and its registry hand-off.
- LM Studio integration: poll `http://127.0.0.1:1234/api/v0/models` and show the loaded model name, its quantization and its context. The panel shows "No model loaded" when no model is loaded and "LM Studio offline" when the server can't be reached.
- A vector-drawn copy of `docs/reference-panel.png` on a fixed 1280×400 `Canvas`, with no trial watermark. It uses the same palette, fonts and pixel coordinates as `gen_panel.py`, with continuous ring gauges and bars in place of the 16-step PNG frames.
- Window placement: find the monitor whose bounds are 1280×400 and fill it with a borderless window that has no taskbar entry.
- A logon scheduled task named "PcStatDisplay" (highest privileges, 15 s delay). Once the app is verified, the user is offered the option to disable the old "AIDA64 SensorPanel" and "AIDA64 Peak Helper" tasks. Nothing is disabled without the user confirming.

## Capabilities

### New Capabilities
- `hardware-sensors`: reading the hardware sensors through LibreHardwareMonitor, the `sensors.json` tile-to-sensor mapping, the `--dump` discovery mode, and the drive, memory, network and uptime readings.
- `peak-tracking`: the per-metric maximum since app start, which feeds the peak marks.
- `lm-studio-status`: finding the model loaded in LM Studio, and the offline and no-model states.
- `sensor-panel-display`: the 1280×400 panel layout, cards, gauges, bars, threshold colours, peak marks, header clock and uptime, all matching the reference design.
- `display-hosting`: the elevated start, placement on the 1280×400 monitor, the borderless window with no taskbar entry, and the logon scheduled task.

### Modified Capabilities
<!-- None: openspec/specs is empty (greenfield project). -->

## Impact

- **New code:** the whole `src/PcStatDisplay` project (Theme, Controls, Services, ViewModels, `sensors.json`, `app.manifest`).
- **Dependencies:** .NET 10 SDK (to install with `winget install Microsoft.DotNet.SDK.10`), plus the NuGet packages `LibreHardwareMonitorLib` and `CommunityToolkit.Mvvm`. Recent LibreHardwareMonitorLib versions load the PawnIO kernel driver, which antivirus tools may flag.
- **System:** admin rights at runtime, a new logon scheduled task, and an HTTP call to LM Studio on localhost:1234. The existing AIDA64 panel and its tasks stay unchanged until the user chooses to disable them.
- **Design source:** `D:\Github\AIDA64-SensorPanel-1280x400\gen_panel.py` is used read-only for exact geometry and colours. `docs/reference-panel.png` is the visual target.
