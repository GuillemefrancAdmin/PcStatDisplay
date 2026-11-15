# Spec Delta

## Purpose

Renders the 1280×400 system-monitor panel so it matches the reference AIDA64 design (`docs/reference-panel.png`). It covers the header, four big cards and the fan row, with gauges, bars, threshold colours and peak marks driven by live readings.

## ADDED Requirements

### Requirement: Reference layout fidelity
The system SHALL render a fixed 1280×400 panel in which every card, title, label, value, divider, gauge and bar sits at the same pixel position, colour and font as `docs/reference-panel.png`. Exact coordinates and palette come from `gen_panel.py`.

#### Scenario: Side-by-side comparison
- **WHEN** a screenshot of the running panel is placed next to `docs/reference-panel.png`
- **THEN** card outlines, titles with their colour bars, dividers, section headings and value positions line up, and colours match the palette

#### Scenario: No trial artifacts
- **WHEN** the panel is displayed
- **THEN** no "TRIAL VERSION" watermark appears, and no value shows the text "TRIAL"

### Requirement: Panel structure
The panel SHALL contain, from top to bottom: a header (SYSTEM MONITOR title, UPTIME with seconds, date, clock with seconds); four equal cards (system board/CPU, GPU 1, GPU 2, AI INFORMATION); and a row of seven fan cards (AIO pump, CPU, CPU OPT, Chassis 3, Chassis 5, GPU 1, GPU 2).

#### Scenario: Header contents
- **WHEN** the panel is displayed
- **THEN** the header shows "SYSTEM MONITOR", "UPTIME" followed by the uptime as hh:mm:ss (with a "Nd " prefix once uptime reaches a day), the local date (e.g. "11/1/2026") on the right, and the local time with seconds and AM/PM (e.g. "7:30:27 AM")

#### Scenario: Fan row
- **WHEN** the panel is displayed
- **THEN** seven fan cards appear under the big cards, each with its name in the owning component's accent colour, an RPM value and a bar

### Requirement: System card contents
The system card SHALL show: the board name and CPU subtitle; a CPU LOAD ring gauge; CPU, Tctl, Board and VRM temperatures; a MEMORY section (used MB, total, usage bar); a STORAGE section with one row per drive (990 PRO, MP700 PRO), each with used % bar, free GB, read and write MB/s, and temperature; and a NETWORK section with down and up KB/s.

#### Scenario: Storage row
- **WHEN** drive C: is 46% used with 33.1 MB/s reads
- **THEN** the 990 PRO row shows a bar filled to 46%, "46%", the free GB, "Read 33.1 MB/s" and its temperature in °C

### Requirement: GPU card contents
Each GPU card SHALL show: the card name and "GPU n · 16 GB GDDR7" subtitle; a LOAD ring gauge; GPU and VRAM temperatures (no hot spot: the RTX 5060 Ti doesn't report one through NVAPI or LibreHardwareMonitor); Board power in W under POWER; and a VRAM section with used MB, total 16384 MB and a usage bar.

#### Scenario: GPU card values
- **WHEN** GPU 1 has 251 MB VRAM used and draws 6.04 W
- **THEN** the GPU 1 card shows "251 MB" with a matching bar fill and "6.04 W" under Board

### Requirement: AI card contents
The AI INFORMATION card SHALL show: "LM Studio" as subtitle; the MODEL line; a VRAM POOL section with a used-MB bar per GPU; a COMPUTE section with a load % bar per GPU; and a POWER section with GPU 1, GPU 2 and CPU package watts, plus each GPU's power-limit %.

#### Scenario: Power section
- **WHEN** GPU 1 draws 6.04 W at 3% of its limit and the CPU package draws 61.61 W
- **THEN** the POWER section shows "6.04 W", "61.61 W" and "GPU 1 limit 3%"

### Requirement: Continuous ring gauges
Load gauges SHALL draw a 270° ring track (starting at 135°, going clockwise) whose fill grows continuously with the value. The fill is the card accent colour, turns yellow (`#FFD23F`) from 78% and red (`#FF3B3B`) from 90%. The value is shown centred, with "%" under it.

#### Scenario: Normal load
- **WHEN** CPU load is 37%
- **THEN** the ring is filled over 37% of its sweep in `#FF6A3D`, and "37" is shown in the centre

#### Scenario: Danger load
- **WHEN** GPU 2 load is 93%
- **THEN** the ring fill is red `#FF3B3B`

### Requirement: Bar threshold colours
Every bar SHALL fill in proportion to its value over a `#2A3140` track. It uses its accent colour below the first limit, then yellow `#FFD23F`, orange `#FF9F1C` and red `#FF3B3B` above the next limits. The limits are 80/90/95% for memory, VRAM and drive usage, and 90/95/98% for compute load. Fan bars never change colour.

#### Scenario: Memory crosses a limit
- **WHEN** memory usage reaches 91%
- **THEN** the MEMORY bar is orange `#FF9F1C`

#### Scenario: Fan at maximum
- **WHEN** a chassis fan exceeds its bar maximum (2500 RPM)
- **THEN** its bar is full and keeps the accent colour

### Requirement: Peak marks
The system SHALL draw a white tick with a dark outline across each load ring, and a white vertical line across the MEMORY bar and each GPU VRAM bar, at the position of that metric's tracked peak.

#### Scenario: Peak tick after spike
- **GIVEN** CPU load spiked to 96% and is now 10%
- **WHEN** the panel refreshes
- **THEN** the CPU ring fill covers 10% and the white tick sits at the 96% position

### Requirement: Unavailable value rendering
The system SHALL show "--" for any value without a reading, and SHALL draw that value's bar or gauge as empty.

#### Scenario: Missing VRM sensor
- **WHEN** the VRM temperature has no reading
- **THEN** the VRM tile shows "--°C"
