<#
.SYNOPSIS
    Registers (or with -Remove, removes) the "PcStatDisplaySensors" Windows service. Shared by install-service.ps1 and
    the setup program. Run elevated.

.DESCRIPTION
    Registering:
    - stops and deletes an existing service of that name, clearing its restart-on-crash actions first so the service
      manager cannot relaunch it while its files are being replaced;
    - creates it (LocalSystem, automatic start) for -ServiceExe and sets restart-on-failure;
    - lets the logged-on user (or -User) query, start and stop this one service without elevation, so the panel's
      "Restart sensor service" needs no UAC prompt;
    - starts it, and removes the old elevated "PcStatDisplay" logon task.
    -Remove only stops and deletes the service (waiting until it is gone), so its files can be replaced or deleted.
    -StopOnly stops the service and waits for its process to exit but keeps the registration, so an upgrade whose files
      cannot be replaced leaves the previous build registered instead of leaving no service at all.
#>
param(
    [string]$ServiceExe = "",
    # The account allowed to restart the service from the panel (default: the user logged on at the console).
    [string]$User = "",
    [switch]$Remove,
    # Stop the service so its files can be replaced, but keep the registration. Used by an upgrade: if the files then
    # cannot be replaced, the machine is left with the previous build registered instead of with no service at all.
    [switch]$StopOnly
)
$ErrorActionPreference = "Stop"
$serviceName = "PcStatDisplaySensors"

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    # Check it with: ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    throw "Run this script from an elevated PowerShell (it changes a Windows service). Use the elevated window you already have, or enable Developer Mode in the Settings app and run: sudo powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`""
}

# Stop an existing service, and with -Remove delete it, waiting until the registration and the process are really gone:
# a process that has not finished dying keeps its files locked, and a copy over those files then fails with "Access is
# denied".
if (Get-Service $serviceName -ErrorAction SilentlyContinue) {
    # Drop the restart-on-crash actions before anything is stopped here, so the service manager cannot relaunch the
    # service while this script is still replacing its files - that is how two instances ended up running at once.
    try { sc.exe failure $serviceName reset= 0 actions= | Out-Null } catch { }
    Stop-Service $serviceName -Force -ErrorAction SilentlyContinue
    if (-not $StopOnly) {
        sc.exe delete $serviceName | Out-Null
        for ($i = 0; $i -lt 40 -and (Get-Service $serviceName -ErrorAction SilentlyContinue); $i++) { Start-Sleep -Milliseconds 500 }
    }
    # Anything still running ignored the stop request. Killing it counts as a crash to the service's own crash ledger,
    # which disables the GPU tiles after two such kills; say so instead of doing it silently.
    $strays = @(Get-Process PcStatDisplay.Service -ErrorAction SilentlyContinue)
    if ($strays.Count) {
        $pids = @($strays.Id)
        $strays | Stop-Process -Force
        "Warning: forced $($strays.Count) leftover service process(es) down."
        # A process stuck inside a hardware call can take seconds to die, and its files stay locked until it is gone.
        for ($i = 0; $i -lt 60; $i++) {
            if (-not (Get-Process -Id $pids -ErrorAction SilentlyContinue)) { break }
            Start-Sleep -Milliseconds 500
        }
        $still = @(Get-Process -Id $pids -ErrorAction SilentlyContinue)
        if ($still.Count) { "Warning: process(es) $($still.Id -join ', ') are still running; its files cannot be replaced yet." }
        $resetExe = if ($ServiceExe) { $ServiceExe } else { Join-Path $env:ProgramFiles "PcStatDisplay\Service\PcStatDisplay.Service.exe" }
        "If the panel now shows the GPU tiles disabled, clear that with: & `"$resetExe`" --reset-crash-guard"
    }
    if ($Remove) { "Service '$serviceName' removed." }
    if ($StopOnly) { "Service '$serviceName' stopped; the registration is kept until the new files are in place." }
}
if ($Remove -or $StopOnly) { return }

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
