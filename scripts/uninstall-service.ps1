<#
.SYNOPSIS
    Removes PcStatDisplay: stops and deletes the "PcStatDisplaySensors" service, removes the panel's logon entry and
    deletes "C:\Program Files\PcStatDisplay". Run from an elevated PowerShell.

.PARAMETER KeepConfig
    Copy the installed sensors.json to the current folder before deleting, so a reinstall can reuse it.
#>
param(
    [string]$InstallDir = (Join-Path $env:ProgramFiles "PcStatDisplay"),
    [switch]$KeepConfig
)
$ErrorActionPreference = "Stop"
$serviceName = "PcStatDisplaySensors"

$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw "Run this script from an elevated PowerShell (it removes a Windows service)."
}

if (Get-Service $serviceName -ErrorAction SilentlyContinue) {
    Stop-Service $serviceName -Force -ErrorAction SilentlyContinue
    sc.exe delete $serviceName | Out-Null
    "Service '$serviceName' removed."
}
Get-Process PcStatDisplay, PcStatDisplay.Service -ErrorAction SilentlyContinue | Stop-Process -Force

$run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
if ((Get-ItemProperty $run).PSObject.Properties.Name -contains "PcStatDisplay") {
    Remove-ItemProperty $run -Name "PcStatDisplay"
    "Logon entry removed."
}

$map = Join-Path $InstallDir "Service\sensors.json"
if ($KeepConfig -and (Test-Path $map)) {
    Copy-Item $map (Join-Path (Get-Location) "sensors.json") -Force
    "Kept sensors.json in $(Get-Location)."
}
if (Test-Path $InstallDir) {
    Start-Sleep -Milliseconds 500
    Remove-Item $InstallDir -Recurse -Force
    "Deleted $InstallDir."
}
"Logs are left in $env:ProgramData\PcStatDisplay and $env:LOCALAPPDATA\PcStatDisplay."
