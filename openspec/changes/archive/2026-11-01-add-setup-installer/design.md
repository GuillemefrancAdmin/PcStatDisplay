# Design

## Context

- **Installing today:** `scripts/install-service.ps1`, run elevated after `dotnet publish` of both projects. It:
  - stops and deletes any existing service, and kills running panels;
  - copies `publish\{Service,Panel}` to `C:\Program Files\PcStatDisplay`, keeping an installed `sensors.json`, or
    `-Config` to supply one;
  - creates the service with automatic start;
  - sets the restart-on-failure actions (`sc.exe failure`);
  - inserts the panel user's ACE (`sc.exe sdset`);
  - starts the service;
  - removes the old "PcStatDisplay" task;
  - sets `HKCU\...\Run\PcStatDisplay` (with `-PanelArgs`).
- **Uninstalling today:** `scripts/uninstall-service.ps1`.
- **Builds:** both programs are framework-dependent (`SelfContained=false`, win-x64), so the target needs the
  .NET 10 Desktop Runtime. That runtime includes the base .NET runtime the service needs. On this PC it is installed as
  "Microsoft Windows Desktop Runtime - 10.0.14 (x64)", under
  `C:\Program Files\dotnet\shared\Microsoft.WindowsDesktop.App\10.*`.
- **PawnIO** (installed here by winget, version 2.2.0) shows up as:
  - a `PawnIO` kernel service (`HKLM\SYSTEM\CurrentControlSet\Services\PawnIO`);
  - an uninstall entry `PawnIO` with `"C:\Program Files\PawnIO\uninstall.exe" -uninstall`.
- **Versions:** neither project sets a version.
- **Build machine:** Inno Setup isn't installed; winget is available.

## Goals / Non-Goals

**Goals:**
- One unsigned `setup.exe` built by one script.
- A standard wizard with sensible defaults (no install-folder page) that also works silently
  (`/VERYSILENT /SUPPRESSMSGBOXES`).
- The same service registration as the developer script, by sharing its code.

**Non-Goals:**
- Code signing.
- Auto-update.
- ARM64.
- Per-user (non-admin) installs.
- Detecting hardware and writing a matching `sensors.json` automatically. Setup only offers the sensor list.
- Uninstalling PawnIO or .NET.

## Decisions

### 1. Inno Setup 6

- The script is `installer/PcStatDisplay.iss`, compiled with `ISCC.exe`.
- What Inno Setup provides out of the box:
  - a single setup.exe with a wizard and an uninstaller registered in Apps & Features;
  - upgrade in place by `AppId`;
  - `PrepareToInstall`, which can abort before any file is copied;
  - a built-in download page with progress, used for the .NET fallback;
  - `runasoriginaluser` for steps that must run as the user rather than elevated;
  - silent switches.
- *Alternative:* WiX v4/v5, with an MSI plus a Burn bundle for prerequisites. It is heavier to author for a one-person
  tool, and an MSI's service and custom-action model duplicates what our script already does. Rejected.
- *Alternative:* a self-written .NET bootstrapper. It would need its own UI, its own uninstaller and its own Apps &
  Features registration. Rejected.

### 2. .NET 10 Desktop Runtime: detect, winget, then direct download

- **Detect:** any folder matches `{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*`. That is the same
  test the .NET host uses, and it needs no `dotnet.exe`.
- **Install,** in `PrepareToInstall`, before any file is copied:
  1. `winget install --id Microsoft.DotNet.DesktopRuntime.10 -e --silent --scope machine --accept-package-agreements --accept-source-agreements`.
     winget is resolved through `{localappdata}\Microsoft\WindowsApps\winget.exe`, then `PATH`.
  2. If winget is missing, fails, or the folder still isn't there: download
     `https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe` with Inno's download page, then run it with
     `/install /quiet /norestart`.
  3. Check the folder again. If it is still missing, return the error text, which aborts setup with nothing changed:
     "PcStatDisplay needs the .NET 10 Desktop Runtime (x64): https://dotnet.microsoft.com/download/dotnet/10.0".
- *Alternative:* bundling the runtime installer (about 60 MB). The user chose a small framework-dependent build with
  an online runtime install.

### 3. PawnIO: bundled official installer, pinned and hash-checked at build time

- `build-setup.ps1` downloads `PawnIO_setup.exe` for a pinned release from `github.com/namazso/PawnIO.Setup`. The
  version and SHA-256 are constants in the script; a mismatch fails the build.
  - The file goes to `installer/redist/`, which is git-ignored, and is compiled into setup.exe.
  - The license text is installed beside the programs.
  - Task 1.2 confirms that the license allows redistribution, before anything ships.
- **Detect:** the registry key `HKLM\SYSTEM\CurrentControlSet\Services\PawnIO` exists.
- **Install:** in `PrepareToInstall`, after .NET and before the service is registered, so the service finds the
  driver on its first start.
  - It runs with PawnIO's silent switch. Task 1.2 confirms the switch from the installer's help or source.
  - If the install fails, the error goes to the log and a message is queued for the finish page. Setup continues,
    because the panel still works without the CPU and board readings.
- *Alternative:* winget at install time. The user chose bundling so this works offline.

### 4. Shared `register-service.ps1` (service only)

