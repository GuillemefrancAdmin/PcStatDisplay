<#
.SYNOPSIS
    Installs PcStatDisplay: the "PcStatDisplaySensors" Windows service (hardware sensors, LocalSystem, automatic start)
    and the panel (normal user app, started at logon through the HKCU Run key).

.DESCRIPTION
    Run from an elevated PowerShell after publishing:
        dotnet publish src/PcStatDisplay.Service -p:PublishProfile=FolderProfile
        dotnet publish src/PcStatDisplay -p:PublishProfile=FolderProfile
        .\scripts\install-service.ps1

    - Copies publish\Service and publish\Panel to "C:\Program Files\PcStatDisplay" (admin-only folder: a LocalSystem
      service must not run from a folder the user can write to). An installed sensors.json is kept; the first install
      takes publish\Service\sensors.json; -Config <path> installs that file instead.
    - Registers the service (automatic start, LocalSystem, restarts on failure) and starts it.
    - Lets the logged-on user (or -User) query, start and stop this one service without elevation, so the panel's
      "Restart sensor service" works without a UAC prompt. No right to reconfigure or delete it.
    - Removes the old elevated "PcStatDisplay" logon task and sets the per-user Run entry for the panel.
    Re-running upgrades in place.
#>
param(
    [string]$PublishDir = (Join-Path $PSScriptRoot "..\publish"),
    [string]$InstallDir = (Join-Path $env:ProgramFiles "PcStatDisplay"),
    # Panel switches for the logon entry, e.g. "--topmost".
    [string]$PanelArgs = "",
    # A sensors.json to install instead (e.g. the copy saved by uninstall-service.ps1 -KeepConfig).
    [string]$Config = "",
    # The account allowed to restart the service from the panel (default: the user logged on at the console).
    [string]$User = ""
)
$ErrorActionPreference = "Stop"
$serviceName = "PcStatDisplaySensors"

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Run this script from an elevated PowerShell (it installs a Windows service)."
}
$srcService = Join-Path $PublishDir "Service"
$srcPanel = Join-Path $PublishDir "Panel"
foreach ($f in (Join-Path $srcService "PcStatDisplay.Service.exe"), (Join-Path $srcPanel "PcStatDisplay.exe")) {
    if (-not (Test-Path $f)) { throw "Not found: $f. Publish both projects first (see Get-Help $PSCommandPath)." }
}
$dstService = Join-Path $InstallDir "Service"
$dstPanel = Join-Path $InstallDir "Panel"
$exe = Join-Path $dstService "PcStatDisplay.Service.exe"
$panelExe = Join-Path $dstPanel "PcStatDisplay.exe"

# 1. Stop and remove the service, and close the panels, so their files can be replaced.
& (Join-Path $PSScriptRoot "register-service.ps1") -Remove
Get-Process PcStatDisplay -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

# 2. Copy, keeping an installed sensors.json.
$keptMap = $null
$installedMap = Join-Path $dstService "sensors.json"
if ($Config) {
    if (-not (Test-Path $Config)) { throw "Not found: $Config" }
    $keptMap = Join-Path $env:TEMP "PcStatDisplay-sensors.json"
    Copy-Item $Config $keptMap -Force
}
elseif (Test-Path $installedMap) {
    $keptMap = Join-Path $env:TEMP "PcStatDisplay-sensors.json"
    Copy-Item $installedMap $keptMap -Force
}
foreach ($d in $dstService, $dstPanel) {
    if (Test-Path $d) { Remove-Item $d -Recurse -Force }
    New-Item -ItemType Directory -Force $d | Out-Null
}
Copy-Item (Join-Path $srcService "*") $dstService -Recurse -Force
Copy-Item (Join-Path $srcPanel "*") $dstPanel -Recurse -Force
if ($keptMap) {
    Move-Item $keptMap $installedMap -Force
    if ($Config) { "Installed sensors.json from $Config." } else { "Kept the installed sensors.json." }
}

# 3. Register and start the service (automatic start, restart on failure, the panel user's restart right).
$registerArgs = @{ ServiceExe = $exe }
if ($User) { $registerArgs.User = $User }
& (Join-Path $PSScriptRoot "register-service.ps1") @registerArgs

# 4. Start the panel at logon as a normal user process.
$run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
Set-ItemProperty $run -Name "PcStatDisplay" -Value ("`"$panelExe`" $PanelArgs").Trim()

$svc = Get-Service $serviceName
"Service '{0}': {1}, {2}" -f $svc.Name, $svc.Status, $svc.StartType
"Panel starts at logon: {0}" -f (Get-ItemProperty $run).PcStatDisplay
"Start it now (as yourself, not from this elevated shell): explorer.exe `"$panelExe`""
