; Inno Setup script for Sealed.
;
; CI writes version.iss (gitignored, next to this file) with the real
; version before compiling - this avoids depending on ISCC's command-line
; define syntax, which changed between Inno Setup 6 (/DAppVersion=1.2.3)
; and 7 (--define=AppVersion=1.2.3) and may change again.
;
; It expects a fully-staged publish folder at ..\publish (repo root \publish),
; the same folder release.yml already assembles for the portable zip:
; Sealed.exe plus the GoodbyeDPI engine files sitting next to it.

#if FileExists(SourcePath + "version.iss")
  #include "version.iss"
#endif
#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif

#define AppName "Sealed"
#define AppPublisher "Tevfik Suha Dorgut"
#define AppURL "https://github.com/tsdorgut/Sealed"
#define AppExeName "Sealed.exe"

[Setup]
; Fixed so every version of Sealed is recognized as the same product by
; Windows (upgrades in place instead of installing side-by-side). The
; doubled "{{" is Inno's escape for a literal brace - without it, the GUID
; gets misparsed as a runtime {constant} reference.
AppId={{B1E4C6B0-6C1D-4B8B-9C3E-6B1E7B8B6B7A}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
AppUpdatesURL={#AppURL}
VersionInfoVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
LicenseFile=..\LICENSE
OutputBaseFilename=SealedSetup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\Sealed\Assets\tray_icon.ico
UninstallDisplayIcon={app}\{#AppExeName}
MinVersion=10.0
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Sealed manages a Windows service and the WinDivert driver, so it always
; runs elevated (see Sealed\app.manifest) - the installer must match.
PrivilegesRequired=admin
; Lets Setup/Uninstall detect a running Sealed.exe (App.xaml.cs uses the same
; mutex name for its own single-instance check) and prompt to close it
; before installing over it.
AppMutex=Sealed_GoodbyeDPI_SingleInstance_Mutex

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
; Without runascurrentuser, Inno launches the postinstall "Launch" entry as
; the original pre-elevation user rather than inheriting Setup's elevated
; token - and Sealed.exe requires admin (app.manifest), so it fails to start
; on its own from there. runascurrentuser keeps it on Setup's elevated token.
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent runascurrentuser

[UninstallRun]
; Best-effort cleanup of the optional Windows service (Services\WindowsServiceManager.cs)
; and the HKCU autostart entry (Services\AutoStartManager.cs). Neither is
; touched at install/upgrade time - only removed when Sealed itself is
; uninstalled - so an update never silently resets a user's autostart choice.
Filename: "{sys}\sc.exe"; Parameters: "stop Sealed.Engine"; Flags: runhidden; RunOnceId: "SealedEngineStop"
Filename: "{sys}\sc.exe"; Parameters: "delete Sealed.Engine"; Flags: runhidden; RunOnceId: "SealedEngineDelete"
Filename: "{sys}\reg.exe"; Parameters: "delete ""HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Run"" /v Sealed /f"; Flags: runhidden; RunOnceId: "SealedAutostartRemove"
