<#
.SYNOPSIS
    Builds the PcStatDisplay setup program: artifacts\setup\PcStatDisplay-Setup-<version>.exe.

.DESCRIPTION
    1. Publishes the sensor service and the panel (framework-dependent, win-x64) to publish\Service and publish\Panel.
    2. Fetches the pinned PawnIO installer into installer\redist (once) and checks its SHA-256; a mismatch fails.
    3. Compiles installer\PcStatDisplay.iss with Inno Setup 6 (winget install JRSoftware.InnoSetup).
    The version comes from Directory.Build.props.
#>
$ErrorActionPreference = "Stop"
$repo = Split-Path $PSScriptRoot -Parent

# PawnIO, bundled unmodified under the GPL (license text and source link are installed with it). Same release and hash
# as winget's namazso.PawnIO 2.2.0; silent switch "-install -silent", success codes 0 and 3010.
$pawnIOVersion = "2.2.0"
$pawnIOUrl = "https://github.com/namazso/PawnIO.Setup/releases/download/$pawnIOVersion/PawnIO_setup.exe"
$pawnIOSha256 = "1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032"
$pawnIOLicenseUrl = "https://raw.githubusercontent.com/namazso/PawnIO/master/COPYING"

# --- Inno Setup compiler ---
$iscc = @(
    (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source,
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 not found. Install it with: winget install JRSoftware.InnoSetup" }

$version = ([xml](Get-Content (Join-Path $repo "Directory.Build.props"))).Project.PropertyGroup.Version
if (-not $version) { throw "No <Version> in Directory.Build.props." }
"Building PcStatDisplay $version"

# --- 1. Publish ---
foreach ($project in "src\PcStatDisplay.Service", "src\PcStatDisplay") {
    dotnet publish (Join-Path $repo $project) -p:PublishProfile=FolderProfile -v quiet -nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish $project failed." }
}

# --- 2. PawnIO installer, pinned by hash ---
$redist = Join-Path $repo "installer\redist"
New-Item -ItemType Directory -Force $redist | Out-Null
$pawnIO = Join-Path $redist "PawnIO_setup.exe"
if (-not (Test-Path $pawnIO)) {
    "Downloading PawnIO $pawnIOVersion"
    Invoke-WebRequest $pawnIOUrl -OutFile $pawnIO -UseBasicParsing
}
$hash = (Get-FileHash $pawnIO -Algorithm SHA256).Hash
if ($hash -ne $pawnIOSha256) {
    throw "$pawnIO has SHA-256 $hash, expected $pawnIOSha256 (PawnIO $pawnIOVersion). Delete it to download it again."
}
$license = Join-Path $redist "PawnIO-COPYING.txt"
if (-not (Test-Path $license)) { Invoke-WebRequest $pawnIOLicenseUrl -OutFile $license -UseBasicParsing }

# --- 3. Compile ---
$out = Join-Path $repo "artifacts\setup"
& $iscc /Q "/DAppVersion=$version" "/DPawnIOVersion=$pawnIOVersion" "/O$out" (Join-Path $repo "installer\PcStatDisplay.iss")
if ($LASTEXITCODE -ne 0) { throw "ISCC failed ($LASTEXITCODE)." }
$setup = Join-Path $out "PcStatDisplay-Setup-$version.exe"
"Built $setup ({0:N1} MB)" -f ((Get-Item $setup).Length / 1MB)
