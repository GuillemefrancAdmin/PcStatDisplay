# Spec Delta

## Purpose

Makes the panel run as a dedicated display: it starts elevated at logon and fills the small 1280×400 monitor in a borderless window that stays out of the taskbar.

## ADDED Requirements

### Requirement: Administrator elevation
The app SHALL declare that it requires administrator rights, so Windows always starts it elevated.

#### Scenario: Launch from Explorer
- **WHEN** the user double-clicks the executable
- **THEN** Windows shows a UAC prompt and the app runs elevated

### Requirement: Target monitor placement
On start, the system SHALL find the monitor whose bounds are 1280×400 and size and place the window to cover exactly that monitor.

#### Scenario: Small monitor present
- **WHEN** a 1280×400 monitor is connected next to the main monitor
- **THEN** the panel window opens on that monitor, at its origin, covering all of it

#### Scenario: Small monitor absent
- **WHEN** no monitor has 1280×400 bounds
- **THEN** the window opens at 1280×400 on the primary monitor, so the panel can still be seen

### Requirement: Dedicated window chrome
The panel window SHALL be borderless and non-resizable, and SHALL have no taskbar entry.

#### Scenario: Window appearance
- **WHEN** the panel is showing
- **THEN** it has no title bar, border or taskbar button, and only the panel content is visible

### Requirement: Logon autostart
The system SHALL be startable at user logon by a scheduled task named "PcStatDisplay" that runs with highest privileges and a 15-second delay, so no UAC prompt appears.

#### Scenario: Reboot
- **WHEN** the user logs on after a reboot
- **THEN** the panel appears on the 1280×400 monitor about 15 s after logon, without a UAC prompt

### Requirement: Legacy task handover
Disabling the existing "AIDA64 SensorPanel" and "AIDA64 Peak Helper" scheduled tasks SHALL happen only after the new panel is verified and the user explicitly confirms.

#### Scenario: User declines
- **WHEN** the user is offered the option to disable the AIDA64 tasks and declines
- **THEN** both AIDA64 tasks stay enabled and unchanged
