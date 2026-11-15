# peak-tracking Specification

## Purpose

Keeps the highest value each peak-marked metric has reached since the app started, so the panel can show peak marks on its gauges and bars without an external helper.

## Requirements

### Requirement: Peak since app start
The system SHALL track, for each peak-marked metric (CPU load, GPU 1 load, GPU 2 load, memory used %, GPU 1 VRAM used %, GPU 2 VRAM used %), the maximum value seen since the app started.

#### Scenario: Peak holds after a spike
- **GIVEN** CPU load peaked at 96% a minute ago
- **WHEN** CPU load drops to 10%
- **THEN** the CPU peak stays at 96%

#### Scenario: New maximum raises the peak
- **GIVEN** the GPU 1 load peak is 40%
- **WHEN** GPU 1 load reaches 81%
- **THEN** the GPU 1 load peak becomes 81%

### Requirement: Peak reset on restart
The system SHALL start every peak from the first reading after launch. Peaks MUST NOT persist across restarts.

#### Scenario: Restart clears peaks
- **WHEN** the app is closed and started again
- **THEN** each peak equals the first reading after startup

### Requirement: Missing readings ignored
The system SHALL leave a peak unchanged when its metric has no valid reading in a refresh.

#### Scenario: Sensor briefly unavailable
- **GIVEN** the memory peak is 61%
- **WHEN** one refresh has no memory reading
- **THEN** the memory peak stays at 61%
