# PcStatDisplay — WPF recreation of the AIDA64 panel

## Context
The 1280×400 SensorPanel built in AIDA64 works, but AIDA64's trial hides several readings ("TRIAL"), and the peak lines and live model name are blocked because AIDA64's registry-import item IDs are undocumented. A native .NET app removes both limits: it reads sensors directly with **LibreHardwareMonitor**, tracks peaks itself, and queries LM Studio for the loaded model. It recreates the current design pixel-for-pixel in **WPF**, in the empty repo `D:\Github\PcStatDisplay`.

Decisions confirmed with the user: data source is LibreHardwareMonitor, UI is WPF.

## Reference design
![AIDA64 panel to recreate](docs/reference-panel.png)

[`docs/reference-panel.png`](docs/reference-panel.png) is a screenshot of the live AIDA64 panel and the visual target for this app. The diagonal "TRIAL VERSION" watermark and the "TRIAL" values come from AIDA64's trial and must not be reproduced. In the app, those spots show real readings.

## Prerequisites
- No .NET SDK is installed (only the 8.0 runtimes). Install the **.NET 10 SDK (LTS)**: `winget install Microsoft.DotNet.SDK.10`.
- The app must run elevated, because LibreHardwareMonitor's driver needs admin. Recent LibreHardwareMonitorLib versions use the PawnIO driver rather than WinRing0, which antivirus tools often flag.

## Project layout (`D:\Github\PcStatDisplay`)
```
PcStatDisplay.sln
src/PcStatDisplay/                 WPF app, net10.0-windows, app.manifest requireAdministrator
  App.xaml / MainWindow.xaml       1280×400 borderless window placed on the small monitor
  Theme/Colors.xaml, Fonts.xaml    palette + Segoe UI / Bahnschrift, copied from gen_panel.py
  Controls/                        RingGauge, MeterBar, CardHeader, Divider, StatCell, FanCard
  Services/SensorService.cs        LibreHardwareMonitor Computer, 1 s update on a background thread
  Services/PeakTracker.cs          per-metric max since app start (replaces peak-helper.ps1)
  Services/LmStudioClient.cs       GET http://127.0.0.1:1234/api/v0/models → loaded model, quant, ctx
  Services/DriveStats.cs           DriveInfo for used %, free GB (C:, D:)
  ViewModels/*                     CommunityToolkit.Mvvm observable snapshot for each card
  sensors.json                     maps each tile to an LHM sensor identifier (editable without rebuild)
```
NuGet packages: `LibreHardwareMonitorLib` and `CommunityToolkit.Mvvm`.

## Design reuse
The look comes from the reference screenshot. Exact numbers come from `D:\Github\AIDA64-SensorPanel-1280x400\gen_panel.py`, which generated that panel.
- **Palette:**
  - Base: BG `#07090E`, CARD `#10141D`, CARD_EDGE `#1F2633`, DIVIDER `#56637A`, TEXT `#F2F5FA`, MUTED `#7D8799`, DIM `#2A3140`.
  - Accents: CPU `#FF6A3D`, GPU1 `#7BD321`, GPU2 `#FF4F86`, MEM `#B48CFF`, NET `#2ED3F0`, AI `#5B8CFF`.
  - Warnings: `#FFD23F`, `#FF9F1C`, `#FF3B3B`.
- **Geometry:**
  - Big cards: `RECTS` (4 × 307 px).
  - Rows: `CARD_Y=52`, `CARD_H=270`, `HEAD_DIV_Y`, `HEAD_Y`, `LOAD_Y`, `TEMP_Y`, `SEC_DIV`, `DIV_TITLE_GAP=3`.
  - Readings: `STAT_COL=47`, gauge size `CG=64`, `BAR_H=6`.
  - Fan cards: `FAN_RECTS` and `FAN_Y`. AI card: `MODEL_DIV_Y`.
- **Behaviour to keep:**
  - Bar colours step to yellow, orange and red at the same limits.
  - The gauge ring's fill turns yellow and then red near 90%.
  - Peak marks: a white tick on rings and a vertical line on bars.
  - Centred card titles with colour bars on both sides.
  - Uptime with seconds next to the title, with date and clock on the right.
- Layout uses a `Canvas` with the same pixel coordinates, so the result matches `docs/reference-panel.png` exactly. Controls are vector shapes (`Path` arcs, `Rectangle`s), so no PNG frames are needed and the gauges are continuous rather than 16-step.

## Sensor mapping (LibreHardwareMonitor), verified at runtime first
Step 1 of implementation is a `--dump` mode that prints every hardware item, sensor name and identifier. Its output fills `sensors.json`. Expected sources:
- **CPU (AMD Ryzen 9 9950X3D):**
  - Load: Total.
  - Temperatures: Core (Tctl/Tdie), CCD1/CCD2.
  - Power: Package.
- **Motherboard (ProArt X870E, Nuvoton SuperIO):**
  - Board and VRM temperatures.
  - Fans: CPU, CPU OPT, Chassis 3, Chassis 5, AIO pump.
- **2× RTX 5060 Ti (NVAPI):** for each card:
  - Load: GPU Core.
  - Temperatures: GPU Core, Hot Spot, Memory Junction.
  - Power: board power and power-limit %.
  - Memory: GPU Memory Used.
  - Fan RPM.
- **Storage:**
  - Per-NVMe temperature, plus read and write rate.
  - Used % and free GB from `DriveInfo` (C: = 990 PRO, D: = MP700 PRO).
- **Memory:** Memory Used, against a total of 64 GB.
- **Network:** download and upload speed of the active adapter.
- **Uptime:** `Environment.TickCount64`.
- **LM Studio:** the model with `state=="loaded"`; show "No model loaded" or "LM Studio offline" when that's the case.

## Display and startup
- On start, find the monitor whose bounds are 1280×400, size the window to it, borderless, with no taskbar entry. Optional: always on top.
- Startup: a scheduled task "PcStatDisplay" at logon, highest privileges, 15 s delay (the same pattern as the existing "AIDA64 SensorPanel" task). After it's verified, offer to disable the "AIDA64 SensorPanel" and "AIDA64 Peak Helper" tasks.

## Implementation order
1. Install the SDK, scaffold the solution, add the NuGet packages, write the admin manifest.
2. `--dump` sensor listing, run on this PC, then write `sensors.json`.
3. Theme and controls (RingGauge, MeterBar, CardHeader, FanCard), with a design-time mock snapshot.
4. The four cards, fan row and header on the Canvas, using the gen_panel.py coordinates.
5. Services: SensorService, PeakTracker, DriveStats, LmStudioClient, wired into the view model with a 1 s refresh.
6. Window placement on the 1280×400 screen, and the logon task.

## Verification
- `dotnet build`, then run elevated. The window should open on the 1280×400 monitor.
- Screenshot the window and compare it side by side with `docs/reference-panel.png`: same positions, colours, title bars and dividers, minus the trial watermark.
- Cross-check values against AIDA64 and `nvidia-smi`:
  - CPU and GPU loads and temperatures, including the GPU core temperatures AIDA64's trial hides.
  - Fan RPM, VRAM used, power, and drive used %.
- Load test with a CPU spike: the load gauge rises and its peak tick stays at the maximum. Write a file to C: and check that the 990 PRO read/write speed moves.
- LM Studio: the loaded model name shows. Unload the model and check for "No model loaded"; close LM Studio and check for "LM Studio offline".
- Reboot or log off, then on: the app starts on its own on the small screen.
