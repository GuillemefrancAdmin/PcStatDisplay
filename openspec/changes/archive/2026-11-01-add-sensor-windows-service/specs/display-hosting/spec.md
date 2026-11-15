# Spec Delta

## ADDED Requirements

### Requirement: Standard-user execution
The panel SHALL run with the user's normal rights and SHALL NOT request administrator elevation. All hardware access goes through the sensor service.

#### Scenario: Launch from Explorer
- **WHEN** the user double-clicks the panel executable
- **THEN** the panel opens without a UAC prompt

#### Scenario: Restart the panel
- **WHEN** the user closes and reopens the panel while the sensor service is running
- **THEN** live values appear within about 1 s, and no driver or service is restarted

## MODIFIED Requirements

### Requirement: Logon autostart
The panel SHALL start automatically when the user logs on, as a normal user process without elevation and without a UAC prompt.

#### Scenario: Reboot
- **WHEN** the user logs on after a reboot
- **THEN** the panel appears on the 1280×400 monitor shortly after logon, without a UAC prompt, and shows live values as soon as the sensor service is running

## REMOVED Requirements

### Requirement: Administrator elevation
**Reason**: Hardware access moves to the sensor service, so the panel no longer needs administrator rights.
**Migration**: Install the sensor service with `scripts/install-service.ps1`. The panel's manifest becomes `asInvoker`, and the elevated "PcStatDisplay" scheduled task is replaced by a per-user logon start.
