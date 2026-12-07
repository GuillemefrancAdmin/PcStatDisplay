# sensor-panel-display Specification

## Purpose

Renders the 1280×400 system-monitor panel so it matches the reference AIDA64 design (`docs/reference-panel.png`). It covers the header, four big cards and the fan row, with gauges, bars, threshold colours and peak marks driven by live readings.

## Requirements

### Requirement: Panel structure
The panel SHALL have no fixed header. Its whole 1280×400 surface holds the bars that are on and the card grid in the remaining space (see `panel-card-layout`). Uptime, network, date and clock SHALL be single readings that can be placed in a bar or on the grid. A notice (for example "sensor service not running") SHALL be shown as a banner across the top of the panel, above the bars and cards, while it lasts.

#### Scenario: Default layout
- **WHEN** the user chooses Layout ▸ Default layout
- **THEN** the panel shows a header bar with the uptime as hh:mm:ss (with a "Nd " prefix once uptime reaches a day), the network rates in KB/s, the local date (e.g. "11/1/2026") and the local time with seconds and AM/PM (e.g. "7:30:27 AM"). Under it are three 3×2 overview cards (CPU, GPU 1, GPU 2), each with three 1×1 cards below:
  - **CPU:** AIO pump, CPU fan, CPU OPT.
  - **GPU 1:** GPU 1 fan, Chassis 3, 990 PRO temperature.
  - **GPU 2:** GPU 2 fan, Chassis 5, MP700 PRO temperature.

#### Scenario: Notice banner
- **WHEN** the sensor service stops while the panel runs
- **THEN** a banner across the top says so, and disappears when the service is back

### Requirement: System card contents
The CPU card SHALL show: the title "CPU · Ryzen 9 9950X3D"; a LOAD ring gauge; the CPU temperature; the CPU package power in whole W; and RAM used in MB (unit in the label "RAM MB") with a usage bar (of 65536 MB).

#### Scenario: CPU card values
- **WHEN** the CPU is at 47 °C, draws 61.61 W and 11924 MB of RAM is used
- **THEN** the CPU card shows "47°C", "62 W" and "11924" under "RAM MB" with the RAM bar filled to 11924/65536

### Requirement: GPU card contents
Each GPU card SHALL show: the title "GPU n · <card name>"; a LOAD ring gauge; GPU and VRAM (labelled MEM) temperatures; board power in whole W and its power-limit %; and VRAM used in MB (unit in the label "VRAM MB") with a usage bar (of 16384 MB). There is no hot spot: the RTX 5060 Ti doesn't report one through NVAPI or LibreHardwareMonitor.

#### Scenario: GPU card values
- **WHEN** GPU 1 has 251 MB VRAM used, draws 6.04 W at 3% of its limit
- **THEN** the GPU 1 card shows "251" under "VRAM MB" with a matching bar fill, "6 W" under POWER and "3%" under LIMIT

### Requirement: Continuous ring gauges
Load gauges SHALL draw a 270° ring track (starting at 135°, going clockwise) whose fill grows continuously with the value. The fill is the card accent colour, turns yellow (`#FFD23F`) from 78% and red (`#FF3B3B`) from 90%. The value is shown centred, with "LOAD" under it.

#### Scenario: Normal load
- **WHEN** CPU load is 37%
- **THEN** the ring is filled over 37% of its sweep in `#FF6A3D`, and "37" is shown in the centre above "LOAD"

#### Scenario: Danger load
- **WHEN** GPU 2 load is 93%
- **THEN** the ring fill is red `#FF3B3B`

### Requirement: Bar threshold colours
Every bar SHALL fill in proportion to its value over a `#2A3140` track. It uses its accent colour below the first limit, then yellow `#FFD23F`, orange `#FF9F1C` and red `#FF3B3B` above the next limits. RAM and VRAM bars and gauges, and fan bars, never change colour: they keep their equipment's accent (RAM purple, a GPU's VRAM in that GPU's colour). Every reading of one piece of equipment SHALL use that equipment's accent on every card; the two drives each have their own accent, distinct from the network's.

#### Scenario: Memory nearly full
- **WHEN** memory usage reaches 91%
- **THEN** the RAM bar and gauge stay purple `#B48CFF`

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

#### Scenario: Missing GPU temperature
- **WHEN** the VRAM temperature of GPU 2 has no reading
- **THEN** the GPU 2 card shows "--°C" under MEM

### Requirement: Readable layout
The system SHALL render the panel on a fixed 1280×400 logical canvas, laid out for reading from 1 m or more:
- **Layout:** the bars that are on, and the card grid in the remaining space, with cells at least 130 × 105 px.
- **Text sizes:** no text, including units, smaller than 24 px. Values at least 28 px. Main values at their full size at least 40 px; single-reading tiles show 40 px values, shrinking to no less than 28 px only when a value doesn't fit. Text is Bahnschrift SemiCondensed.
- **No overlap:** no text overlaps other text, and no text, bar or gauge extends outside its card, bar placeholder or free cell, for any value the panel can show. This includes `--`, 5-digit MB values, `100%`, 3-digit temperatures, a multi-day uptime and 6-digit KB/s, with any combination of bars.
- **Bars:** meter bars at least 8 px thick.

#### Scenario: Readable from 1 m
- **WHEN** the panel is shown on the 1280×400 bar screen
- **THEN** every label is at least 24 px tall and every main value at full size at least 40 px

#### Scenario: Worst-case values
- **WHEN** the panel shows `--` for every sensor, or 65536 MB RAM, 16384 MB VRAM, `100` loads, 110 °C, 250 W per GPU, 300 W CPU, 125000.0 KB/s network, 9999 RPM and an uptime of `12d 23:59:59`, with bars on
- **THEN** no text overlaps another text or leaves its card or bar placeholder
