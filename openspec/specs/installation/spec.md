# installation Specification

## Purpose

Gets PcStatDisplay onto a computer and off it again through a single setup program: prerequisites, the sensor service, the panel's logon start, upgrades and uninstall, without a developer toolchain.

## Requirements

### Requirement: Single setup program
The project SHALL produce one setup executable that installs PcStatDisplay on a Windows 11 x64 computer with nothing installed beforehand. It SHALL ask for administrator rights once, at start, and SHALL NOT need the .NET SDK, the source code or a PowerShell session.

#### Scenario: Fresh computer
- **WHEN** the user runs the setup program on a computer that has never had PcStatDisplay, .NET 10 or PawnIO, and accepts the UAC prompt
- **THEN** the sensor service is installed and running and the panel starts at the next logon, with no further UAC prompt

### Requirement: .NET runtime prerequisite
The setup program SHALL detect whether the .NET 10 Desktop Runtime (x64) is installed and SHALL install it when missing, before installing PcStatDisplay. It SHALL try winget first, then Microsoft's direct download. If both fail, it SHALL stop with a message naming the runtime and where to get it, leaving the computer unchanged.

#### Scenario: Runtime missing
- **WHEN** the .NET 10 Desktop Runtime is not installed
- **THEN** setup installs it, then continues, and the installed panel and service start

#### Scenario: Runtime present
- **WHEN** the .NET 10 Desktop Runtime is already installed
- **THEN** setup skips that step without downloading anything

#### Scenario: No internet
- **WHEN** the runtime is missing and neither winget nor the download can reach the internet
- **THEN** setup stops with a message naming the .NET 10 Desktop Runtime and its download page, and installs nothing

### Requirement: PawnIO prerequisite
The setup program SHALL contain the PawnIO driver's official installer. It SHALL run it when PawnIO is not installed and SHALL leave an existing PawnIO untouched. If the PawnIO install fails, setup SHALL continue and SHALL say that the CPU, motherboard and fan readings will show "--" until PawnIO is installed.

#### Scenario: PawnIO missing
- **WHEN** PawnIO is not installed
- **THEN** setup installs it without needing the internet, and after setup the CPU temperature tile shows a value

#### Scenario: PawnIO present
- **WHEN** PawnIO is already installed
- **THEN** setup doesn't run the PawnIO installer

### Requirement: Installed layout and service registration
The setup program SHALL install both programs under `C:\Program Files\PcStatDisplay` and SHALL register the sensor service exactly as the developer install script does: automatic start, restart on failure, and the restart right for the user who ran setup. It SHALL add the panel to that user's logon start, without elevation.

#### Scenario: After install
- **WHEN** setup completes
- **THEN** `PcStatDisplaySensors` is Running and Automatic, its recovery actions restart it, the user can restart it from the panel without a UAC prompt, and the panel's logon entry exists for that user

#### Scenario: Keep the panel on top
- **WHEN** the user ticks "Keep the panel above other windows" during setup
- **THEN** the panel's logon entry starts it with `--topmost`

### Requirement: Finish options
The setup program's last page SHALL offer to start the panel now, as the user and not elevated, and to open the list of this computer's sensors, so the user can adapt `sensors.json` to different hardware.

#### Scenario: Start now
- **WHEN** "Start the panel now" is ticked and the user clicks Finish
- **THEN** the panel opens, without elevation, showing live values

#### Scenario: Sensor list
- **WHEN** "Show this computer's sensor list" is ticked and the user clicks Finish
- **THEN** the sensor list is generated and opened in a text editor

### Requirement: Upgrade in place
Running a newer setup program over an existing installation SHALL replace the programs and keep the installed `sensors.json` and the panel's saved layout. Running setup over an installation made by the developer install script SHALL take it over the same way.

#### Scenario: Upgrade keeps settings
- **WHEN** the user has edited `sensors.json` and locked the panel on a monitor, then runs a newer setup program
- **THEN** after setup the edited mapping is still in use, and the panel starts locked at the same place

### Requirement: Uninstall
PcStatDisplay SHALL appear in Windows' installed apps with its version. Uninstalling SHALL stop and delete the sensor service, remove the panel's logon entry and close a running panel, and delete the program folder. It SHALL leave the .NET runtime, PawnIO and the log files installed.

#### Scenario: Uninstall
- **WHEN** the user uninstalls PcStatDisplay from Settings → Apps
- **THEN** the service no longer exists, no panel starts at the next logon, `C:\Program Files\PcStatDisplay` is gone, and PawnIO is still installed
