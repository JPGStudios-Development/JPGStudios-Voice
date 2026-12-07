#ifndef MyAppVersion
#define MyAppVersion "3.1.0"
#endif
#define MyAppName "JPGStudios Voice"
#define MyAppExeName "JPGStudios.Voice.exe"
#define PublishDir AddBackslash(SourcePath) + "..\publish"
#if !FileExists(PublishDir + "\" + MyAppExeName)
#error "Publish application first."
#endif
[Setup]
AppId={{B94F217C-8E63-4DA1-A719-63D9E5428F01}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} v{#MyAppVersion} Alpha
AppPublisher=JPGStudios Productions LLC
AppPublisherURL=https://www.jpgstudiosproductionsllc.com
AppUpdatesURL=https://github.com/JPGStudios-Development/JPGStudios-Voice/releases
DefaultDirName={localappdata}\Programs\JPGStudios\Voice
DefaultGroupName=JPGStudios Productions LLC
OutputDir=..\Output
OutputBaseFilename=JPGStudios-Voice-v{#MyAppVersion}-Alpha-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
UsePreviousAppDir=yes
UsePreviousTasks=yes
DisableProgramGroupPage=yes
DisableWelcomePage=no
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=yes
CloseApplicationsFilter=JPGStudios.Voice.exe,JPGStudios.Voice.dll
RestartApplications=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany=JPGStudios Productions LLC
SetupLogging=yes
SetupMutex=JPGStudiosVoiceSetup
#if FileExists(AddBackslash(SourcePath) + "..\assets\jpgstudios-setup.ico")
SetupIconFile=..\assets\jpgstudios-setup.ico
#else
SetupIconFile=..\obj\Company.ico
#endif
#if FileExists(AddBackslash(SourcePath) + "..\assets\jpgstudios-wizard.bmp")
WizardImageFile=..\assets\jpgstudios-wizard.bmp
#endif
#if FileExists(AddBackslash(SourcePath) + "..\assets\jpgstudios-small.png")
WizardSmallImageFile=..\assets\jpgstudios-small.png
#endif
#if FileExists(AddBackslash(SourcePath) + "..\assets\JPGStudios-Voice-Installation-Agreement.txt")
LicenseFile=..\assets\JPGStudios-Voice-Installation-Agreement.txt
#endif
[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked
Name: "startup"; Description: "Start JPGStudios Voice when signing into Windows"; Flags: unchecked
[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: startup
[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch {#MyAppName}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Flags: nowait skipifnotsilent
