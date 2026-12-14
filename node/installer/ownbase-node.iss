; OwnBase node installer. Built by .github/workflows/node-release.yml:
;   iscc /DVersion=0.1.0 /DImageUrl=... /DImageSha256=... /DApiUrl=... /DHostDir=... /DQemuDir=... ownbase-node.iss
; It's a thin wizard: the host service's own commands do the setup (node/host/README.md#setup-commands).

#ifndef Version
  #error Pass /DVersion=x.y.z
#endif
#define ImageFile "ownbase-node-" + Version + ".qcow2"
#define HostExe "ownbase-node-host.exe"

[Setup]
AppId={{6F0D6A52-3A51-4C49-9B8E-0B5F2A7C1D10}
AppName=OwnBase Node
AppVersion={#Version}
AppPublisher=OwnBase
DefaultDirName={autopf}\OwnBase
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
OutputBaseFilename=OwnBaseNodeSetup-{#Version}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=no
UninstallDisplayIcon={app}\{#HostExe}

[Files]
Source: "{#HostDir}\{#HostExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#QemuDir}\*"; DestDir: "{app}\qemu"; Flags: ignoreversion recursesubdirs
; Downloaded on the Ready page (DownloadImage below), not bundled: it's most of the size, and updates reuse the path.
Source: "{tmp}\{#ImageFile}"; DestDir: "{app}\images"; Flags: external ignoreversion

[InstallDelete]
; Older images. The service rebuilds the VM's OS disk on the new one; game data is on the separate data disk.
Type: files; Name: "{app}\images\ownbase-node-*.qcow2"

[Icons]
Name: "{autoprograms}\OwnBase\Pair this PC"; Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; \
  Parameters: "-NoProfile -WindowStyle Hidden -Command ""$l = '{commonappdata}\OwnBase\pairing-link.txt'; if (Test-Path $l) {{ Start-Process (Get-Content $l -First 1) }} else {{ Start-Process '{#ApiUrl}' }"""; \
  Comment: "Approve this PC in your OwnBase account"

[Code]
const
  ReadyCode = 0;
  NeedsPlatformCode = 10;
  VirtualizationOffCode = 11;
  NeedsRestartCode = 13;
  NewParagraph = #13#10#13#10;

var
  DownloadPage: TDownloadWizardPage;
  NeedsPlatform, RestartNeeded, Installed, DeleteData: Boolean;

function HostExe: String;
begin
  Result := ExpandConstant('{app}\{#HostExe}');
end;

function PairingLinkFile: String;
begin
  Result := ExpandConstant('{commonappdata}\OwnBase\pairing-link.txt');
end;

function IsPaired: Boolean;
begin
  Result := FileExists(ExpandConstant('{commonappdata}\OwnBase\node\node.json'));
end;

{ Runs the host's `check` from the installer's temp files, before anything is installed. }
function InitializeSetup: Boolean;
var
  Code: Integer;
begin
  Result := True;
  ExtractTemporaryFile('{#HostExe}');
  if not Exec(ExpandConstant('{tmp}\{#HostExe}'), 'check', '', SW_HIDE, ewWaitUntilTerminated, Code) then
    Code := -1;
  case Code of
    ReadyCode: ;
    NeedsPlatformCode: NeedsPlatform := True;
    NeedsRestartCode: RestartNeeded := True;
    VirtualizationOffCode:
      begin
        MsgBox('Virtualization is turned off in this PC''s BIOS/UEFI settings.' + NewParagraph +
          'Turn on Intel VT-x or AMD-V (sometimes called SVM Mode), then run setup again.', mbCriticalError, MB_OK);
        Result := False;
      end;
  else
    begin
      MsgBox('Setup couldn''t check whether this PC can host (code ' + IntToStr(Code) + ').', mbCriticalError, MB_OK);
      Result := False;
    end;
  end;
end;

procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage('Downloading the node image', 'This is the Linux VM your game servers run in.', nil);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID <> wpReady then Exit;
  DownloadPage.Clear;
  DownloadPage.Add('{#ImageUrl}', '{#ImageFile}', '{#ImageSha256}');
  DownloadPage.Show;
  try
    try
      DownloadPage.Download;
    except
      if not DownloadPage.AbortedByUser then
        MsgBox('Downloading the node image failed: ' + GetExceptionMessage, mbCriticalError, MB_OK);
      Result := False;
    end;
  finally
    DownloadPage.Hide;
  end;
end;

{ An upgrade replaces files the service is using, so stop it first. }
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  Result := '';
  if FileExists(HostExe) then
    Exec(HostExe, 'stop', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

function JsonPath(Path: String): String;
begin
  Result := Path;
  StringChangeEx(Result, '\', '\\', True);
end;

procedure WriteSettings;
begin
  SaveStringToFile(ExpandConstant('{app}\appsettings.json'),
    '{' + #13#10 +
    '  "NodeHost": {' + #13#10 +
    '    "ApiUrl": "{#ApiUrl}",' + #13#10 +
    '    "QemuDir": "' + JsonPath(ExpandConstant('{app}\qemu')) + '",' + #13#10 +
    '    "BaseImage": "' + JsonPath(ExpandConstant('{app}\images\{#ImageFile}')) + '"' + #13#10 +
    '  }' + #13#10 +
    '}' + #13#10, False);
end;

procedure EnableHypervisorPlatform;
var
  Code: Integer;
begin
  WizardForm.StatusLabel.Caption := 'Turning on Windows Hypervisor Platform...';
  Exec(ExpandConstant('{sys}\dism.exe'), '/online /enable-feature /featurename:HypervisorPlatform /all /norestart /quiet',
    '', SW_HIDE, ewWaitUntilTerminated, Code);
  { 3010: enabled, restart required }
  if (Code <> 0) and (Code <> 3010) then
    RaiseException('Turning on Windows Hypervisor Platform failed (DISM exit code ' + IntToStr(Code) + ').');
  RestartNeeded := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Code: Integer;
begin
  if CurStep <> ssPostInstall then Exit;
  WriteSettings;
  if NeedsPlatform then EnableHypervisorPlatform;
  WizardForm.StatusLabel.Caption := 'Starting the OwnBase service...';
  if not Exec(HostExe, 'install', '', SW_HIDE, ewWaitUntilTerminated, Code) or (Code <> 0) then
    RaiseException('Installing the OwnBase service failed (exit code ' + IntToStr(Code) + ').');
  Installed := True;
end;

function NeedRestart: Boolean;
begin
  Result := RestartNeeded;
end;

{ The service writes the approval link a moment after it starts. }
function WaitForPairingLink: String;
var
  I: Integer;
  Link: AnsiString;
begin
  Result := '';
  if IsPaired then Exit;
  for I := 1 to 30 do
  begin
    if LoadStringFromFile(PairingLinkFile, Link) then
    begin
      Result := Trim(String(Link));
      Exit;
    end;
    Sleep(500);
  end;
end;

function RestartText: String;
begin
  if RestartNeeded then Result := 'Restart Windows to finish, then ' else Result := '';
end;

procedure CurPageChanged(CurPageID: Integer);
var
  Link: String;
begin
  if CurPageID <> wpFinished then Exit;
  Link := WaitForPairingLink;
  if IsPaired then
    WizardForm.FinishedLabel.Caption := 'OwnBase is updated. This PC is already paired, so there''s nothing else to do.'
  else if RestartNeeded or (Link = '') then
    WizardForm.FinishedLabel.Caption := 'OwnBase is installed. ' + RestartText +
      'Open "Pair this PC" from the Start menu to approve this PC in your account.'
  else
    WizardForm.FinishedLabel.Caption := 'OwnBase is installed. Approve this PC in your account to start hosting:' +
      NewParagraph + Link + NewParagraph + 'The link opens when you click Finish. You can open it again later ' +
      'with "Pair this PC" in the Start menu.';
end;

procedure DeinitializeSetup;
var
  Link: AnsiString;
  Code: Integer;
begin
  if Installed and (not RestartNeeded) and (not WizardSilent) and (not IsPaired) and LoadStringFromFile(PairingLinkFile, Link) then
    ShellExec('open', Trim(String(Link)), '', '', SW_SHOWNORMAL, ewNoWait, Code);
end;

function InitializeUninstall: Boolean;
begin
  Result := True;
  DeleteData := MsgBox('Also delete this PC''s game servers and their worlds?' + NewParagraph +
    'Choose No to keep them, so they come back if you install OwnBase again.', mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Params: String;
  Code: Integer;
begin
  if CurUninstallStep <> usUninstall then Exit;
  Params := 'uninstall';
  if DeleteData then Params := Params + ' --delete-data';
  Exec(HostExe, Params, '', SW_HIDE, ewWaitUntilTerminated, Code);
end;
