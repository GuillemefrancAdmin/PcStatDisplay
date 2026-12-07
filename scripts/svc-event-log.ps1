<#
.SYNOPSIS
    Dumps every Windows Event Log record that mentions the PcStatDisplay sensor service, so service crashes,
    hangs and Service Control Manager restarts can be lined up against service.log.

.DESCRIPTION
    Run from an elevated PowerShell (the Application and System logs are readable without elevation, but
    some providers are not). Output goes to stdout; pipe it to a file if you want to keep it.
#>
param(
    [int]$Days = 40,
    [string]$ServiceName = 'PcStatDisplaySensors'
)

$ErrorActionPreference = 'SilentlyContinue'
$since = (Get-Date).AddDays(-$Days)

function Dump([string] $title, [array] $events) {
    Write-Output ""
    Write-Output "=== $title ($($events.Count)) ==="
    foreach ($e in $events) {
        Write-Output ("[{0}] {1} / level {2} / id {3}" -f $e.TimeCreated, $e.Provider.Name, $e.Level, $e.Id)
        Write-Output (($e.Message -replace '\s+', ' '))
        Write-Output '---'
    }
}

# 1. Service Control Manager: starts, stops, failures and the restart actions it scheduled.
$scm = @( Get-WinEvent -FilterHashtable @{ LogName = 'System'; StartTime = $since } -ErrorAction SilentlyContinue |
    Where-Object { $_.Message -match 'PcStatDisplay' } )
Dump 'System log (Service Control Manager and friends)' $scm

# 2. Crash / hang reporters: application errors, hangs, .NET runtime faults.
$crash = @( Get-WinEvent -FilterHashtable @{ LogName = 'Application'; StartTime = $since } -ErrorAction SilentlyContinue |
    Where-Object { $_.Message -match 'PcStatDisplay' } )
Dump 'Application log' $crash

# 3. Anything else that names the service or its executable.
$other = @( Get-WinEvent -FilterHashtable @{ StartTime = $since } -ErrorAction SilentlyContinue |
    Where-Object { $_.Message -match 'PcStatDisplay' -and $_.Provider.Name -ne 'Service Manager' } |
    Select-Object -First 60 )
Dump 'Other providers' $other
