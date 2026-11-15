<#
.SYNOPSIS
    Registers (or with -Remove, removes) the "PcStatDisplaySensors" Windows service. Shared by install-service.ps1 and
    the setup program. Run elevated.

.DESCRIPTION
    Registering:
    - stops and deletes an existing service of that name;
    - creates it (LocalSystem, automatic start) for -ServiceExe and sets restart-on-failure;
    - lets the logged-on user (or -User) query, start and stop this one service without elevation, so the panel's
      "Restart sensor service" needs no UAC prompt;
    - starts it, and removes the old elevated "PcStatDisplay" logon task.
    -Remove only stops and deletes the service (waiting until it is gone), so its files can be replaced or deleted.
#>
param(
    [string]$ServiceExe = "",
    # The account allowed to restart the service from the panel (default: the user logged on at the console).
    [string]$User = "",
    [switch]$Remove
)
$ErrorActionPreference = "Stop"
$serviceName = "PcStatDisplaySensors"

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Run this script from an elevated PowerShell (it changes a Windows service)."
}

# Stop and delete an existing service, waiting until it is gone (its process must have exited before its files can be
# replaced).
if (Get-Service $serviceName -ErrorAction SilentlyContinue) {
    Stop-Service $serviceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $serviceName | Out-Null
    for ($i = 0; $i -lt 40 -and (Get-Service $serviceName -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 500 }
    Get-Process PcStatDisplay.Service -ErrorAction SilentlyContinue | Stop-Process -Force
    if ($Remove) { "Service '$serviceName' removed." }
}
if ($Remove) { return }

if (-not $ServiceExe -or -not (Test-Path $ServiceExe)) { throw "Not found: '$ServiceExe' (pass -ServiceExe <path to PcStatDisplay.Service.exe>)." }

New-Service -Name $serviceName -BinaryPathName "`"$ServiceExe`"" -DisplayName "PcStatDisplay Sensor Service" `
    -Description "Reads the PC's hardware sensors and serves them to the PcStatDisplay panel." `
    -StartupType Automatic | Out-Null
# Restart after 5 s, 5 s, then 60 s; reset the failure count after a day.
sc.exe failure $serviceName reset= 86400 actions= restart/5000/restart/5000/restart/60000 | Out-Null

# Let the panel's user restart this one service without elevation: the Interactive Users rights plus start (RP) and
# stop (WP). Never DC/SD/WD/WO (change config, delete, rewrite permissions, take ownership): with those a standard user
# could make the service run their own program as LocalSystem.
$account = if ($User) { $User } else { (Get-CimInstance Win32_ComputerSystem).UserName }
if (-not $account) {
    $account = [Security.Principal.WindowsIdentity]::GetCurrent().Name
    Write-Warning "No user is logged on at the console; giving the restart right to $account (use -User DOMAIN\name for another account)."
}
$sid = ([Security.Principal.NTAccount]$account).Translate([Security.Principal.SecurityIdentifier]).Value
$sddl = (sc.exe sdshow $serviceName | Where-Object { $_.Trim() }) -join ""
$ace = "(A;;CCLCSWRPWPLOCRRC;;;$sid)"
if (-not $sddl.Contains($ace)) {
    $sacl = $sddl.IndexOf("S:")
    $sddl = if ($sacl -ge 0) { $sddl.Insert($sacl, $ace) } else { $sddl + $ace }
    sc.exe sdset $serviceName $sddl | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "sc.exe sdset failed ($LASTEXITCODE) for: $sddl" }
}
"$account can restart the service from the panel without elevation."
Start-Service $serviceName

# Retire the old elevated logon task of the single-app version.
if (Get-ScheduledTask -TaskName "PcStatDisplay" -ErrorAction SilentlyContinue) {
    Unregister-ScheduledTask -TaskName "PcStatDisplay" -Confirm:$false
    "Removed the old 'PcStatDisplay' scheduled task."
}
