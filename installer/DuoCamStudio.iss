#define MyAppName "DuoCam Studio"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "DuoCam Studio"
#define MyAppExeName "DuoCamStudio.App.exe"

[Setup]
AppId={{C9A57A22-2A0C-4CB0-AE2B-2C3E3D18B90D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\DuoCam Studio
DefaultGroupName={#MyAppName}
OutputDir=..\..\artifacts\installer
OutputBaseFilename=DuoCamStudio-Setup-{#MyAppVersion}-win-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
PrivilegesRequired=admin
UninstallDisplayIcon={app}\{#MyAppExeName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional shortcuts:"; Flags: unchecked

[Files]
Source: "..\..\artifacts\DuoCamStudio-win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\DuoCam Studio"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\DuoCam Studio"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch DuoCam Studio"; Flags: postinstall nowait skipifsilent
