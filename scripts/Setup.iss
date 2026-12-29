[Setup]
AppId=FitTrackAI.Gym
AppName=FitTrack AI
AppVersion=1.0.0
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
Source: "..\output\publish\*"; DestDir: "{app}"; Excludes: "*.pdb,*.local.json,.env,*.log"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{autoprograms}\FitTrack AI"; Filename: "{app}\FitTrack.Desktop.exe"
Name: "{autodesktop}\FitTrack AI"; Filename: "{app}\FitTrack.Desktop.exe"

[Run]
Filename: "{app}\FitTrack.Desktop.exe"; Description: "FitTrack AI uygulamasını aç"; Flags: nowait postinstall skipifsilent
