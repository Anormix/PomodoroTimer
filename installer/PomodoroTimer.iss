; Build with: installer\build.ps1  (publishes the app, then runs ISCC)
#define AppName "RipenTomato"
#define AppVersion "1.0.3"
#define AppExe "PomodoroTimer.exe"
#define PublishDir "..\bin\Release\net8.0-windows\publish\win-x64"

[Setup]
AppId={{B7C2F4E1-5D3A-4F8B-9A61-2E7D0C4A91B3}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Studio Stanev
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
OutputDir=output
OutputBaseFilename=RipenTomatoSetup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; Flags: unchecked
Name: "startup"; Description: "Start {#AppName} when I sign in to Windows"; Flags: unchecked

[Files]
Source: "{#PublishDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon
Name: "{userstartup}\{#AppName}"; Filename: "{app}\{#AppExe}"; Tasks: startup

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent

[Code]
// Settings live in %APPDATA%\PomodoroTimer. Keep them by default (so a reinstall
// remembers preferences), but let the user wipe them. Silent uninstalls keep them.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  SettingsDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    SettingsDir := ExpandConstant('{userappdata}\PomodoroTimer');
    if DirExists(SettingsDir) and (not UninstallSilent) then
      if MsgBox('Do you also want to remove your {#AppName} settings?' + #13#10 + #13#10 +
                'Choose No to keep them in case you reinstall later.',
                mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(SettingsDir, True, True, True);
  end;
end;
