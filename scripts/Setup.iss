[Setup]
AppId=FitTrackAI.Gym
AppName=FitTrack AI
AppVersion=1.3.0
SetupIconFile=..\src\FitTrack.Desktop\Assets\FitTrack-AI.ico
Uninstallable=not VerificationInstall
DefaultDirName={localappdata}\Programs\FitTrack AI
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\output\Teslim
OutputBaseFilename=Setup
Compression=lzma2/fast
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\FitTrack.Desktop.exe
DisableProgramGroupPage=yes

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Files]
Source: "..\output\publish\*"; DestDir: "{app}"; Excludes: "*.pdb,*.local.json,*.dpapi,.env,*.log"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\FitTrack AI"; Filename: "{app}\FitTrack.Desktop.exe"; IconFilename: "{app}\FitTrack.Desktop.exe"; IconIndex: 0; Check: not VerificationInstall
Name: "{autodesktop}\FitTrack AI"; Filename: "{app}\FitTrack.Desktop.exe"; IconFilename: "{app}\FitTrack.Desktop.exe"; IconIndex: 0; Check: not VerificationInstall

[Run]
Filename: "{app}\FitTrack.Desktop.exe"; Description: "FitTrack AI uygulamasını aç"; Flags: nowait postinstall skipifsilent

[Code]
// Smoke tests install in a separate directory without replacing user shortcuts.
function VerificationInstall: Boolean;
begin
  Result := ExpandConstant('{param:FTVERIFY|0}') = '1';
end;
