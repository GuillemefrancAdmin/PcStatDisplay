# hardware-sensors Spec Delta

## MODIFIED Requirements

### Requirement: Covered sensor set
The system SHALL provide readings for these metrics: CPU total load, CPU per-core load (% per core), CPU and GPU clock frequency (GHz), CPU core/Tctl/CCD1/CCD2 temperatures, CPU package power, board and VRM temperatures, fan speeds (AIO pump, CPU, CPU OPT, Chassis 3, Chassis 5) and, for each of the two GPUs, core load, core and memory junction temperatures, board power, power-limit %, memory used and fan speed. It SHALL also read the temperature and read/write rate of each NVMe drive, the memory used, and the network download and upload rates. A core's load SHALL be the average of its hardware threads' loads (16 cores, two threads each, as listed for the tile in `sensors.json`). Where a sensor is not present on the hardware, the reading SHALL be null and the tile SHALL show "--".

#### Scenario: GPU temperatures shown in full
- **WHEN** both GPUs are present and the app is running
- **THEN** each GPU card shows a numeric core temperature (never "TRIAL") that matches `nvidia-smi` to within 2 °C

#### Scenario: Fan readings
- **WHEN** the app is running
- **THEN** each of the seven fan tiles shows an RPM value that matches AIDA64's reading for the same fan to within normal sampling variation

#### Scenario: Per-core CPU load shown
- **WHEN** the CPU exposes per-core load sensors and the panel is running
- **THEN** each CPU core's load percentage appears as its own tile, matching the operating system's reading to within normal sampling variation

#### Scenario: CPU and GPU clock frequency shown
- **WHEN** the CPU and both GPUs expose clock frequency sensors and the panel is running
- **THEN** the CPU and each GPU show a clock frequency in GHz that matches the hardware monitor's reading

#### Scenario: CCD temperatures shown
- **WHEN** the CPU exposes CCD1 and CCD2 temperature sensors and the panel is running
- **THEN** the panel shows a temperature in °C for each CCD sensor that matches the hardware monitor's reading

#### Scenario: New sensor unmapped
- **WHEN** `sensors.json` holds no identifier for a new tile (clock frequency, per-core load, or CCD temperature)
- **THEN** the tile shows "--" and every other tile keeps working