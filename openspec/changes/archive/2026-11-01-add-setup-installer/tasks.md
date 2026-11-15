# Tasks

## 1. Build prerequisites

- [x] 1.1 Install Inno Setup 6 on the build machine (`winget install JRSoftware.InnoSetup`). Verify that `ISCC.exe` runs and prints its version
- [x] 1.2 Pick the PawnIO.Setup release matching the installed driver (2.2.0), and confirm two things from its release page, readme or source:
  - that its license allows redistributing the installer;
  - its silent-install switch.

  Record the version, download URL, SHA-256 and switch in `build-setup.ps1`. Verify by reading the license, and by running the downloaded installer's help/usage output. Stop and ask if redistribution isn't allowed
- [x] 1.3 Add `Directory.Build.props` with `<Version>1.0.0</Version>` and add `installer/redist/` to `.gitignore`. Verify that the published `PcStatDisplay.exe` and `PcStatDisplay.Service.exe` report file version 1.0.0

## 2. Shared service registration

- [x] 2.1 Move the service steps of `install-service.ps1` into `scripts/register-service.ps1 -ServiceExe <path> [-User] [-Remove]`:
  - stop and delete;
  - create;
  - failure actions;
  - the ACE;
  - start;
  - remove the old task.

  `-Remove` only stops and deletes. Make `install-service.ps1` call it. Verify by running `install-service.ps1` elevated, then checking that:
  - the service is Running and Automatic;
  - `sc.exe qfailure` shows the restart actions;
  - `sc.exe sdshow` has exactly one user ACE;
  - a non-elevated `Restart-Service` works;
  - the README's install and uninstall commands still run as written.

## 3. Installer script

- [x] 3.1 Write `installer/PcStatDisplay.iss` with the setup basics: AppId, name, version from `/DAppVersion`, `{commonpf64}\PcStatDisplay`, admin, no folder page, output name `PcStatDisplay-Setup-<v>`, and the [Files] layout with `sensors.json` set to `onlyifdoesntexist`. Verify that it compiles with ISCC and that `innounp`, or an install to a test folder, shows the expected files
- [x] 3.2 Add `PrepareToInstall`: stop the service and end every panel, then the .NET check, the winget install, the download fallback and the abort message (design Decision 2), then the PawnIO check and its silent install (Decision 3). Verify on this PC that, with both already installed, setup skips both steps (setup log shows "already installed") and downloads nothing
- [ ] 3.3 Add `[Run]`: run `register-service.ps1` hidden, write the Run value as the original user, with `--topmost` when that task is ticked, and the two finish-page options (Decision 7). Verify by running setup.exe over the current developer install:
  - the service is Running and Automatic with one user ACE;
  - `sensors.json` still has the `"Ethernet"` pin;
  - the Run value is correct, with and without the top-most task;
  - "Start the panel now" opens an unelevated panel with live values;
  - "Show this computer's sensor list" opens the dump in Notepad.
- [x] 3.4 Add the uninstall: `[UninstallRun]` (`register-service.ps1 -Remove`, end the panels, remove the Run value) and `[UninstallDelete]` of `{app}`. Verify by uninstalling from Settings â†’ Apps, then checking that:
  - the service is gone;
  - the Run value is gone;
  - the folder is gone;
  - PawnIO, the .NET runtime and the logs remain.

  Then reinstall with setup.exe and check everything is back

## 4. Build script and docs

- [x] 4.1 Write `scripts/build-setup.ps1`: find ISCC (or explain how to install it), publish both projects, download the pinned PawnIO installer and check its SHA-256 (fail on mismatch), then compile to `artifacts\setup\`. Verify that a clean run produces `PcStatDisplay-Setup-1.0.0.exe`, and that a tampered `installer\redist\PawnIO_setup.exe` makes the build fail
- [x] 4.2 Add an "Install on a new computer" section to the README:
  - building with `build-setup.ps1`;
  - running setup.exe, including the SmartScreen "More info â†’ Run anyway" step;
  - silent install (`/VERYSILENT /SUPPRESSMSGBOXES /TASKS=topmost`);
  - remapping `sensors.json` from the sensor list on different hardware;
  - uninstalling.

  Keep the developer `install-service.ps1` section as "Developer install". Verify that every new command runs as written

## 5. Fresh-computer checks

- [x] 5.1 Silent install and upgrade on this PC: run `setup.exe /VERYSILENT /SUPPRESSMSGBOXES` over the installed copy. Verify that the exit code is 0, the service is running, and `sensors.json` and the panel layout are unchanged
- [x] 5.2 The .NET missing path: run the setup's .NET check against a fake missing runtime, by building a test-only setup with the detection folder pointed somewhere that doesn't exist. Verify that the winget path runs and logs success, and that blocking winget makes it fall back to the download page. A setup that can't reach either must abort with the message and leave no files
- [ ] 5.3 Clean-machine install. The preferred place is Windows Sandbox: it isn't enabled here, so ask the user before enabling the optional feature, which needs a reboot. Otherwise use the user's new computer. Verify that setup installs .NET and PawnIO and that the service runs. In Sandbox the hardware readings may stay "--"; on real hardware the panel shows live values after logon

## Workflow follow-up

- Archive the change with `/opsx:archive` once the tasks are verified.
