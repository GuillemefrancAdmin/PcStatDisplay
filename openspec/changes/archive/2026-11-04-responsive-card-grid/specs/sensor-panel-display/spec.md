# Spec Delta

## MODIFIED Requirements

### Requirement: Panel structure
The panel SHALL contain a header (UPTIME with seconds, network down and up in KB/s, date, clock with seconds) and, under it, the cards of the current card grid (see `panel-card-layout`). Each card shows its content in the variant that fits its size. With the default grid, the panel shows:
- three 3×2 overview cards (CPU, GPU 1, GPU 2);
- under each overview, three 1×1 cards:
  - **CPU:** AIO pump, CPU fan, CPU OPT.
  - **GPU 1:** GPU 1 fan, Chassis 3, 990 PRO temperature.
  - **GPU 2:** GPU 2 fan, Chassis 5, MP700 PRO temperature.

#### Scenario: Header contents
- **WHEN** the panel is displayed
- **THEN** the header shows "UPTIME" followed by the uptime as hh:mm:ss (with a "Nd " prefix once uptime reaches a day), "NET ▼" and "▲" with the network rates in KB/s, the local date (e.g. "11/1/2026") on the right, and the local time with seconds and AM/PM (e.g. "7:30:27 AM")

#### Scenario: Default cards
- **WHEN** no card grid has been saved
- **THEN** the panel shows the default grid. Each fan card shows its name in its component's accent colour (neutral grey for chassis fans), an RPM value ("rpm") and a bar.
