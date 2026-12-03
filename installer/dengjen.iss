; Inno Setup script for the Dengjen app for Windows. Runs the Dengjen SAPI5 voice setup from the
; ZirekHQ/dengjen release pinned in sapi.lock, then installs the app under Program Files with a
; Start menu entry, so one download gives both the app and the Kurmanji voice that Narrator,
; NVDA and JAWS use. The voice keeps its own entry in Installed apps, so removing the app leaves
; screen readers speaking. Built by .github/workflows/installer.yaml:
;   ISCC /DAppVersion=<x.y.z> /DApp=<published app> /DVoiceSetup=<dengjen-sapi setup.exe> /O<out> dengjen.iss

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef App
  #error Pass /DApp=<dir with the published Dengjen.exe>
#endif
#ifndef VoiceSetup
  #error Pass /DVoiceSetup=<path to dengjen-sapi-x.y.z-x64-setup.exe>
#endif

[Setup]
; A fixed AppId keeps upgrades and the uninstaller pointing at the same installation.
AppId={{0B7C3E52-9A4D-4E61-8F2B-6D1A7C9E4F30}
AppName=Dengjen
AppVersion={#AppVersion}
AppPublisher=Zirek
AppPublisherURL=https://github.com/ZirekHQ
AppSupportURL=https://github.com/ZirekHQ/dengjen-windows/issues
VersionInfoProductName=Dengjen
VersionInfoProductVersion={#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoCompany=Zirek
VersionInfoDescription=Dengjen setup
DefaultDirName={autopf}\Dengjen\App
DefaultGroupName=Dengjen
DisableDirPage=yes
DisableProgramGroupPage=yes
; The voice registers machine-wide, which needs administrator rights.
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputBaseFilename=dengjen-{#AppVersion}-x64-setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
LicenseFile={#App}\LICENSE
UninstallDisplayIcon={app}\Dengjen.exe
CloseApplications=yes

[Files]
Source: "{#VoiceSetup}"; DestName: "dengjen-sapi-setup.exe"; Flags: dontcopy
Source: "{#App}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\Dengjen"; Filename: "{app}\Dengjen.exe"; Comment: "Hear text read aloud and save it as audio"

[Run]
Filename: "{app}\Dengjen.exe"; Description: "Open Dengjen"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: dirifempty; Name: "{app}"
Type: dirifempty; Name: "{autopf}\Dengjen"

[Code]
const
  RestartPending = 3010;  { passed as /RESTARTEXITCODE: voice installed, restart to finish }
  RestartFirst = 8;       { the voice setup installed nothing: restart, then run it again }
  VoiceMissing = 100;

var
  VoiceNeedsRestart: Boolean;
  VoiceFailed: Boolean;

function GetCustomSetupExitCode: Integer;
begin
  Result := 0;
  if VoiceFailed then
    Result := VoiceMissing;
end;

function NeedRestart: Boolean;
begin
  Result := VoiceNeedsRestart;
end;

function RunVoiceSetup(var ResultCode: Integer): Boolean;
begin
  try
    ExtractTemporaryFile('dengjen-sapi-setup.exe');
    Result := Exec(ExpandConstant('{tmp}\dengjen-sapi-setup.exe'),
      '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /RESTARTEXITCODE=' + IntToStr(RestartPending),
      '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  except
    Log(GetExceptionMessage);
    ResultCode := -1;
    Result := False;
  end;
end;

{ Runs at ssInstall because Setup asks NeedRestart before ssPostInstall. A voice failure does
  not stop the app install. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  Started: Boolean;
begin
  if CurStep <> ssInstall then
    Exit;
  WizardForm.StatusLabel.Caption := 'Installing the Dengjen Kurmanji voice...';
  Started := RunVoiceSetup(ResultCode);
  VoiceNeedsRestart := Started and ((ResultCode = RestartPending) or
    ((ResultCode = RestartFirst) and not WizardSilent));
  VoiceFailed := not Started or ((ResultCode <> 0) and (ResultCode <> RestartPending));
  if Started and (ResultCode = RestartFirst) then
    SuppressibleMsgBox('Windows must restart before the Dengjen voice can be installed. ' +
      'Restart, then run this setup again.', mbError, MB_OK, IDOK)
  else if not Started or ((ResultCode <> 0) and (ResultCode <> RestartPending)) then
    SuppressibleMsgBox('The Dengjen voice could not be installed (code ' + IntToStr(ResultCode) +
      '). Install it later from https://github.com/ZirekHQ/dengjen/releases.',
      mbError, MB_OK, IDOK);
end;
