; PcStatDisplay setup program. Build with scripts\build-setup.ps1 (publishes both projects, fetches the pinned PawnIO
; installer, then compiles this file with ISCC /DAppVersion=<v> /DPawnIOVersion=<v>).
;
; Installs: the .NET 10 Desktop Runtime if missing (winget, else Microsoft's direct download; aborts with nothing
; changed if both fail), PawnIO if missing (bundled official installer), both programs under Program Files, the sensor
; service (register-service.ps1, shared with install-service.ps1) and the panel's logon entry for the user who ran
; setup. Uninstall removes the service, the logon entry and the program folder; .NET, PawnIO and the logs stay.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef PawnIOVersion
  #define PawnIOVersion "2.2.0"
#endif

#define ServiceName "PcStatDisplaySensors"
#define DotNetUrl "https://aka.ms/dotnet/10.0/windowsdesktop-runtime-win-x64.exe"
#define DotNetPage "https://dotnet.microsoft.com/download/dotnet/10.0"

[Setup]
AppId={{6F3A2C1E-8B4D-4E7A-9C5F-2D1B0A9E8C7D}
AppName=PcStatDisplay
AppVersion={#AppVersion}
AppVerName=PcStatDisplay {#AppVersion}
AppPublisher=PcStatDisplay
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\PcStatDisplay
DisableDirPage=yes
DisableProgramGroupPage=yes
DisableReadyPage=no
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputBaseFilename=PcStatDisplay-Setup-{#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName=PcStatDisplay
UninstallDisplayIcon={app}\Panel\PcStatDisplay.exe
; We stop the service and the panels ourselves (PrepareToInstall).
CloseApplications=no
RestartApplications=no
SetupLogging=yes

[Tasks]
Name: topmost; Description: "Keep the panel above other windows"; Flags: unchecked

[Files]
Source: "..\publish\Service\*"; Excludes: "sensors.json,sensors-dump.txt"; DestDir: "{app}\Service"; Flags: recursesubdirs ignoreversion
; An edited mapping survives upgrades.
Source: "..\publish\Service\sensors.json"; DestDir: "{app}\Service"; Flags: onlyifdoesntexist
Source: "..\publish\Panel\*"; DestDir: "{app}\Panel"; Flags: recursesubdirs ignoreversion
Source: "..\scripts\register-service.ps1"; DestDir: "{app}"; Flags: ignoreversion
Source: "PawnIO-NOTICE.txt"; DestDir: "{app}\PawnIO"; Flags: ignoreversion
Source: "redist\PawnIO-COPYING.txt"; DestDir: "{app}\PawnIO"; Flags: ignoreversion
; Extracted and run by PrepareToInstall only when PawnIO is missing.
Source: "redist\PawnIO_setup.exe"; Flags: dontcopy

[Run]
; Logon entry in the hive of the user who started setup, even if another admin account approved the UAC prompt.
Filename: "{sys}\reg.exe"; Parameters: "add HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v PcStatDisplay /t REG_SZ /d ""\""{app}\Panel\PcStatDisplay.exe\""{code:TopmostArg}"" /f"; Flags: runasoriginaluser runhidden waituntilterminated; StatusMsg: "Adding the panel to your logon start..."
Filename: "{app}\Panel\PcStatDisplay.exe"; Parameters: "{code:TopmostArgTrimmed}"; Description: "Start the panel now"; Flags: postinstall nowait runasoriginaluser skipifsilent
Filename: "{app}\Service\PcStatDisplay.Service.exe"; Parameters: "--dump"; WorkingDir: "{app}\Service"; Description: "Show this computer's sensor list (to adapt sensors.json to this hardware)"; Flags: postinstall runhidden waituntilterminated skipifsilent unchecked; AfterInstall: OpenSensorList

[UninstallRun]
Filename: "{sys}\taskkill.exe"; Parameters: "/F /IM PcStatDisplay.exe"; Flags: runhidden waituntilterminated; RunOnceId: "ClosePanels"
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\register-service.ps1"" -Remove"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveService"
Filename: "{sys}\reg.exe"; Parameters: "delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v PcStatDisplay /f"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveLogonEntry"

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
var
  PawnIOFailed: Boolean;

function TopmostArg(Param: String): String;
begin
  if WizardIsTaskSelected('topmost') then Result := ' --topmost' else Result := '';
end;

function TopmostArgTrimmed(Param: String): String;
begin
  Result := Trim(TopmostArg(''));
end;

function PowerShell(): String;
begin
  Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

{ --- .NET 10 Desktop Runtime --- }

function DotNetPresent(): Boolean;
var
  Rec: TFindRec;
  Pattern: String;
begin
  Result := False;
#ifdef TestDotNetMissing
  Pattern := ExpandConstant('{commonpf64}\dotnet\shared\PcStatDisplay.TestMissing\10.*');
#else
  Pattern := ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\10.*');
#endif
  if FindFirst(Pattern, Rec) then
  try
    repeat
      if (Rec.Attributes and FILE_ATTRIBUTE_DIRECTORY) <> 0 then Result := True;
    until Result or not FindNext(Rec);
  finally
    FindClose(Rec);
  end;
end;

procedure InstallDotNetWithWinget();
var
  Winget: String;
  Rc: Integer;
begin
#ifdef TestNoWinget
  Log('.NET: winget disabled for this test build.');
  Exit;
#endif
  Winget := ExpandConstant('{localappdata}\Microsoft\WindowsApps\winget.exe');
  if not FileExists(Winget) then Winget := 'winget.exe';
  Log('.NET: trying winget (' + Winget + ').');
  if Exec(Winget, 'install --id Microsoft.DotNet.DesktopRuntime.10 -e --silent --scope machine --accept-package-agreements --accept-source-agreements --disable-interactivity',
          '', SW_HIDE, ewWaitUntilTerminated, Rc) then
    Log('.NET: winget exited with ' + IntToStr(Rc) + '.')
  else
    Log('.NET: winget could not be started: ' + SysErrorMessage(Rc));
end;

procedure InstallDotNetFromDownload();
var
  Installer: String;
  Page: TDownloadWizardPage;
  Rc: Integer;
begin
  Log('.NET: downloading {#DotNetUrl}');
  try
    if WizardSilent() then
      DownloadTemporaryFile('{#DotNetUrl}', 'windowsdesktop-runtime-10-win-x64.exe', '', nil)
    else
    begin
      Page := CreateDownloadPage('Installing the .NET 10 Desktop Runtime', 'PcStatDisplay needs it; downloading it from Microsoft...', nil);
      Page.Clear;
      Page.Add('{#DotNetUrl}', 'windowsdesktop-runtime-10-win-x64.exe', '');
      Page.Show;
      try
        Page.Download;
      finally
        Page.Hide;
      end;
    end;
  except
    Log('.NET: download failed: ' + GetExceptionMessage);
    Exit;
  end;
  Installer := ExpandConstant('{tmp}\windowsdesktop-runtime-10-win-x64.exe');
  if Exec(Installer, '/install /quiet /norestart', '', SW_HIDE, ewWaitUntilTerminated, Rc) then
    Log('.NET: runtime installer exited with ' + IntToStr(Rc) + '.')
  else
    Log('.NET: runtime installer could not be started: ' + SysErrorMessage(Rc));
end;

{ --- PawnIO --- }

function PawnIOPresent(): Boolean;
begin
  Result := RegKeyExists(HKLM64, 'SYSTEM\CurrentControlSet\Services\PawnIO');
end;

procedure InstallPawnIO();
var
  Rc: Integer;
begin
  Log('PawnIO: not installed; running the bundled PawnIO {#PawnIOVersion} installer.');
  ExtractTemporaryFile('PawnIO_setup.exe');
  if Exec(ExpandConstant('{tmp}\PawnIO_setup.exe'), '-install -silent', '', SW_HIDE, ewWaitUntilTerminated, Rc)
     and ((Rc = 0) or (Rc = 3010)) and PawnIOPresent() then
    Log('PawnIO: installed (exit code ' + IntToStr(Rc) + ').')
  else
  begin
    PawnIOFailed := True;
    Log('PawnIO: install failed (exit code ' + IntToStr(Rc) + ').');
  end;
end;

{ --- Install steps --- }

{ --- Stop the running parts before their files are replaced --- }

procedure StopRunningParts();
var
  Command: String;
  Rc: Integer;
begin
  // Clear the failure actions first: a service killed by force must not be restarted by Windows while setup
  // replaces its files, and a leftover failure counter can block the next start.
  // Stop-Service waits for the service's OnStop; a hung service does not answer it, so Windows kills it after its
  // 60 second timeout. Anything still alive after that is killed outright, and setup waits for the processes to
  // disappear before it copies a single file - otherwise a hung process keeps the .dll locked and the copy fails
  // halfway through the upgrade.
  Command := 'sc.exe control {#ServiceName} ClearFailActions; sc.exe control {#ServiceName} ResetFailCount; ' +
    'sc.exe change {#ServiceName} start= delayed; ' +
    'Stop-Service {#ServiceName} -Force -ErrorAction SilentlyContinue; ' +
    'Get-Process PcStatDisplay, PcStatDisplay.Service -ErrorAction SilentlyContinue | Stop-Process -Force; ' +
    'for ($i = 0; $i -lt 30; $i++) { if (-not (Get-Process PcStatDisplay, PcStatDisplay.Service -ErrorAction SilentlyContinue)) { break }; Start-Sleep -Seconds 1 }';
  if not Exec(PowerShell(), '-NoProfile -ExecutionPolicy Bypass -Command "' + Command + '"', '', SW_HIDE, ewWaitUntilTerminated, Rc) then
    Log('Stop: could not run PowerShell: ' + SysErrorMessage(Rc))
  else if Rc <> 0 then
    Log('Stop: PowerShell exited with ' + IntToStr(Rc) + '.');
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  // 1. .NET first: if it can't be installed, abort before anything on the computer changes.
  if DotNetPresent() then
    Log('.NET: the .NET 10 Desktop Runtime is already installed.')
  else
  begin
    InstallDotNetWithWinget();
    if not DotNetPresent() then InstallDotNetFromDownload();
    if not DotNetPresent() then
    begin
      Result := 'PcStatDisplay needs the .NET 10 Desktop Runtime (x64), and setup could not install it (no internet?).' + #13#10 + #13#10 +
                'Install it from {#DotNetPage}, then run this setup again. Nothing has been changed.';
      Exit;
    end;
    Log('.NET: installed.');
  end;

  // 2. PawnIO before the service is registered, so the service finds the driver on its first start.
  if PawnIOPresent() then
    Log('PawnIO: already installed.')
  else
    InstallPawnIO();

  // 3. Stop the service and close every panel so their files can be replaced (upgrade, or a developer install).
  //    Waits for the processes to be gone; see StopRunningParts.
  StopRunningParts();
end;

procedure RegisterService();
var
  Script, Exe, LogFile, Params: String;
  Rc, I: Integer;
  Lines: TArrayOfString;
begin
  Script := ExpandConstant('{app}\register-service.ps1');
  Exe := ExpandConstant('{app}\Service\PcStatDisplay.Service.exe');
  LogFile := ExpandConstant('{tmp}\register-service.log');
  // Out-File -Encoding utf8: PowerShell 5.1's *> writes UTF-16, which the setup log shows garbled.
  Params := '-NoProfile -ExecutionPolicy Bypass -Command "try { & ''' + Script + ''' -ServiceExe ''' + Exe + ''' *>&1 | Out-File -Encoding utf8 ''' + LogFile +
            '''; exit 0 } catch { $_ | Out-File -Append -Encoding utf8 ''' + LogFile + '''; exit 1 }"';
  if not Exec(PowerShell(), Params, '', SW_HIDE, ewWaitUntilTerminated, Rc) then Rc := -1;
  if LoadStringsFromFile(LogFile, Lines) then
    for I := 0 to GetArrayLength(Lines) - 1 do Log('register-service: ' + Lines[I]);
  if Rc <> 0 then
  begin
    Log('register-service failed (' + IntToStr(Rc) + ').');
    if not WizardSilent() then
      MsgBox('The sensor service could not be registered (code ' + IntToStr(Rc) + '). The panel will show "Sensor service not running".' + #13#10 +
             'Details are in the setup log; running this setup again usually fixes it.', mbError, MB_OK);
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then RegisterService();
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if (CurPageID = wpFinished) and PawnIOFailed then
    WizardForm.FinishedLabel.Caption := WizardForm.FinishedLabel.Caption + #13#10 + #13#10 +
      'PawnIO could not be installed, so the CPU, motherboard and fan readings will show "--". ' +
      'Install it with: winget install namazso.PawnIO';
end;

procedure OpenSensorList();
var
  Rc: Integer;
begin
  ExecAsOriginalUser('notepad.exe', '"' + ExpandConstant('{app}\Service\sensors-dump.txt') + '"', '', SW_SHOW, ewNoWait, Rc);
end;
