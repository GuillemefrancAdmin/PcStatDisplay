<#
.SYNOPSIS
    Registers (or with -Remove, removes) the "OllamaGemma26bStartup" scheduled task, which starts Ollama and loads the
    Gemma model when you log on to Windows.

.DESCRIPTION
    - Logon trigger for the current user with a 15 s delay (like the PcStatDisplay logon task), so the Ollama tray app
      from the Startup folder has time to start. start-ollama-gemma.ps1 waits for the server regardless.
    - Runs only while you are logged on, as your own account: Ollama is installed per user (%LOCALAPPDATA%\Programs\Ollama),
      and a task running as SYSTEM or at boot would not reliably see the per-user Ollama app and its server. No elevation
      needed. The models folder is set in start-ollama-gemma.ps1 (-ModelsDir), not here.
    - Re-running replaces the existing task.

.EXAMPLE
    .\scripts\install-ollama-task.ps1
    .\scripts\install-ollama-task.ps1 -Model "gemma4:26b-120k"
    .\scripts\install-ollama-task.ps1 -Remove
#>
param(
    [string]$Model = "gemma4:26b",
    [switch]$Remove
)
$ErrorActionPreference = "Stop"
$taskName = "OllamaGemma26bStartup"

if (Get-ScheduledTask -TaskName $taskName -ErrorAction SilentlyContinue) {
    Unregister-ScheduledTask -TaskName $taskName -Confirm:$false
}
if ($Remove) { "Task '$taskName' removed (if it existed)."; return }

$script = Join-Path $PSScriptRoot "start-ollama-gemma.ps1"
if (-not (Test-Path $script)) { throw "Not found: $script" }
$script = (Resolve-Path $script).Path
$user = "$env:USERDOMAIN\$env:USERNAME"

$action = New-ScheduledTaskAction -Execute "powershell.exe" `
    -Argument "-NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$script`" -Model `"$Model`""
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $user
$trigger.Delay = "PT15S"
$principal = New-ScheduledTaskPrincipal -UserId $user -LogonType Interactive
$settings = New-ScheduledTaskSettingsSet -ExecutionTimeLimit ([TimeSpan]::Zero) -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries -MultipleInstances IgnoreNew

Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Principal $principal `
    -Settings $settings -Description "Starts Ollama and loads $Model at logon (PcStatDisplay)" -Force | Out-Null

$t = Get-ScheduledTask -TaskName $taskName
"Registered '{0}': {1} {2}, delay {3}, user {4}" -f $t.TaskName, $t.Actions[0].Execute, $t.Actions[0].Arguments,
    $t.Triggers[0].Delay, $t.Principal.UserId
