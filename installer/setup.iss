; Inno Setup Script for ChatApp
; This creates a Windows installer that bundles the WinUI app and compiled Python backend

#define AppName "AI Chat Assistant"
#define AppVersion "1.0.0"
#define AppPublisher "ChatApp"
#define AppURL "https://github.com/yourusername/chat-app"
#define AppExeName "App.exe"
#define BackendExeName "chat_backend.exe"

[Setup]
AppId={{A1B2C3D4-E5F6-4A5B-8C9D-0E1F2A3B4C5D}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher={#AppPublisher}
AppPublisherURL={#AppURL}
AppSupportURL={#AppURL}
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
AllowNoIcons=yes
LicenseFile=
OutputDir=output
OutputBaseFilename=ChatAppSetup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "quicklaunchicon"; Description: "{cm:CreateQuickLaunchIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked; OnlyBelowVersion: 6.1; Check: not IsAdminInstallMode

[Files]
; WinUI 3 Application files
; Build output is typically in bin\Release\net8.0-windows10.0.19041.0\ (without x64 and win10-x64 subdirectories)
Source: "..\App\bin\Release\net8.0-windows10.0.19041.0\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Compiled Python backend executable (bundled with Python runtime via PyInstaller)
Source: "..\backend\dist\chat_backend.exe"; DestDir: "{app}\backend"; Flags: ignoreversion
; Optional: Include .env file if it exists (WARNING: Contains sensitive API key! Not recommended for production)
; Only included if .env file is present in backend directory during build
Source: "..\backend\.env"; DestDir: "{app}\backend"; Flags: ignoreversion; Check: EnvFileExists
; .NET Runtime (if not already installed)
; Note: .NET 8 runtime should be installed separately or bundled
; Source: "..\runtime\*"; DestDir: "{app}\runtime"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{group}\{cm:UninstallProgram,{#AppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: desktopicon
Name: "{userappdata}\Microsoft\Internet Explorer\Quick Launch\{#AppName}"; Filename: "{app}\{#AppExeName}"; Tasks: quicklaunchicon

[Run]
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(AppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}"

[Code]
function EnvFileExists(): Boolean;
begin
  // Check if .env file exists in backend directory
  // This function is used by the [Files] section to conditionally include .env file
  Result := FileExists(ExpandConstant('{src}\..\backend\.env'));
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  // Check for .NET 8 runtime
  if not RegKeyExists(HKEY_LOCAL_MACHINE, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost') then
  begin
    MsgBox('.NET 8 Runtime is required. Please install it from https://dotnet.microsoft.com/download', mbError, MB_OK);
    Result := False;
  end;
end;
