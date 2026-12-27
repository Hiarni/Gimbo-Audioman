; Gimbo Audioman - Setup (Inno Setup 6), gebaut im Workflow: iscc /DAppVersion=<Version> /DSourceDir=..\publish
; Die AppId bleibt fest (Updates, Eintrag unter „Apps“).
; Installiert je Benutzer ohne Adminrechte: das Update aus dem Programm tauscht die EXE selbst, unter "Programme" ginge das nicht.

#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish"
#endif
#define AppName "Gimbo Audioman"
#define AppExe "Gimbo Audioman.exe"
#define RepoUrl "https://github.com/Hiarni/Gimbo-Audioman"
; Versionsinfo der Setup-EXE braucht Zahlen: Zusatz wie "-beta" abschneiden
#if Pos("-", AppVersion) > 0
  #define NumVersion Copy(AppVersion, 1, Pos("-", AppVersion) - 1)
#else
  #define NumVersion AppVersion
#endif

[Setup]
AppId={{6C6D0022-A522-4F8C-B35D-AD8BD45243D4}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Hiarni
AppPublisherURL=https://github.com/Hiarni
AppSupportURL={#RepoUrl}/issues
AppUpdatesURL={#RepoUrl}/releases
AppCopyright=Copyright (c) 2026 Hiarni
VersionInfoVersion={#NumVersion}
VersionInfoProductVersion={#NumVersion}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoProductName={#AppName}
VersionInfoDescription={#AppName} Setup
VersionInfoCompany=Hiarni
PrivilegesRequired=lowest
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
WizardStyle=modern
WizardImageFile=installerWizard.bmp
WizardSmallImageFile=installerWizardSmall.bmp
SetupIconFile=..\app\src\GimboAudioman.App\Assets\GimboAudioman.ico
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}
LicenseFile=..\LICENSE
OutputDir=..\setup-out
OutputBaseFilename=Gimbo-Audioman-Setup
Compression=lzma2/max
SolidCompression=yes
; Läuft Gimbo noch, schließt Setup es über den Restart Manager (Gimbo speichert dabei seine Einstellungen)
CloseApplications=force
RestartApplications=no
ShowLanguageDialog=auto
LanguageDetectionMethod=uilanguage

[Languages]
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\THIRD-PARTY-NOTICES.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#SourceDir}\FFmpeg-GPL-3.0.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Registry]
; legt nichts an, entfernt beim Deinstallieren aber den Autostart-Eintrag
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "Gimbo Audioman"; Flags: uninsdeletevalue

[UninstallDelete]
; Reste eines Updates aus dem Programm
Type: files; Name: "{app}\{#AppExe}.old"
Type: files; Name: "{app}\{#AppExe}.new"
Type: files; Name: "{app}\.gimbo-update-*"
; entpacktes und aktualisiertes ffmpeg (über 100 MB)
Type: filesandordirs; Name: "{localappdata}\GimboAudioman\ffmpeg"
Type: filesandordirs; Name: "{localappdata}\GimboAudioman\ffmpeg-update"
Type: dirifempty; Name: "{localappdata}\GimboAudioman"