- The service steps of `install-service.ps1` move into `scripts/register-service.ps1 -ServiceExe <path> [-User]
  [-Remove]`:
  - stop and delete any existing service;
  - create the service;
  - set the failure actions;
  - insert the ACE (console user, or `-User`);
  - start the service;
  - remove the old task.
- `-Remove` stops and deletes the service. The uninstaller uses it.
- `install-service.ps1` keeps the copying, `-Config` and the HKCU Run key, and calls `register-service.ps1` for the
  service part. Its observable behaviour doesn't change.
- setup.exe installs `register-service.ps1` to `{app}` and runs it hidden from `[Run]`:
  `powershell.exe -NoProfile -ExecutionPolicy Bypass -File "{app}\register-service.ps1" -ServiceExe "{app}\Service\PcStatDisplay.Service.exe"`.
- *Alternative:* re-implementing the steps in Inno Pascal. That would mean two copies of the security-sensitive ACE
  logic. Rejected.

### 5. Files, upgrade and uninstall

- **Before copying,** `PrepareToInstall` stops `PcStatDisplaySensors` (waiting up to 20 s) and ends every
  `PcStatDisplay.exe`, so files can be replaced. This also covers a developer install at the same path, so setup can
  take it over.
- **[Files]:**
  - `publish\Service\*` → `{app}\Service`, except `sensors.json`.
  - `publish\Service\sensors.json` uses `onlyifdoesntexist`, so an edited mapping survives upgrades.
  - `publish\Panel\*` → `{app}\Panel`.
  - `register-service.ps1` and the PawnIO license go to `{app}`.
- `AppId` is a fixed GUID, `DefaultDirName={commonpf64}\PcStatDisplay`, `DisableDirPage=yes` and
  `PrivilegesRequired=admin`.
  - The panel's layout lives in `%LocalAppData%` and is never touched.
- **Uninstall,** through `[UninstallRun]`:
  1. `register-service.ps1 -Remove`, with a wait;
  2. `taskkill /F /IM PcStatDisplay.exe`;
  3. remove the HKCU Run value;
  4. `[UninstallDelete]` removes `{app}` entirely, including `sensors.json`.
  - ProgramData and LocalAppData logs stay.

### 6. Logon entry as the original user

- The Run value is written by a `[Run]` step with `runasoriginaluser`:
  `reg.exe add HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v PcStatDisplay /d "\"{app}\Panel\PcStatDisplay.exe\" [--topmost]" /f`.
  - So it lands in the hive of the user who started setup, even if a different admin account approved the UAC
    prompt.
- The "Keep the panel above other windows" task adds `--topmost`.
- The uninstaller removes the value from the hive it runs in. That is the same user in the normal case, where a user
  who is an administrator approves their own prompt.

### 7. Finish page

- **"Start the panel now":** `postinstall nowait runasoriginaluser skipifsilent`, so it starts unelevated.
- **"Show this computer's sensor list":** `postinstall skipifsilent`, unchecked by default.
  - It runs `{app}\Service\PcStatDisplay.Service.exe --dump` elevated and hidden, waiting for it. The dump works while
    the service runs.
  - It then opens `{app}\Service\sensors-dump.txt` in Notepad as the original user.

### 8. Version and build script

- `Directory.Build.props` at the repo root sets `<Version>1.0.0</Version>` for all projects.
- `build-setup.ps1`:
  1. Reads the version from that file.
  2. Checks that ISCC exists, and says how to install it if not.
  3. Publishes both projects (FolderProfile).
  4. Ensures the PawnIO installer is present and its hash matches.
  5. Runs `ISCC /DAppVersion=<v> /O"artifacts\setup" installer\PcStatDisplay.iss`.
- The output is `artifacts\setup\PcStatDisplay-Setup-<v>.exe`.

## Risks / Trade-offs

- [SmartScreen and antivirus warnings for an unsigned installer that contains a kernel-driver installer] → The README
  explains "More info → Run anyway". Signing is out of scope.
- [PawnIO's silent switch or license terms differ from what we expect] → Task 1.2 checks both before anything else is
  built. If redistribution isn't allowed, we stop and come back to the user with the winget option.
- [winget isn't usable from an elevated setup on a brand-new PC, before App Installer has updated] → The direct
  download fallback doesn't depend on winget.
- [The aka.ms link changes] → It is Microsoft's documented evergreen link. Failure ends in a clear message naming the
  runtime, with nothing installed.
- [A standard user approves UAC with another admin account] → The logon entry still goes to the right user (decision
  6), and the ACE targets the console user. Uninstall may leave that user's Run value behind, which only makes a
  missing exe fail silently at logon. This is documented.
- [Uninstalling while the service is mid-poll] → `-Remove` waits for Stopped before the files are deleted. Anything
  still locked is deleted at the next reboot, which Inno handles.

## Migration Plan

1. Build `PcStatDisplay-Setup-1.0.0.exe`.
2. On this PC, run it over the current developer install. It takes the install over, keeps `sensors.json` and the
   layout, and adds the Apps & Features entry.
3. From then on, upgrade by running a newer setup.exe. `install-service.ps1` stays for development.
4. Rollback: uninstall from Settings → Apps, then run `install-service.ps1`.
