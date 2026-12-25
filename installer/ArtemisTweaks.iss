; Installer for Artemis Tweaks. Built by GitHub Actions with Inno Setup.
; Installs to Program Files, adds Start menu and optional desktop shortcuts,
; and registers it in Settings > Apps so it can be uninstalled like any other app.

#define AppName "Artemis Tweaks"
#ifndef AppVersion
  #define AppVersion "2.3.1"
#endif

[Setup]
; Never change this ID: Windows uses it to recognise the app for updates and uninstall.
AppId={{7E1C2B4A-3F5D-4A8E-9B61-2D4C8F0A7E31}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Artemis Tweaks
AppPublisherURL=https://discord.gg/artemistweaks
DefaultDirName={autopf}\Artemis Tweaks
DefaultGroupName=Artemis Tweaks
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
OutputDir=..\setup
OutputBaseFilename=ArtemisTweaksSetup
SetupIconFile=..\src\ArtemisTweaks\app.ico
UninstallDisplayIcon={app}\ArtemisTweaks.exe
UninstallDisplayName={#AppName}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Shortcuts:"

[Files]
Source: "..\out\ArtemisTweaks.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{group}\Artemis Tweaks"; Filename: "{app}\ArtemisTweaks.exe"
Name: "{autodesktop}\Artemis Tweaks"; Filename: "{app}\ArtemisTweaks.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\ArtemisTweaks.exe"; Description: "Open Artemis Tweaks"; Flags: nowait postinstall skipifsilent shellexec

[UninstallDelete]
; Left behind when the app updates itself.
Type: files; Name: "{app}\ArtemisTweaks.exe.old"

[Code]
function InitializeUninstall(): Boolean;
begin
  Result := MsgBox('Uninstalling removes the app, but it does not undo your tweaks.' + #13#10 + #13#10 +
    'To put your Windows settings back first, click No, open Artemis Tweaks, and use Restore & Undo.' + #13#10 + #13#10 +
    'Uninstall Artemis Tweaks now?', mbConfirmation, MB_YESNO) = IDYES;
end;
