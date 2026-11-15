# sensor-service Specification

## Purpose

Runs hardware sensor collection as a Windows service, independent of any user session, and delivers one sensor snapshot per second to local panel clients so the panel itself never needs administrator rights.

## Requirements

### Requirement: Boot-time service
The system SHALL install as a Windows service that runs with system privileges, starts automatically at boot without a user logged on, and needs no UAC prompt or console window.

#### Scenario: Reboot without logon
- **WHEN** the PC boots and nobody has logged on yet
- **THEN** the sensor service is running and reading the hardware

#### Scenario: No visible process
- **WHEN** the service is running
- **THEN** no console, PowerShell or other window belongs to it on the user's desktop

### Requirement: Failure recovery
The service SHALL be restarted by Windows automatically if it stops unexpectedly.

#### Scenario: Service crash
- **WHEN** the service process is terminated unexpectedly
- **THEN** Windows starts it again within 1 minute, and connected panels resume showing live values without being restarted

### Requirement: Snapshot publishing
The service SHALL send every connected client one complete snapshot of all mapped readings once per second. It SHALL send the latest snapshot immediately when a client connects.

#### Scenario: Panel connects
- **WHEN** a panel connects to a running service
- **THEN** it receives a full snapshot within 1 s and a new one about every second after that

#### Scenario: Several panels
- **WHEN** two panel instances are connected at the same time
- **THEN** both receive the same snapshots, and closing one doesn't affect the other

### Requirement: Local read-only access
The sensor channel SHALL accept connections only from processes on the same PC. A connected client SHALL be able to receive snapshots but not to trigger any hardware access or change service settings.

#### Scenario: Remote connection attempt
- **WHEN** a process on another computer tries to open the sensor channel
- **THEN** the connection is refused

#### Scenario: Non-admin local client
- **WHEN** the panel, running as a standard user, connects
- **THEN** the connection succeeds and it receives snapshots

### Requirement: Versioned snapshot format
Each snapshot SHALL carry a protocol version. A client that receives a version it doesn't support SHALL report the mismatch instead of showing wrong values.

#### Scenario: Version mismatch
- **WHEN** a panel built for protocol version 1 receives a version 2 snapshot
- **THEN** the panel shows placeholders and a notice that the panel and service versions don't match

### Requirement: Service logging
The service SHALL write start, stop, mapping problems and hardware errors to a log file in a machine-wide location readable by the user. The log SHALL NOT grow without limit.

#### Scenario: Unmapped sensor
- **WHEN** `sensors.json` maps a tile to an identifier that doesn't exist
- **THEN** the service log records the tile and identifier once, and the service keeps running

#### Scenario: Log size
- **WHEN** the service has run for weeks
- **THEN** its log stays under a few megabytes

### Requirement: User restart right
Installing the service SHALL allow the Windows user it is installed for to query, start and stop this service without administrator rights. It SHALL NOT give that user any other right on the service, or give any right to other standard users.

#### Scenario: Installed user restarts the service
- **WHEN** the user the service was installed for runs `Restart-Service PcStatDisplaySensors` from a non-elevated PowerShell
- **THEN** the service stops and starts again without a UAC prompt

#### Scenario: User can't reconfigure the service
- **WHEN** that user, not elevated, tries to change the service's configuration or delete it
- **THEN** Windows denies access

#### Scenario: Another standard user
- **WHEN** a different standard user on the same PC tries to stop the service
- **THEN** Windows denies access
