# PowerShell script to build the complete installer
# This script:
# 1. Builds the Python backend with PyInstaller
# 2. Builds the WinUI 3 application
# 3. Creates the Inno Setup installer

param(
    [string]$Configuration = "Release",
    [string]$Platform = "x64"
)

$ErrorActionPreference = "Stop"

Write-Host "=== Building ChatApp Installer ===" -ForegroundColor Cyan

# Get script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir = Split-Path -Parent $ScriptDir

# Check for API key environment variable (for embedding in executable)
$apiKey = $env:ANTHROPIC_API_KEY
if ($apiKey) {
    Write-Host "`n[INFO] ANTHROPIC_API_KEY found - will be embedded in executable" -ForegroundColor Cyan
    Write-Host "        Production build recommended: API key will be embedded in chat_backend.exe" -ForegroundColor Green
} else {
    Write-Host "`n[WARNING] ANTHROPIC_API_KEY not set - production build will fail unless .env file is provided" -ForegroundColor Yellow
    Write-Host "          To embed API key (recommended for production):" -ForegroundColor Gray
    Write-Host "            `$env:ANTHROPIC_API_KEY = 'sk-ant-your-key-here'" -ForegroundColor Gray
    Write-Host "            Then run: .\installer\build_installer.ps1" -ForegroundColor Gray
}

# Check for .env file in backend directory (will be included in installer if present)
$BackendDir = Join-Path $RootDir "backend"
$envFilePath = Join-Path $BackendDir ".env"
if (Test-Path $envFilePath) {
    Write-Host "`n[WARNING] .env file found in backend directory - will be included in installer" -ForegroundColor Yellow
    Write-Host "          This contains your API key and is not recommended for production builds." -ForegroundColor Yellow
    Write-Host "          For production, remove .env and embed the key instead (see above)." -ForegroundColor Yellow
} else {
    if (-not $apiKey) {
        Write-Host "`n[NOTE] No .env file found - installed app will fail unless API key is embedded" -ForegroundColor Gray
    }
}

# Step 1: Build Python backend
Write-Host "`n[1/3] Building Python backend..." -ForegroundColor Yellow
$BackendDir = Join-Path $RootDir "backend"
Push-Location $BackendDir

try {
    # Install build dependencies
    Write-Host "Installing build dependencies..." -ForegroundColor Gray
    python -m pip install -r requirements-build.txt --quiet 2>$null
    
    # Run build script (suppress stderr to avoid false errors from PyInstaller INFO messages)
    # Note: ANTHROPIC_API_KEY environment variable is inherited by Python process
    Write-Host "Running PyInstaller..." -ForegroundColor Gray
    $ErrorActionPreference = "Continue"  # Temporarily disable Stop to allow stderr output
    python build_backend.py 2>&1 | Out-Null
    $ErrorActionPreference = "Stop"  # Re-enable Stop
    $buildExitCode = $LASTEXITCODE
    
    if ($buildExitCode -ne 0) {
        throw "Python backend build failed with exit code $buildExitCode"
    }
    
    if (-not (Test-Path "dist\chat_backend.exe")) {
        throw "Python backend build failed - chat_backend.exe not found"
    }
    
    Write-Host "[OK] Python backend built successfully" -ForegroundColor Green
}
catch {
    Write-Host "[ERROR] Python backend build failed: $_" -ForegroundColor Red
    Pop-Location
    exit 1
}
finally {
    Pop-Location
}

# Step 2: Build WinUI 3 application
Write-Host "`n[2/3] Building WinUI 3 application..." -ForegroundColor Yellow
$AppDir = Join-Path $RootDir "App"
Push-Location $AppDir

try {
    Write-Host "Restoring NuGet packages..." -ForegroundColor Gray
    dotnet restore --verbosity quiet
    
    Write-Host "Building application..." -ForegroundColor Gray
    dotnet build -c $Configuration --no-restore
    
    # Check multiple possible output paths for WinUI 3 app
    # WinUI 3 build output doesn't include Platform in path for standard builds
    $possiblePaths = @(
        (Join-Path $AppDir "bin\$Platform\$Configuration\net8.0-windows10.0.19041.0\win10-x64\ChatApp.exe"),
        (Join-Path $AppDir "bin\$Configuration\net8.0-windows10.0.19041.0\win10-x64\ChatApp.exe"),
        (Join-Path $AppDir "bin\$Configuration\net8.0-windows10.0.19041.0\ChatApp.exe"),
        (Join-Path $AppDir "bin\$Configuration\net8.0-windows10.0.19041.0\App.exe")
    )
    
    $ExePath = $null
    foreach ($path in $possiblePaths) {
        if (Test-Path $path) {
            $ExePath = $path
            break
        }
    }
    
    # For WinUI 3, build output is App.dll - verify it exists
    if (-not $ExePath) {
        $dllPath = Join-Path $AppDir "bin\$Configuration\net8.0-windows10.0.19041.0\App.dll"
        if (Test-Path $dllPath) {
            Write-Host "Build output found (App.dll) - WinUI 3 apps are DLL-based" -ForegroundColor Gray
            $ExePath = $dllPath  # Use DLL for reference, installer will handle proper packaging
        }
    }
    
    if (-not $ExePath) {
        throw "WinUI app build output not found. Checked: $($possiblePaths -join ', ')"
    }
    
    Write-Host "[OK] WinUI 3 application built successfully" -ForegroundColor Green
}
catch {
    Write-Host "[ERROR] WinUI 3 application build failed: $_" -ForegroundColor Red
    Pop-Location
    exit 1
}
finally {
    Pop-Location
}

# Step 3: Create installer with Inno Setup
Write-Host "`n[3/3] Creating installer..." -ForegroundColor Yellow

# Check if Inno Setup is installed
$InnoSetupCompiler = "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
if (-not (Test-Path $InnoSetupCompiler)) {
    $InnoSetupCompiler = "C:\Program Files\Inno Setup 6\ISCC.exe"
}

if (-not (Test-Path $InnoSetupCompiler)) {
    Write-Host "[ERROR] Inno Setup not found. Please install Inno Setup 6 from https://jrsoftware.org/isdl.php" -ForegroundColor Red
    Write-Host "  Expected location: $InnoSetupCompiler" -ForegroundColor Gray
    exit 1
}

$SetupScript = Join-Path $ScriptDir "setup.iss"
$OutputDir = Join-Path $ScriptDir "output"
$InstallerPath = Join-Path $OutputDir "ChatAppSetup.exe"

# Create output directory
if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir | Out-Null
}

try {
    Write-Host "Compiling installer..." -ForegroundColor Gray
    & $InnoSetupCompiler $SetupScript
    
    if (Test-Path $InstallerPath) {
        Write-Host "[OK] Installer created successfully!" -ForegroundColor Green
        Write-Host "  Location: $InstallerPath" -ForegroundColor Cyan
    }
    else {
        throw "Installer not found after compilation"
    }
}
catch {
    Write-Host "[ERROR] Installer creation failed: $_" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=== Build Complete ===" -ForegroundColor Cyan
Write-Host ('Installer ready: ' + $InstallerPath) -ForegroundColor Green
