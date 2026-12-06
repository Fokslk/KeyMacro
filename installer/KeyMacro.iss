#define AppName "KeyMacro"
#define AppVersion "0.1.0"
#define AppPublisher "KeyMacro"
#define PublishDir "..\publish\win-x64"

[Setup]
AppId={{B2C9D0C1-7E1A-4A62-9B6B-3F7A6C1E9D10}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
DefaultDirName={localappdata}\Programs\KeyMacro
DefaultGroupName=KeyMacro
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir=..\dist
OutputBaseFilename=KeyMacro-{#AppVersion}-setup
SetupIconFile=..\src\KeyMacro.App\Assets\KeyMacro.ico
UninstallDisplayIcon={app}\KeyMacro.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
CloseApplicationsFilter=KeyMacro.exe
RestartApplications=no
SetupLogging=yes
AllowNoIcons=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\README.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\KeyMacro"; Filename: "{app}\KeyMacro.exe"
Name: "{autodesktop}\KeyMacro"; Filename: "{app}\KeyMacro.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\KeyMacro.exe"; Description: "{cm:LaunchProgram,KeyMacro}"; Flags: nowait postinstall skipifsilent

; The app owns the per-user logon task. Removing it here keeps the machine clean
; without asking for elevation. User data under %APPDATA% is deliberately kept.
[UninstallRun]
Filename: "{sys}\schtasks.exe"; Parameters: "/Delete /TN ""KeyMacro"" /F"; Flags: runhidden; RunOnceId: "RemoveAutostartTask"
