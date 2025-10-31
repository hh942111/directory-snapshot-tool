# Build MSI Installer Script for Directory Snapshot Tool
param(
    [Parameter(Mandatory=$false)]
    [string]$Configuration = "Release",

    [Parameter(Mandatory=$false)]
    [string]$Platform = "Any CPU",

    [Parameter(Mandatory=$false)]
    [string]$Version = "1.0.0.0",

    [Parameter(Mandatory=$false)]
    [string]$SigningCertificate = "",

    [Parameter(Mandatory=$false)]
    [string]$OutputPath = "bin\installer"
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$DeploymentDir = Join-Path $SolutionDir "deployment"
$MSIDir = Join-Path $DeploymentDir "msi"

Write-Host "=== Directory Snapshot Tool MSI Builder ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Configuration: $Configuration"
Write-Host "Platform: $Platform"
Write-Host "Version: $Version"
Write-Host ""

# Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Yellow

# Check if WiX Toolset is installed
$WiXPath = Get-Command "candle.exe" -ErrorAction SilentlyContinue
if (-not $WiXPath) {
    Write-Error "WiX Toolset not found. Please install WiX Toolset 3.11 or later."
    exit 1
}

$LightPath = Get-Command "light.exe" -ErrorAction SilentlyContinue
if (-not $LightPath) {
    Write-Error "WiX Light tool not found. Please install WiX Toolset 3.11 or later."
    exit 1
}

Write-Host "WiX Toolset found: $($WiXPath.Source)" -ForegroundColor Green

# Clean and build solution
Write-Host "Building solution..." -ForegroundColor Yellow
Set-Location $SolutionDir

$BuildArgs = @(
    "DirectorySnapshotTool.sln"
    "/p:Configuration=$Configuration"
    "/p:Platform=`"$Platform`""
    "/p:Version=$Version"
    "/verbosity:minimal"
)

& dotnet build @BuildArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "Solution build failed"
    exit 1
}

Write-Host "Solution built successfully" -ForegroundColor Green

# Prepare output directory
$OutputDir = Join-Path $MSIDir $OutputPath
if (Test-Path $OutputDir) {
    Remove-Item $OutputDir -Recurse -Force
}
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null

# Set WiX variables for project outputs
$AppProjectDir = Join-Path $SolutionDir "src\DirectorySnapshot.App"
$CoreProjectDir = Join-Path $SolutionDir "src\DirectorySnapshot.Core"
$UIProjectDir = Join-Path $SolutionDir "src\DirectorySnapshot.UI"
$InfraProjectDir = Join-Path $SolutionDir "src\DirectorySnapshot.Infrastructure"
$HotkeysProjectDir = Join-Path $SolutionDir "src\DirectorySnapshot.Hotkeys"

$WiXVariables = @(
    "-dDirectorySnapshot.App.TargetPath=$AppProjectDir\bin\$Configuration\net8.0-windows\DirectorySnapshot.App.exe"
    "-dDirectorySnapshot.App.TargetDir=$AppProjectDir\bin\$Configuration\net8.0-windows\"
    "-dDirectorySnapshot.Core.TargetPath=$CoreProjectDir\bin\$Configuration\net8.0\DirectorySnapshot.Core.dll"
    "-dDirectorySnapshot.UI.TargetPath=$UIProjectDir\bin\$Configuration\net8.0-windows\DirectorySnapshot.UI.dll"
    "-dDirectorySnapshot.Infrastructure.TargetPath=$InfraProjectDir\bin\$Configuration\net8.0\DirectorySnapshot.Infrastructure.dll"
    "-dDirectorySnapshot.Hotkeys.TargetPath=$HotkeysProjectDir\bin\$Configuration\net8.0-windows\DirectorySnapshot.Hotkeys.dll"
)

# Compile WiX source
Write-Host "Compiling WiX source..." -ForegroundColor Yellow
Set-Location $MSIDir

$CandleArgs = @(
    "DirectorySnapshot.wxs"
    "-o"
    "$OutputDir\"
) + $WiXVariables

& candle.exe @CandleArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "WiX compilation failed"
    exit 1
}

Write-Host "WiX source compiled successfully" -ForegroundColor Green

# Link MSI
Write-Host "Linking MSI..." -ForegroundColor Yellow

$MSIFileName = "DirectorySnapshotTool-$Version.msi"
$LightArgs = @(
    "$OutputDir\DirectorySnapshot.wixobj"
    "-o"
    "$OutputDir\$MSIFileName"
    "-ext"
    "WixUIExtension"
    "-cultures:en-us"
)

& light.exe @LightArgs
if ($LASTEXITCODE -ne 0) {
    Write-Error "MSI linking failed"
    exit 1
}

Write-Host "MSI created successfully: $OutputDir\$MSIFileName" -ForegroundColor Green

# Sign MSI if certificate provided
if ($SigningCertificate) {
    Write-Host "Signing MSI..." -ForegroundColor Yellow

    $SignToolPath = Get-Command "signtool.exe" -ErrorAction SilentlyContinue
    if (-not $SignToolPath) {
        Write-Warning "SignTool not found. Skipping code signing."
    } else {
        $SignArgs = @(
            "sign"
            "/f"
            $SigningCertificate
            "/t"
            "http://timestamp.digicert.com"
            "/v"
            "$OutputDir\$MSIFileName"
        )

        & signtool.exe @SignArgs
        if ($LASTEXITCODE -eq 0) {
            Write-Host "MSI signed successfully" -ForegroundColor Green
        } else {
            Write-Warning "MSI signing failed, but continuing..."
        }
    }
}

# Generate installation validation script
$ValidationScript = @"
# MSI Installation Validation Script
param(
    [Parameter(Mandatory=`$true)]
    [string]`$MSIPath,

    [Parameter(Mandatory=`$false)]
    [switch]`$Uninstall
)

`$ErrorActionPreference = "Stop"

if (`$Uninstall) {
    Write-Host "Uninstalling Directory Snapshot Tool..." -ForegroundColor Yellow
    & msiexec.exe /x "`$MSIPath" /quiet /l*v uninstall.log
} else {
    Write-Host "Installing Directory Snapshot Tool..." -ForegroundColor Yellow
    & msiexec.exe /i "`$MSIPath" /quiet /l*v install.log
}

if (`$LASTEXITCODE -eq 0) {
    Write-Host "Operation completed successfully" -ForegroundColor Green
} else {
    Write-Error "Operation failed with exit code `$LASTEXITCODE"
}
"@

$ValidationScript | Out-File -FilePath "$OutputDir\validate-install.ps1" -Encoding UTF8

Write-Host ""
Write-Host "=== Build Complete ===" -ForegroundColor Green
Write-Host "MSI File: $OutputDir\$MSIFileName"
Write-Host "Validation Script: $OutputDir\validate-install.ps1"
Write-Host ""
Write-Host "To test installation:"
Write-Host "  .\validate-install.ps1 -MSIPath '$MSIFileName'"
Write-Host "To test uninstallation:"
Write-Host "  .\validate-install.ps1 -MSIPath '$MSIFileName' -Uninstall"