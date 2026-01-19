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

function IsDotNet8Installed(): Boolean;
var
  ReleaseRegPath: String;
  ReleaseValue: String;
begin
  Result := False;
  
  // Check for .NET runtime in registry
  // Path: HKEY_LOCAL_MACHINE\SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost
  if RegKeyExists(HKEY_LOCAL_MACHINE, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost') then
  begin
    // Check if any .NET 8 version is installed
    // .NET 8 versions start with 8.x (e.g., 8.0.0, 8.0.1, 8.0.2, etc.)
    ReleaseRegPath := 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedhost';
    if RegQueryStringValue(HKEY_LOCAL_MACHINE, ReleaseRegPath, 'Version', ReleaseValue) then
    begin
      // Check if version starts with "8." for .NET 8
      if (Length(ReleaseValue) >= 2) and (Copy(ReleaseValue, 1, 2) = '8.') then
      begin
        Result := True;
      end;
    end;
    
    // Alternative check: Look for .NET 8 specifically
    // .NET 8 runtime registry path
    if RegKeyExists(HKEY_LOCAL_MACHINE, 'SOFTWARE\WOW6432Node\dotnet\Setup\InstalledVersions\x64\sharedhost') then
    begin
      if RegQueryStringValue(HKEY_LOCAL_MACHINE, 'SOFTWARE\WOW6432Node\dotnet\Setup\InstalledVersions\x64\sharedhost', 'Version', ReleaseValue) then
      begin
        if (Length(ReleaseValue) >= 2) and (Copy(ReleaseValue, 1, 2) = '8.') then
        begin
          Result := True;
        end;
      end;
    end;
  end;
end;

function InitializeSetup(): Boolean;
var
  Response: Integer;
  ErrorCode: Integer;
begin
  Result := True;
  
  // Check if .NET 8 runtime is installed
  if not IsDotNet8Installed() then
  begin
    // Show dialog asking user if they want to download .NET 8
    Response := MsgBox(
      'This application requires .NET 8 Runtime to be installed.' + #13#10 + #13#10 +
      'Would you like to open the .NET 8 download page in your browser now?' + #13#10 + #13#10 +
      'Click "Yes" to open the download page, or "No" to cancel installation.', 
      mbConfirmation, 
      MB_YESNO or MB_DEFBUTTON1
    );
    
    if Response = IDYES then
    begin
      // Open .NET 8 Desktop Runtime download page (required for WinUI 3 apps)
      ShellExec('open', 
        'https://dotnet.microsoft.com/en-us/download/dotnet/thank-you/runtime-desktop-8.0-windows-x64-installer',
        '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
      
      // Show message with instructions
      MsgBox(
        'The .NET 8 Runtime download page has been opened in your browser.' + #13#10 + #13#10 +
        'Please:' + #13#10 +
        '1. Download and install .NET 8 Runtime' + #13#10 +
        '2. Run this installer again after installation is complete' + #13#10 + #13#10 +
        'This installer will now exit.',
        mbInformation,
        MB_OK
      );
    end;
    
    // Cancel installation (user will need to run installer again after installing .NET)
    Result := False;
  end;
end;
