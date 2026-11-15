<#
.SYNOPSIS
    Disables (never deletes) the "AIDA64 SensorPanel" and "AIDA64 Peak Helper" logon tasks, after confirmation.

.DESCRIPTION
    Run only once PcStatDisplay has been verified. Asks before changing anything. To roll back:
        Enable-ScheduledTask -TaskName "AIDA64 SensorPanel"; Enable-ScheduledTask -TaskName "AIDA64 Peak Helper"
        .\scripts\uninstall-service.ps1
    Run from an elevated PowerShell (the SensorPanel task runs with highest privileges).
#>
$ErrorActionPreference = "Stop"
$names = @("AIDA64 SensorPanel", "AIDA64 Peak Helper")

$tasks = foreach ($n in $names) { Get-ScheduledTask -TaskName $n -ErrorAction SilentlyContinue }
if (-not $tasks) {
    "Neither AIDA64 task exists; nothing to do."
    return
}
$tasks | ForEach-Object { "  {0}  [{1}]" -f $_.TaskName, $_.State }

$answer = Read-Host "Disable these tasks? They are kept and can be re-enabled later. [y/N]"
if ($answer -notmatch '^(y|yes)$') {
    "No changes made."
    return
}
foreach ($t in $tasks) {
    Disable-ScheduledTask -TaskName $t.TaskName -TaskPath $t.TaskPath | Out-Null
}
$names | ForEach-Object { Get-ScheduledTask -TaskName $_ -ErrorAction SilentlyContinue } |
    ForEach-Object { "  {0}  [{1}]" -f $_.TaskName, $_.State }
"AIDA64 itself keeps running until you close it or log off."
