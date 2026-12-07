; Installer Fingering (Inno Setup 6). Developer: illustricious.
; Build:  powershell -File ..\publish.ps1 -SkipTests -Installer (framework-dependent + memanggil ISCC)
; Hasil:  ..\..\Fingering-Setup-<versi>.exe (di folder induk "SOURCE CODE !!")
; - Satu installer EXE memasang aplikasi ke Program Files (butuh admin).
; - Memakai .NET 10 Runtime (x64) dari sistem; setup berhenti bila belum terpasang.
; - Uninstaller disimpan di ProgramData, terpisah dari folder data pengguna.
; - Data TIDAK di folder program: database terenkripsi ada di %APPDATA%\illustricious\Fingering dan tidak ikut terhapus saat update.

#ifndef MyAppVersion
  #define MyAppVersion "1.0.0"
#endif
#ifndef PayloadDir
  #define PayloadDir "..\artifacts\publish-installer-win-x64"
#endif
#define MyAppName "Fingering"
#define MyAppPublisher "illustricious"
#define MyAppExe "Fingering.exe"

[Setup]
AppId={{6C3B9E52-8A1F-4D27-B5E4-F1A07D93C2B8}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppCopyright=Copyright (c) {#MyAppPublisher}
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoProductName={#MyAppName}
VersionInfoDescription={#MyAppName} Setup
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallFilesDir={commonappdata}\illustricious\Fingering\uninstall
OutputDir=..\..
OutputBaseFilename=Fingering-Setup-{#MyAppVersion}
SetupIconFile=..\src\Fingering.App\Assets\fingering.ico
UninstallDisplayIcon={app}\{#MyAppExe}
UninstallDisplayName={#MyAppName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[InstallDelete]
; Sisa runtime dari instalasi self-contained lama akan mengganggu runtime sistem.
Type: files; Name: "{app}\hostfxr.dll"
Type: files; Name: "{app}\hostpolicy.dll"
Type: files; Name: "{app}\coreclr.dll"
Type: files; Name: "{app}\clr*.dll"
Type: files; Name: "{app}\mscor*.dll"
Type: files; Name: "{app}\System.*.dll"
Type: files; Name: "{app}\Microsoft.Win32.*.dll"
Type: files; Name: "{app}\netstandard.dll"

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  DataSubDir = '\illustricious\Fingering';

function InitializeSetup(): Boolean;
var
  Rec: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.NETCore.App\10.*'), Rec);
  if Result then
    FindClose(Rec)
  else
    MsgBox('.NET 10 Runtime (x64) is required. Install it from https://dotnet.microsoft.com/download/dotnet/10.0 and run this setup again.', mbCriticalError, MB_OK);
end;

// Saat uninstall, tanya apakah data (database terenkripsi + vault + backup otomatis) ikut dihapus. Bawaan: TIDAK (data aman).
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  DataDir: String;
begin
  if CurUninstallStep = usPostUninstall then
  begin
    DataDir := ExpandConstant('{userappdata}') + DataSubDir;
    if DirExists(DataDir) then
    begin
      if MsgBox('Delete the Fingering data too?' + #13#10 + #13#10 + DataDir + #13#10 + #13#10 +
                'It holds the encrypted database, the key vault and automatic backups. Without them (and the recovery code) the data cannot be restored. ' +
                'Choose No to keep it (recommended if you plan to reinstall).',
                mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
        DelTree(DataDir, True, True, True);
    end;
  end;
end;
