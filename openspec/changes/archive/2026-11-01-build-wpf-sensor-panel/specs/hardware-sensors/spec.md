# Spec Delta

## Purpose

Supplies live readings for every panel tile from the PC's hardware (CPU, motherboard, GPUs, drives, memory, network, uptime), using a sensor mapping that can be edited without rebuilding the app.

## ADDED Requirements

### Requirement: Periodic sensor refresh
The system SHALL refresh every mapped sensor reading once per second and publish the result to the UI as one consistent snapshot. Sensor polling MUST NOT block the UI thread.

#### Scenario: Readings update every second
- **WHEN** the app is running and CPU load changes
- **THEN** the displayed CPU load reflects the new value within about 1 s

#### Scenario: UI stays responsive during a slow poll
- **WHEN** one sensor poll takes longer than usual
- **THEN** the window keeps rendering and the clock keeps ticking

### Requirement: Editable sensor mapping
The system SHALL read the mapping from each panel tile to a hardware sensor identifier from a `sensors.json` file next to the executable. Editing the file and restarting the app MUST change the mapping without a rebuild.

#### Scenario: Remap a tile
- **WHEN** the user changes the identifier for the "Board" temperature tile in `sensors.json` and restarts the app
- **THEN** the tile shows the reading of the newly mapped sensor

#### Scenario: Mapped sensor missing
- **WHEN** a tile's identifier in `sensors.json` matches no sensor on the system
- **THEN** the tile shows a placeholder ("--") instead of a value, and every other tile keeps working

#### Scenario: Mapping file missing or invalid
- **WHEN** `sensors.json` is absent or cannot be parsed
- **THEN** the app still starts, shows placeholders for the mapped tiles and writes the problem to a log or the console

### Requirement: Sensor discovery dump
The system SHALL offer a `--dump` command-line mode that prints every detected hardware item with each sensor's name, type, identifier and current value, then exits without opening the panel.

#### Scenario: Dump sensors
- **WHEN** the user runs the app elevated with `--dump`
- **THEN** a list of hardware items, each with its sensor names, types, identifiers and values, is written to standard output, and the process exits with code 0

### Requirement: Covered sensor set
The system SHALL provide readings for these metrics: CPU total load, CPU core/Tctl/CCD temperatures, CPU package power, board and VRM temperatures, fan speeds (AIO pump, CPU, CPU OPT, Chassis 3, Chassis 5) and, for each of the two GPUs, core load, core and memory junction temperatures, board power, power-limit %, memory used and fan speed. It SHALL also read the temperature and read/write rate of each NVMe drive, the memory used, and the network download and upload rates.

#### Scenario: GPU temperatures shown in full
- **WHEN** both GPUs are present and the app is running
- **THEN** each GPU card shows a numeric core temperature (never "TRIAL") that matches `nvidia-smi` to within 2 °C

#### Scenario: Fan readings
- **WHEN** the app is running
- **THEN** each of the seven fan tiles shows an RPM value that matches AIDA64's reading for the same fan to within normal sampling variation

### Requirement: Drive capacity readings
The system SHALL report used percentage and free space in GB for drives C: and D:, read from the file system.

#### Scenario: Drive usage
- **WHEN** drive C: is 46% full with 1014 GB free
- **THEN** the 990 PRO row shows "46%" and "1014 GB"

### Requirement: Active network adapter
The system SHALL report download and upload rates for the active network adapter, meaning the one carrying traffic, not virtual or disconnected adapters.

#### Scenario: Download moves the rate
- **WHEN** a large download is in progress
- **THEN** the NETWORK ▼ rate rises above zero, shown in KB/s

### Requirement: System uptime
The system SHALL report time since the OS booted, with seconds.

#### Scenario: Uptime ticks
- **WHEN** one second passes
- **THEN** the uptime display goes up by one second

### Requirement: Elevated execution check
The system SHALL detect when it is not running with administrator rights and report this clearly instead of silently showing empty readings.

#### Scenario: Started without admin
- **WHEN** the app starts without elevation
- **THEN** it reports that administrator rights are required (on screen or in the log) and does not crash
