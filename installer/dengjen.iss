; Inno Setup script for the Dengjen app for Windows. Installs the app under Program Files with a
; Start menu entry, then runs the Dengjen SAPI5 voice setup from the ZirekHQ/dengjen release
; pinned in sapi.lock, so one download gives both the app and the Kurmanji voice that Narrator,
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
Source: "{#App}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#VoiceSetup}"; DestName: "dengjen-sapi-setup.exe"; Flags: dontcopy

[Icons]
Name: "{autoprograms}\Dengjen"; Filename: "{app}\Dengjen.exe"; Comment: "Hear text read aloud and save it as audio"

[Run]
Filename: "{app}\Dengjen.exe"; Description: "Open Dengjen"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: dirifempty; Name: "{app}"
Type: dirifempty; Name: "{autopf}\Dengjen"

[Code]
{ The voice setup goes in after the app's files: it installs the Visual C++ runtime it needs and
  registers the voice. A failure here leaves the app installed, since it can still speak with the
  other installed voices, and says how to add the voice later. }
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if CurStep <> ssPostInstall then
    Exit;
  WizardForm.StatusLabel.Caption := 'Installing the Dengjen Kurmanji voice...';
  ExtractTemporaryFile('dengjen-sapi-setup.exe');
  if not Exec(ExpandConstant('{tmp}\dengjen-sapi-setup.exe'),
    '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, ResultCode)
    or (ResultCode <> 0) then
    SuppressibleMsgBox('The Dengjen voice could not be installed (code ' + IntToStr(ResultCode) +
      '). The app is installed. Install the voice later from ' +
      'https://github.com/ZirekHQ/dengjen/releases.', mbError, MB_OK, IDOK);
end;
