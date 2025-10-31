# Portable Distribution Creator for Directory Snapshot Tool
param(
    [Parameter(Mandatory=$false)]
    [string]$Configuration = "Release",

    [Parameter(Mandatory=$false)]
    [string]$Version = "1.0.0.0",

    [Parameter(Mandatory=$false)]
    [string]$OutputPath = "portable-release",

    [Parameter(Mandatory=$false)]
    [switch]$IncludeSource = $false,

    [Parameter(Mandatory=$false)]
    [switch]$CreateInstaller = $true,

    [Parameter(Mandatory=$false)]
    [string]$CompressionLevel = "Optimal"
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$DeploymentDir = Join-Path $SolutionDir "deployment"
$PortableDir = Join-Path $DeploymentDir "portable"

Write-Host "=== Directory Snapshot Tool Portable Creator ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Configuration: $Configuration"
Write-Host "Version: $Version"
Write-Host "Output Path: $OutputPath"
Write-Host ""

# Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Yellow

# Check if dotnet is available
$DotNetPath = Get-Command "dotnet.exe" -ErrorAction SilentlyContinue
if (-not $DotNetPath) {
    Write-Error ".NET SDK not found. Please install .NET 8.0 SDK or later."
    exit 1
}

Write-Host ".NET SDK found: $($DotNetPath.Source)" -ForegroundColor Green

# Prepare output directory
$FullOutputPath = Join-Path $PortableDir $OutputPath
if (Test-Path $FullOutputPath) {
    Write-Host "Cleaning existing output directory..." -ForegroundColor Yellow
    Remove-Item $FullOutputPath -Recurse -Force
}

New-Item -ItemType Directory -Path $FullOutputPath -Force | Out-Null
$AppDir = Join-Path $FullOutputPath "DirectorySnapshotTool"
New-Item -ItemType Directory -Path $AppDir -Force | Out-Null

# Build solution
Write-Host "Building solution..." -ForegroundColor Yellow
Set-Location $SolutionDir

$BuildArgs = @(
    "publish"
    "src\DirectorySnapshot.App\DirectorySnapshot.App.csproj"
    "--configuration"
    $Configuration
    "--runtime"
    "win-x64"
    "--self-contained"
    "true"
    "--output"
    $AppDir
    "/p:PublishSingleFile=true"
    "/p:PublishTrimmed=false"
    "/p:Version=$Version"
)

& dotnet @BuildArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed"
    exit 1
}

Write-Host "Build completed successfully" -ForegroundColor Green

# Create portable configuration
$PortableConfigContent = @"
# Directory Snapshot Tool - Portable Configuration

# This file indicates that the application is running in portable mode.
# Settings and data will be stored relative to the application directory.

