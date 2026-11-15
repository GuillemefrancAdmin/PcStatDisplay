<#
.SYNOPSIS
    Makes sure the Ollama server is running and loads the Gemma model into memory (keep_alive -1, i.e. until Ollama exits).
    Run at logon by the "OllamaGemma26bStartup" scheduled task (see install-ollama-task.ps1).

.DESCRIPTION
    - Waits up to -WaitSeconds for an Ollama server to answer on -OllamaUrl. The Ollama tray app from the Startup folder
      starts that server about 30-50 s after logon, so no second server may be started before that.
    - Only if no server answers after the wait, starts "ollama.exe serve" in the background on the port of -OllamaUrl,
      with OLLAMA_MODELS set to -ModelsDir. Without it the server reads %USERPROFILE%\.ollama\models, which is empty
      on this PC, and every model load fails with 404.
    - Checks that -Model is installed, then sends a generate request with an empty prompt: Ollama only loads the model.
    - Appends its progress to -LogPath, because the scheduled task runs hidden.

.EXAMPLE
    .\scripts\start-ollama-gemma.ps1
#>
param(
    [string]$Model = "gemma4:26b",
    [string]$OllamaUrl = "http://localhost:11434",
    [string]$OllamaExe = (Join-Path $env:LOCALAPPDATA "Programs\Ollama\ollama.exe"),
    # Must match the models location of the Ollama app (its server runs with OLLAMA_MODELS set to this folder).
    [string]$ModelsDir = "D:\AIData\Models\ollama",
    [int]$WaitSeconds = 180,
    [string]$LogPath = (Join-Path $env:LOCALAPPDATA "Ollama\preload-gemma.log")
)
$ErrorActionPreference = "Stop"

function Write-Log([string]$Message) {
    Add-Content -Path $LogPath -Value ("{0} {1}" -f (Get-Date -Format "yyyy-MM-dd HH:mm:ss"), $Message)
}

function Test-OllamaServer {
    try {
        Invoke-RestMethod -Uri "$OllamaUrl/api/version" -TimeoutSec 3 | Out-Null
        return $true
    } catch {
        return $false
    }
}

function Wait-OllamaServer([int]$Seconds) {
    $deadline = (Get-Date).AddSeconds($Seconds)
    while (-not (Test-OllamaServer)) {
        if ((Get-Date) -gt $deadline) { return $false }
        Start-Sleep -Seconds 2
    }
    return $true
}

New-Item -ItemType Directory -Force -Path (Split-Path $LogPath) | Out-Null
Write-Log "Preloading '$Model'."

try {
    if (-not (Wait-OllamaServer $WaitSeconds)) {
        Write-Log "No server answered on $OllamaUrl after $WaitSeconds s; starting '$OllamaExe serve' (models: $ModelsDir)."
        if (-not (Test-Path $OllamaExe)) { throw "Not found: $OllamaExe (pass -OllamaExe <path to ollama.exe>)." }
        if (-not (Test-Path $ModelsDir)) { throw "Models folder not found: $ModelsDir (pass -ModelsDir <folder>)." }
        $uri = [Uri]$OllamaUrl
        # The child process inherits these: listen on the port of the URL and read the same models as the Ollama app.
        $env:OLLAMA_HOST = "$($uri.Host):$($uri.Port)"
        $env:OLLAMA_MODELS = $ModelsDir
        Start-Process -FilePath $OllamaExe -ArgumentList "serve" -WindowStyle Hidden
        if (-not (Wait-OllamaServer 60)) { throw "Ollama did not answer on $OllamaUrl after it was started." }
    }
    Write-Log "Server is up."

    $name = if ($Model -match ':') { $Model } else { "${Model}:latest" }
    $installed = @((Invoke-RestMethod -Uri "$OllamaUrl/api/tags" -TimeoutSec 10).models | ForEach-Object { $_.name })
    if ($installed -notcontains $name) {
        throw "Model '$name' is not installed on this server (installed: $($installed -join ', '))."
    }

    # Empty prompt = load only; keep_alive -1 keeps the model in memory instead of unloading it after 5 minutes.
    # A cold start can take a while and a request can be cut off, so retry, then confirm with /api/ps.
    $body = @{ model = $name; prompt = ""; stream = $false; keep_alive = -1 } | ConvertTo-Json
    Write-Log "Loading '$name' (pid $PID); a cold start can take a few minutes."
    for ($attempt = 1; $attempt -le 3; $attempt++) {
        try {
            Invoke-RestMethod -Uri "$OllamaUrl/api/generate" -Method Post -Body $body -ContentType "application/json" `
                -TimeoutSec 900 | Out-Null
            break
        } catch {
            Write-Log "Load attempt $attempt failed: $($_.Exception.Message)"
            if ($attempt -eq 3) { throw }
            Start-Sleep -Seconds 10
        }
    }
    $loaded = @((Invoke-RestMethod -Uri "$OllamaUrl/api/ps" -TimeoutSec 10).models | ForEach-Object { $_.name })
    if ($loaded -notcontains $name) { throw "Model '$name' is not loaded after the load request." }
    Write-Log "Model '$name' is loaded."
} catch {
    Write-Log "ERROR: $($_.Exception.Message)"
    exit 1
}
