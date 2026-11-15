# hardware-sensors Specification

## Purpose

Supplies live readings for every panel tile from the PC's hardware (CPU, motherboard, GPUs, drives, memory, network, uptime), using a sensor mapping that can be edited without rebuilding the app.

## Requirements

### Requirement: Periodic sensor refresh
The system SHALL refresh every mapped sensor reading once per second in the sensor service and deliver the result to the panel as one consistent snapshot. Receiving snapshots MUST NOT block the panel's UI thread.

#### Scenario: Readings update every second
- **WHEN** the panel is connected to the sensor service and CPU load changes
- **THEN** the displayed CPU load reflects the new value within about 1 s

#### Scenario: UI stays responsive during a slow poll
- **WHEN** one sensor poll takes longer than usual
- **THEN** the panel keeps rendering and the clock keeps ticking

### Requirement: Editable sensor mapping
The system SHALL read the mapping from each panel tile to a hardware sensor identifier from a `sensors.json` file next to the sensor service executable. Editing the file and restarting the sensor service MUST change the mapping without a rebuild.

#### Scenario: Remap a tile
- **WHEN** the user changes the identifier for the "Board" temperature tile in `sensors.json` and restarts the sensor service
- **THEN** the tile shows the reading of the newly mapped sensor, without restarting the panel

#### Scenario: Mapped sensor missing
- **WHEN** a tile's identifier in `sensors.json` matches no sensor on the system
- **THEN** the tile shows a placeholder ("--") instead of a value, and every other tile keeps working

#### Scenario: Mapping file missing or invalid
- **WHEN** `sensors.json` is absent or cannot be parsed
- **THEN** the sensor service still starts, the panel shows placeholders for the mapped tiles, and the problem is written to the service log

### Requirement: Sensor discovery dump
The sensor service executable SHALL offer a `--dump` command-line mode that prints every detected hardware item with each sensor's name, type, identifier and current value, then exits without installing or starting the service.

#### Scenario: Dump sensors
- **WHEN** the user runs the sensor service executable from an elevated console with `--dump`
- **THEN** a list of hardware items, each with its sensor names, types, identifiers and values, is written to standard output and to `sensors-dump.txt`, and the process exits with code 0

#### Scenario: Dump while the service runs
- **WHEN** `--dump` is run while the sensor service is running
- **THEN** the dump completes and the running service keeps publishing snapshots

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

### Requirement: Service connection status
The panel SHALL show a clear notice and placeholders when it has no live data from the sensor service, and SHALL reconnect automatically when the service becomes available.

#### Scenario: Service not running
- **WHEN** the panel starts and the sensor service is stopped
- **THEN** sensor tiles show "--", the panel shows "Sensor service not running", and the clock and LM Studio status keep working

#### Scenario: Service starts later
- **WHEN** the sensor service is started while the panel is showing the notice
- **THEN** the notice disappears and live values appear within a few seconds, without restarting the panel

#### Scenario: Stale data
- **WHEN** the connection stays open but no snapshot arrives for more than 3 s
- **THEN** sensor tiles show "--" instead of freezing on old values
