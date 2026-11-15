# Spec Delta

## MODIFIED Requirements

### Requirement: Panel structure
The panel SHALL contain a header (UPTIME with seconds, network down and up in KB/s, date, clock with seconds) and, under it, the main cards of the current card layout (see `panel-card-layout`). Each main card shows its type's head and, in its placeholders, the secondary cards the user chose. With the default layout, the panel shows three cards:
- **CPU:** AIO pump, CPU, CPU OPT fans.
- **GPU 1:** its fan and Chassis 3.
- **GPU 2:** its fan and Chassis 5.

#### Scenario: Header contents
- **WHEN** the panel is displayed
- **THEN** the header shows "UPTIME" followed by the uptime as hh:mm:ss (with a "Nd " prefix once uptime reaches a day), "NET ▼" and "▲" with the network rates in KB/s, the local date (e.g. "11/1/2026") on the right, and the local time with seconds and AM/PM (e.g. "7:30:27 AM")

#### Scenario: Default cards
- **WHEN** no card layout has been saved
- **THEN** the panel shows the CPU, GPU 1 and GPU 2 cards with their fans at the bottom. Each fan shows its name, an RPM value ("rpm") and a bar. CPU and GPU fans use their card's accent colour, and chassis fans a neutral grey.
