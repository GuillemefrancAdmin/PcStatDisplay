# Spec Delta

## MODIFIED Requirements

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
