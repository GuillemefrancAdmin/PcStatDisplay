# Proposal

## Why

Setting PcStatDisplay up on a new computer today takes a developer's toolchain and a checklist:
- install the .NET 10 SDK and PawnIO by hand;
- clone the repo and publish both projects;
- run `install-service.ps1` from an elevated PowerShell.

One `setup.exe` that does all of that, and that removes cleanly from Apps & Features, makes a reinstall or a new PC a
two-minute job.

## What Changes

- New `setup.exe` (`PcStatDisplay-Setup-<version>.exe`), a standard Windows installer wizard that asks for
  administrator rights once:
  - **Prerequisites:**
    - Installs the .NET 10 Desktop Runtime if it is missing, through winget, with a direct download from Microsoft as
      the fallback.
    - Installs the PawnIO driver from its official installer, which is bundled inside setup.exe, if it is missing.
  - **Install:** copies the service and panel to `C:\Program Files\PcStatDisplay`, then registers the sensor service.
    The service gets automatic start, restart-on-failure and the panel user's restart right, the same as
    `install-service.ps1`.
  - **Logon start:** adds the panel to the user's logon start, with an option to keep it above other windows.
  - **Finish page:** offers to start the panel now, and to open the sensor list, so a computer with different hardware
    can be remapped in `sensors.json`.
  - **Upgrade:** running a newer setup.exe upgrades in place and keeps the installed `sensors.json` and the panel's
    saved layout.
- An "Uninstall" entry in Apps & Features that stops and removes the service, the logon start and the program
  folder. It leaves PawnIO, the .NET runtime and the logs in place.
- `scripts/build-setup.ps1` publishes both projects, fetches the pinned PawnIO installer and checks its hash, then
  compiles setup.exe with Inno Setup.
- The service registration steps of `install-service.ps1` move into a shared script, `register-service.ps1`, used by
  both the developer install and setup.exe. The behaviour of `install-service.ps1` doesn't change.

## Capabilities

### New Capabilities

- `installation`: how PcStatDisplay is installed, upgraded and removed on a computer through the setup program:
  prerequisites, install location, service registration, logon start, upgrade and uninstall.

### Modified Capabilities

None. The sensor service, the panel and the restart right behave exactly as specified today. Only how they get onto a
computer changes.

## Impact

- **New files:**
  - `installer/PcStatDisplay.iss` (the Inno Setup script)
  - `scripts/build-setup.ps1`
  - `scripts/register-service.ps1`
  - `installer/redist/` (downloaded at build time and git-ignored)
- **Changed:** `scripts/install-service.ps1` calls `register-service.ps1`. Both projects get a `<Version>`, so the
  installer and Apps & Features show it.
- **Build machine:** needs Inno Setup 6 (`winget install JRSoftware.InnoSetup`). The target computer needs nothing
  beforehand.
- **Output:** `artifacts/setup/PcStatDisplay-Setup-<version>.exe`, about 10 MB, mostly the PawnIO installer and the
  two programs.
- **Not signed:** setup.exe has no code signature, so Windows SmartScreen will warn on first run ("More info" → "Run
  anyway").
- **Hardware mapping:** the bundled `sensors.json` maps this PC's hardware. On a different motherboard or GPU, tiles
  show `--` until it is remapped with the sensor list.
