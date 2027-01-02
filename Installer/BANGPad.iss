#ifndef BuildDisplay
  #error BuildDisplay must be supplied by Build-Installer.ps1
#endif
#ifndef BuildSlug
  #error BuildSlug must be supplied by Build-Installer.ps1
#endif
#ifndef BuildNumeric
  #error BuildNumeric must be supplied by Build-Installer.ps1
#endif
[Setup]
AppId=BANGPad.Doshino
AppName=BANGPad
AppVersion={#BuildDisplay}
AppVerName=BANGPad {#BuildDisplay}
AppPublisher=Doshino
DefaultDirName={autopf}\BANGPad
DefaultGroupName=BANGPad
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\dist
OutputBaseFilename=BANGPad-Setup-{#BuildSlug}
SetupIconFile=..\Assets\BANGPad.ico
UninstallDisplayIcon={app}\BANGPad.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
DisableWelcomePage=no
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#BuildNumeric}
[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
[Files]
Source: "..\publish\installer-win-x64\*"; DestDir: "{app}"; Excludes: "*.pdb,*.log"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{autoprograms}\BANGPad"; Filename: "{app}\BANGPad.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\BANGPad"; Filename: "{app}\BANGPad.exe"; WorkingDir: "{app}"; Tasks: desktopicon
[Run]
Filename: "{app}\BANGPad.exe"; Description: "Launch BANGPad"; Flags: postinstall nowait skipifsilent
