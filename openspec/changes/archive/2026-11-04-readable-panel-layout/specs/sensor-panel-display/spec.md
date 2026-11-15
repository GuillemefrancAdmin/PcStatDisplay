# Spec Delta

## REMOVED Requirements

### Requirement: Reference layout fidelity
**Reason**: The pixel copy of the AIDA64 panel is too small to read on the 7.9" bar screen from where the user sits (1 m or more). The layout is redesigned for reading at that distance (see "Readable layout"), so positions and font sizes no longer match `docs/reference-panel.png`.
**Migration**: None for users. The F12 reference overlay and the `--overlay` option of `--render` are removed. `docs/reference-panel.png` stays in the repository as a record of the original design.

### Requirement: AI card contents
**Reason**: At readable sizes, not every value fits. The user chose to drop the AI INFORMATION card. Its per-GPU VRAM, load and power repeat the GPU cards. CPU package power moves to the CPU card, and the power-limit % moves to each GPU card. The LM Studio model line is no longer shown.
**Migration**: None. VRAM, load and power stay in the GPU cards. The model name is no longer on the panel.

## ADDED Requirements

### Requirement: Readable layout
The system SHALL render the panel on a fixed 1280×400 logical canvas, laid out for reading from 1 m or more:
- **Grid:** a header 48 px tall. Three cards side by side from y = 52 to y = 396: CPU 416 px, GPU 1 414 px and GPU 2 414 px wide, 10 px from the canvas edges and 8 px apart. Each card ends with a fan strip under a divider: name 24 px, RPM 40 px, bar.
- **Text sizes:** no text, including units, smaller than 24 px. Secondary values (uptime, network) at least 28 px. Main values (CPU and GPU temperatures, CPU and GPU power, RAM and VRAM used, clock, fan RPM) at least 40 px. In the CPU and GPU cards, temperatures, power and limit % are 44 px, and the load gauges are 206 px with a 72 px value. Text is Bahnschrift SemiCondensed.
- **No overlap:** no text overlaps other text, and no text, bar or gauge extends outside its card (or the header), for any value the panel can show. This includes `--`, 5-digit MB values, `100%`, 3-digit temperatures, a multi-day uptime and 6-digit KB/s.
- **Bars:** at least 8 px thick.

#### Scenario: Readable from 1 m
- **WHEN** the panel is shown on the 1280×400 bar screen
- **THEN** every label is at least 24 px tall and every main value at least 40 px

#### Scenario: Worst-case values
- **WHEN** the panel shows `--` for every sensor, or 65536 MB RAM, 16384 MB VRAM, `100` loads, 110 °C, 250 W per GPU, 300 W CPU, 125000.0 KB/s network, 9999 RPM and an uptime of `12d 23:59:59`
- **THEN** no text overlaps another text or leaves its card

#### Scenario: Space used evenly
- **WHEN** the panel is displayed
- **THEN** no card has an empty area taller than 40 px under its last element

#### Scenario: Notice
- **WHEN** a notice is shown (e.g. the sensor service is not running)
- **THEN** it covers the network values in the header until it is cleared, and the network values show again afterwards

## MODIFIED Requirements

### Requirement: Panel structure
The panel SHALL contain a header (UPTIME with seconds, network down and up in KB/s, date, clock with seconds) and, under it, three cards (CPU, GPU 1, GPU 2). Each card SHALL end with a strip of fans: AIO pump, CPU and CPU OPT in the CPU card; the GPU's own fan and Chassis 3 in the GPU 1 card; the GPU's own fan and Chassis 5 in the GPU 2 card.

#### Scenario: Header contents
- **WHEN** the panel is displayed
- **THEN** the header shows "UPTIME" followed by the uptime as hh:mm:ss (with a "Nd " prefix once uptime reaches a day), "NET ▼" and "▲" with the network rates in KB/s, the local date (e.g. "11/1/2026") on the right, and the local time with seconds and AM/PM (e.g. "7:30:27 AM")

#### Scenario: Fan strips
- **WHEN** the panel is displayed
- **THEN** each card shows its fans at the bottom, each with its name, an RPM value ("rpm") and a bar. The CPU and GPU fans use their card's accent colour, and the chassis fans a neutral grey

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
Every bar SHALL fill in proportion to its value over a `#2A3140` track. It uses its accent colour below the first limit, then yellow `#FFD23F`, orange `#FF9F1C` and red `#FF3B3B` above the next limits. The limits are 80/90/95% for RAM and VRAM. Fan bars never change colour.

#### Scenario: Memory crosses a limit
- **WHEN** memory usage reaches 91%
- **THEN** the RAM bar is orange `#FF9F1C`

#### Scenario: Fan at maximum
- **WHEN** a chassis fan exceeds its bar maximum (2500 RPM)
- **THEN** its bar is full and keeps the accent colour

### Requirement: Unavailable value rendering
The system SHALL show "--" for any value without a reading, and SHALL draw that value's bar or gauge as empty.

#### Scenario: Missing GPU temperature
- **WHEN** the VRAM temperature of GPU 2 has no reading
- **THEN** the GPU 2 card shows "--°C" under MEM