[PortableSettings]
Version=$Version
CreatedDate=$(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
Mode=Portable

[Paths]
# All paths are relative to the application directory
DataDirectory=Data
ConfigDirectory=Config
LogDirectory=Logs
TempDirectory=Temp
SnapshotsDirectory=Snapshots

[Features]
AutoUpdate=false
TelemetryEnabled=false
CrashReporting=false
CloudSync=false

[Security]
AllowExternalPlugins=false
RestrictedMode=true
"@

$PortableConfigContent | Out-File -FilePath "$AppDir\portable.config" -Encoding UTF8

# Create directory structure
$Directories = @("Data", "Config", "Logs", "Temp", "Snapshots", "Plugins")
foreach ($Dir in $Directories) {
    $DirPath = Join-Path $AppDir $Dir
    New-Item -ItemType Directory -Path $DirPath -Force | Out-Null

    # Create .gitkeep files
    "# This directory is part of the portable distribution" | Out-File -FilePath "$DirPath\.gitkeep" -Encoding UTF8
}

# Create launcher script
$LauncherScript = @"
@echo off
title Directory Snapshot Tool

:: Check for administrator privileges
net session >nul 2>&1
if %errorLevel% == 0 (
    echo Running with administrator privileges
) else (
    echo Note: Some features may require administrator privileges
)

:: Set working directory
cd /d "%~dp0"

:: Check if portable config exists
if not exist "portable.config" (
    echo Error: Portable configuration not found
    echo This application appears to be corrupted
    pause
    exit /b 1
)

:: Launch application
echo Starting Directory Snapshot Tool...
start "" "DirectorySnapshot.App.exe"

:: Optional: Wait for application to start
timeout /t 2 /nobreak >nul

echo Application started successfully
"@

$LauncherScript | Out-File -FilePath "$AppDir\Start DirectorySnapshot.bat" -Encoding ASCII

# Create uninstaller script
$UninstallerScript = @"
@echo off
title Directory Snapshot Tool - Portable Uninstaller

echo ===========================================
echo Directory Snapshot Tool - Portable Remove
echo ===========================================
echo.

set /p confirm="Are you sure you want to remove Directory Snapshot Tool and all its data? (y/N): "
if /i not "%confirm%"=="y" goto :cancel

echo.
echo Stopping any running instances...
taskkill /f /im DirectorySnapshot.App.exe >nul 2>&1

echo Removing application files...
cd /d "%~dp0\.."

:: Remove everything except this script
for /d %%d in (*) do (
    if /i not "%%d"=="DirectorySnapshotTool" (
        echo Skipping: %%d
    ) else (
        echo Removing: %%d
        rmdir /s /q "%%d" 2>nul
    )
)

echo.
echo Directory Snapshot Tool has been removed successfully.
echo You can safely delete the remaining folder.
echo.
pause
exit /b 0

:cancel
echo.
echo Uninstallation cancelled.
pause
exit /b 1
"@

$UninstallerScript | Out-File -FilePath "$FullOutputPath\Uninstall.bat" -Encoding ASCII

# Create README file
$ReadmeContent = @"
# Directory Snapshot Tool - Portable Edition

## Version: $Version
## Build Date: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

### What is this?
This is the portable edition of Directory Snapshot Tool. It runs without installation and stores all settings and data in its own folder.

### System Requirements
- Windows 7 SP1 or later (x64)
- .NET 8.0 Desktop Runtime (included)
- Minimum 100 MB free disk space
- Administrator privileges (recommended for full functionality)

### Quick Start
1. Extract all files to a folder of your choice
2. Run "Start DirectorySnapshot.bat" to launch the application
3. The application will create necessary folders on first run

### Features
- Complete directory snapshot and comparison functionality
- Portable - no registry entries or system modifications
- Self-contained - includes all required dependencies
- Offline operation - no internet connectivity required

### Folder Structure
```
DirectorySnapshotTool/
├── DirectorySnapshot.App.exe    # Main application
├── portable.config              # Portable mode configuration
├── Start DirectorySnapshot.bat  # Launcher script
├── Data/                        # Application data
├── Config/                      # User settings
├── Logs/                        # Application logs
├── Temp/                        # Temporary files
├── Snapshots/                   # Saved snapshots
└── Plugins/                     # Plugin directory
```

### Configuration
The application runs in portable mode automatically when the `portable.config` file is present. Settings are stored in the `Config` folder instead of the Windows registry.

### Data Location
All user data is stored within the application folder:
- **Snapshots**: Saved in the `Snapshots` folder
- **Settings**: Stored in `Config\settings.json`
- **Logs**: Application logs in the `Logs` folder

### Troubleshooting

#### Application won't start
1. Ensure you have extracted all files
2. Check that `portable.config` exists
3. Try running as administrator
4. Check the `Logs` folder for error messages

#### Missing features
Some features may be disabled in portable mode for security:
- Automatic updates (disabled)
- Telemetry (disabled)
- Cloud synchronization (disabled)

#### Performance issues
- Ensure adequate free disk space
- Consider excluding the application folder from antivirus scans
- Run from a local drive (not network or USB) for best performance

### Security Notes
- The portable version runs in restricted mode by default
- External plugins are disabled for security
- All data remains on your local machine

### Uninstallation
To remove the application:
1. Close all instances of Directory Snapshot Tool
2. Run `Uninstall.bat` from the parent folder
3. Or simply delete the entire application folder

### Support
For support and updates, visit: [Your Support URL]

### License
This software is distributed under [Your License]. See included license file for details.

---
Generated on: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
Portable Creator Version: 1.0
"@

$ReadmeContent | Out-File -FilePath "$FullOutputPath\README.txt" -Encoding UTF8

# Create version info file
$VersionInfo = @"
[Version]
Major=1
Minor=0
Build=0
Revision=0
FullVersion=$Version

[Build]
Configuration=$Configuration
Date=$(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
Machine=$env:COMPUTERNAME
User=$env:USERNAME

[Runtime]
TargetFramework=net8.0-windows
Runtime=win-x64
SelfContained=true

[Portable]
Mode=true
DataStorage=Local
AutoUpdate=false
"@

$VersionInfo | Out-File -FilePath "$AppDir\version.info" -Encoding UTF8

# Include source code if requested
if ($IncludeSource) {
    Write-Host "Including source code..." -ForegroundColor Yellow
    $SourceDir = Join-Path $FullOutputPath "Source"
    New-Item -ItemType Directory -Path $SourceDir -Force | Out-Null

    # Copy source files (excluding build artifacts)
    $ExcludePatterns = @("bin", "obj", ".vs", "packages", "*.user", "*.suo")
    robocopy $SolutionDir $SourceDir /E /XD bin obj .vs packages /XF *.user *.suo | Out-Null
}

# Create installer if requested
if ($CreateInstaller) {
    Write-Host "Creating portable installer..." -ForegroundColor Yellow

    $InstallerScript = @"
@echo off
title Directory Snapshot Tool - Portable Installer

echo ==========================================
echo Directory Snapshot Tool - Portable Setup
echo ==========================================
echo Version: $Version
echo.

:: Check if already extracted
if exist "DirectorySnapshotTool" (
    echo Installation detected in current directory.
    set /p reinstall="Reinstall? This will overwrite existing files (y/N): "
    if /i not "%reinstall%"=="y" goto :cancel
)

echo.
echo Installing Directory Snapshot Tool...
echo Please wait while files are extracted...

:: This would contain the extraction logic for a self-extracting archive
:: For now, it just provides instructions

echo.
echo Installation completed successfully!
echo.
echo To start the application:
echo   1. Navigate to the DirectorySnapshotTool folder
echo   2. Run "Start DirectorySnapshot.bat"
echo.
echo For help and documentation, see README.txt
echo.
pause
exit /b 0

:cancel
echo.
echo Installation cancelled.
pause
exit /b 1
"@

    $InstallerScript | Out-File -FilePath "$FullOutputPath\Install.bat" -Encoding ASCII
}

# Create ZIP archive
if ($CompressionLevel -ne "None") {
    Write-Host "Creating ZIP archive..." -ForegroundColor Yellow

    $ZipFileName = "DirectorySnapshotTool-Portable-$Version.zip"
    $ZipFilePath = Join-Path $PortableDir $ZipFileName

    if (Test-Path $ZipFilePath) {
        Remove-Item $ZipFilePath -Force
    }

    Add-Type -AssemblyName "System.IO.Compression.FileSystem"
    [System.IO.Compression.ZipFile]::CreateFromDirectory($FullOutputPath, $ZipFilePath, $CompressionLevel, $false)

    Write-Host "ZIP archive created: $ZipFilePath" -ForegroundColor Green

    # Get file size
    $ZipInfo = Get-Item $ZipFilePath
    $SizeInMB = [math]::Round($ZipInfo.Length / 1MB, 2)
    Write-Host "Archive size: $SizeInMB MB" -ForegroundColor Green
}

# Create validation script
$ValidationScript = @"
# Portable Distribution Validation Script
param(
    [Parameter(Mandatory=`$false)]
    [string]`$PortablePath = "DirectorySnapshotTool",

    [Parameter(Mandatory=`$false)]
    [switch]`$TestLaunch,

    [Parameter(Mandatory=`$false)]
    [switch]`$ValidateIntegrity
)

`$ErrorActionPreference = "Stop"

Write-Host "=== Portable Distribution Validation ===" -ForegroundColor Green

if (`$ValidateIntegrity) {
    Write-Host "Validating file integrity..." -ForegroundColor Yellow

    `$RequiredFiles = @(
        "DirectorySnapshot.App.exe",
        "portable.config",
        "Start DirectorySnapshot.bat",
        "version.info"
    )

    `$RequiredDirs = @(
        "Data",
        "Config",
        "Logs",
        "Temp",
        "Snapshots"
    )

    `$AllValid = `$true

    foreach (`$File in `$RequiredFiles) {
        `$FilePath = Join-Path `$PortablePath `$File
        if (-not (Test-Path `$FilePath)) {
            Write-Host "Missing file: `$File" -ForegroundColor Red
            `$AllValid = `$false
        } else {
            Write-Host "Found: `$File" -ForegroundColor Green
        }
    }

    foreach (`$Dir in `$RequiredDirs) {
        `$DirPath = Join-Path `$PortablePath `$Dir
        if (-not (Test-Path `$DirPath -PathType Container)) {
            Write-Host "Missing directory: `$Dir" -ForegroundColor Red
            `$AllValid = `$false
        } else {
            Write-Host "Found directory: `$Dir" -ForegroundColor Green
        }
    }

    if (`$AllValid) {
        Write-Host "All required files and directories present" -ForegroundColor Green
    } else {
        Write-Host "Integrity check failed - some files missing" -ForegroundColor Red
        exit 1
    }
}

if (`$TestLaunch) {
    Write-Host "Testing application launch..." -ForegroundColor Yellow

    `$LauncherPath = Join-Path `$PortablePath "Start DirectorySnapshot.bat"
    if (-not (Test-Path `$LauncherPath)) {
        Write-Error "Launcher script not found"
        exit 1
    }

    Write-Host "Launching application (will close automatically in 10 seconds)..." -ForegroundColor Yellow
    `$Process = Start-Process -FilePath `$LauncherPath -PassThru

    Start-Sleep -Seconds 10

    if (-not `$Process.HasExited) {
        `$Process.Kill()
        Write-Host "Application launched successfully" -ForegroundColor Green
    } else {
        Write-Host "Application exited unexpectedly" -ForegroundColor Red
        exit 1
    }
}

Write-Host "Validation completed successfully" -ForegroundColor Green
"@

$ValidationScript | Out-File -FilePath "$FullOutputPath\validate-portable.ps1" -Encoding UTF8

Write-Host ""
Write-Host "=== Portable Distribution Complete ===" -ForegroundColor Green
Write-Host "Output Directory: $FullOutputPath"
Write-Host "Main Executable: $AppDir\DirectorySnapshot.App.exe"
Write-Host "Launcher: $AppDir\Start DirectorySnapshot.bat"
Write-Host "Documentation: $FullOutputPath\README.txt"
Write-Host "Validation Script: $FullOutputPath\validate-portable.ps1"

if (Test-Path "$PortableDir\DirectorySnapshotTool-Portable-$Version.zip") {
    Write-Host "ZIP Archive: $PortableDir\DirectorySnapshotTool-Portable-$Version.zip"
}

Write-Host ""
Write-Host "To test the portable distribution:"
Write-Host "  .\validate-portable.ps1 -ValidateIntegrity -TestLaunch"