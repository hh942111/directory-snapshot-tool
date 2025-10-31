# Comprehensive Deployment Testing Script for Directory Snapshot Tool
# This script validates all deployment artifacts and installation methods

param(
    [Parameter(Mandatory=$false)]
    [string]$TestSuite = "all",  # all, msi, clickonce, portable, integration

    [Parameter(Mandatory=$false)]
    [string]$Version = "1.0.0.0",

    [Parameter(Mandatory=$false)]
    [string]$TestEnvironment = "local",  # local, vm, staging

    [Parameter(Mandatory=$false)]
    [switch]$CleanupAfterTests = $true,

    [Parameter(Mandatory=$false)]
    [string]$OutputPath = "test-results",

    [Parameter(Mandatory=$false)]
    [int]$TimeoutMinutes = 30
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$DeploymentDir = Join-Path $SolutionDir "deployment"
$OutputDir = Join-Path $ScriptDir $OutputPath

Write-Host "=== Directory Snapshot Tool Deployment Tests ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Test Suite: $TestSuite"
Write-Host "Version: $Version"
Write-Host "Environment: $TestEnvironment"
Write-Host ""

# Create output directory
if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

# Test results tracking
$TestResults = @{
    StartTime = Get-Date
    TestSuite = $TestSuite
    Version = $Version
    Environment = $TestEnvironment
    Tests = @()
    Summary = @{
        Total = 0
        Passed = 0
        Failed = 0
        Skipped = 0
    }
}

# Function to log test results
function Add-TestResult {
    param(
        [string]$TestName,
        [string]$Status,  # Passed, Failed, Skipped
        [string]$Message = "",
        [string]$Details = "",
        [timespan]$Duration = [timespan]::Zero
    )

    $result = @{
        Name = $TestName
        Status = $Status
        Message = $Message
        Details = $Details
        Duration = $Duration
        Timestamp = Get-Date
    }

    $TestResults.Tests += $result
    $TestResults.Summary.Total++
    $TestResults.Summary.$Status++

    $color = switch ($Status) {
        "Passed" { "Green" }
        "Failed" { "Red" }
        "Skipped" { "Yellow" }
    }

    Write-Host "[$Status] $TestName" -ForegroundColor $color
    if ($Message) {
        Write-Host "  $Message" -ForegroundColor Gray
    }
}

# Function to test MSI installation
function Test-MSIInstallation {
    param([string]$MSIPath)

    Write-Host "Testing MSI Installation..." -ForegroundColor Yellow

    if (-not (Test-Path $MSIPath)) {
        Add-TestResult "MSI File Exists" "Failed" "MSI file not found: $MSIPath"
        return
    }

    Add-TestResult "MSI File Exists" "Passed" "Found: $MSIPath"

    # Test MSI properties
    try {
        $msiInfo = Get-ItemProperty $MSIPath
        Add-TestResult "MSI File Properties" "Passed" "Size: $([math]::Round($msiInfo.Length / 1MB, 2)) MB"

        # Test MSI signature
        $signature = Get-AuthenticodeSignature $MSIPath
        if ($signature.Status -eq "Valid") {
            Add-TestResult "MSI Digital Signature" "Passed" "Signed by: $($signature.SignerCertificate.Subject)"
        } else {
            Add-TestResult "MSI Digital Signature" "Failed" "Invalid or missing signature"
        }
    } catch {
        Add-TestResult "MSI File Properties" "Failed" $_.Exception.Message
    }

    # Test silent installation
    $startTime = Get-Date
    try {
        Write-Host "  Installing MSI silently..." -ForegroundColor Cyan

        $installArgs = @(
            "/i"
            "`"$MSIPath`""
            "/quiet"
            "/norestart"
            "/l*v"
            "`"$OutputDir\msi-install.log`""
        )

        $process = Start-Process -FilePath "msiexec.exe" -ArgumentList $installArgs -Wait -PassThru
        $duration = (Get-Date) - $startTime

        if ($process.ExitCode -eq 0) {
            Add-TestResult "MSI Silent Installation" "Passed" "Installation completed" -Duration $duration

            # Check if application is installed
            $installPath = Get-ItemProperty "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*" |
                           Where-Object { $_.DisplayName -like "*Directory Snapshot*" }

            if ($installPath) {
                Add-TestResult "MSI Registry Entries" "Passed" "Found in: $($installPath.InstallLocation)"

                # Test application launch
                $exePath = Join-Path $installPath.InstallLocation "DirectorySnapshot.App.exe"
                if (Test-Path $exePath) {
                    Add-TestResult "MSI Application Files" "Passed" "Executable found: $exePath"

                    # Test application startup
                    try {
                        $appProcess = Start-Process -FilePath $exePath -PassThru
                        Start-Sleep -Seconds 5

                        if (-not $appProcess.HasExited) {
                            $appProcess.Kill()
                            Add-TestResult "MSI Application Launch" "Passed" "Application started successfully"
                        } else {
                            Add-TestResult "MSI Application Launch" "Failed" "Application exited immediately"
                        }
                    } catch {
                        Add-TestResult "MSI Application Launch" "Failed" $_.Exception.Message
                    }
                } else {
                    Add-TestResult "MSI Application Files" "Failed" "Executable not found"
                }
            } else {
                Add-TestResult "MSI Registry Entries" "Failed" "Application not found in registry"
            }

            # Test uninstallation
            if ($CleanupAfterTests) {
                Write-Host "  Uninstalling MSI..." -ForegroundColor Cyan

                $uninstallArgs = @(
                    "/x"
                    "`"$MSIPath`""
                    "/quiet"
                    "/norestart"
                    "/l*v"
                    "`"$OutputDir\msi-uninstall.log`""
                )

                $uninstallProcess = Start-Process -FilePath "msiexec.exe" -ArgumentList $uninstallArgs -Wait -PassThru

                if ($uninstallProcess.ExitCode -eq 0) {
                    Add-TestResult "MSI Uninstallation" "Passed" "Uninstallation completed"
                } else {
                    Add-TestResult "MSI Uninstallation" "Failed" "Exit code: $($uninstallProcess.ExitCode)"
                }
            }

        } else {
            Add-TestResult "MSI Silent Installation" "Failed" "Exit code: $($process.ExitCode)" -Duration $duration
        }
    } catch {
        Add-TestResult "MSI Silent Installation" "Failed" $_.Exception.Message -Duration ((Get-Date) - $startTime)
    }
}

# Function to test ClickOnce deployment
function Test-ClickOnceDeployment {
    param([string]$ClickOncePath)

    Write-Host "Testing ClickOnce Deployment..." -ForegroundColor Yellow

    $setupExe = Join-Path $ClickOncePath "setup.exe"
    $appManifest = Join-Path $ClickOncePath "DirectorySnapshot.App.application"

    # Test setup.exe existence
    if (Test-Path $setupExe) {
        Add-TestResult "ClickOnce Setup File" "Passed" "Found: $setupExe"

        # Test setup.exe signature
        try {
            $signature = Get-AuthenticodeSignature $setupExe
            if ($signature.Status -eq "Valid") {
                Add-TestResult "ClickOnce Setup Signature" "Passed" "Signed by: $($signature.SignerCertificate.Subject)"
            } else {
                Add-TestResult "ClickOnce Setup Signature" "Failed" "Invalid or missing signature"
            }
        } catch {
            Add-TestResult "ClickOnce Setup Signature" "Failed" $_.Exception.Message
        }
    } else {
        Add-TestResult "ClickOnce Setup File" "Failed" "Setup.exe not found"
    }

    # Test application manifest
    if (Test-Path $appManifest) {
        Add-TestResult "ClickOnce App Manifest" "Passed" "Found: $appManifest"

        try {
            [xml]$manifest = Get-Content $appManifest
            $assemblyIdentity = $manifest.assembly.assemblyIdentity

            if ($assemblyIdentity) {
                Add-TestResult "ClickOnce Manifest Parse" "Passed" "Version: $($assemblyIdentity.version)"
            } else {
                Add-TestResult "ClickOnce Manifest Parse" "Failed" "Invalid manifest structure"
            }
        } catch {
            Add-TestResult "ClickOnce Manifest Parse" "Failed" $_.Exception.Message
        }
    } else {
        Add-TestResult "ClickOnce App Manifest" "Failed" "Application manifest not found"
    }

    # Test ClickOnce installation (simplified - would need full implementation for real testing)
    Add-TestResult "ClickOnce Installation Test" "Skipped" "Requires user interaction or automation framework"
}

# Function to test portable distribution
function Test-PortableDistribution {
    param([string]$PortablePath)

    Write-Host "Testing Portable Distribution..." -ForegroundColor Yellow

    $appDir = Join-Path $PortablePath "DirectorySnapshotTool"
    $exePath = Join-Path $appDir "DirectorySnapshot.App.exe"
    $configPath = Join-Path $appDir "portable.config"
    $launcherPath = Join-Path $appDir "Start DirectorySnapshot.bat"

    # Test directory structure
    if (Test-Path $appDir) {
        Add-TestResult "Portable Directory Structure" "Passed" "Found: $appDir"
    } else {
        Add-TestResult "Portable Directory Structure" "Failed" "Directory not found: $appDir"
        return
    }

    # Test executable
    if (Test-Path $exePath) {
        Add-TestResult "Portable Executable" "Passed" "Found: $exePath"

        # Test executable signature
        try {
            $signature = Get-AuthenticodeSignature $exePath
            if ($signature.Status -eq "Valid") {
                Add-TestResult "Portable Executable Signature" "Passed" "Signed by: $($signature.SignerCertificate.Subject)"
            } else {
                Add-TestResult "Portable Executable Signature" "Failed" "Invalid or missing signature"
            }
        } catch {
            Add-TestResult "Portable Executable Signature" "Failed" $_.Exception.Message
        }

        # Test application launch
        try {
            $startTime = Get-Date
            $appProcess = Start-Process -FilePath $exePath -WorkingDirectory $appDir -PassThru
            Start-Sleep -Seconds 5

            if (-not $appProcess.HasExited) {
                $appProcess.Kill()
                $duration = (Get-Date) - $startTime
                Add-TestResult "Portable Application Launch" "Passed" "Application started successfully" -Duration $duration
            } else {
                Add-TestResult "Portable Application Launch" "Failed" "Application exited immediately"
            }
        } catch {
            Add-TestResult "Portable Application Launch" "Failed" $_.Exception.Message
        }
    } else {
        Add-TestResult "Portable Executable" "Failed" "Executable not found: $exePath"
    }

    # Test portable configuration
    if (Test-Path $configPath) {
        Add-TestResult "Portable Configuration" "Passed" "Found: $configPath"

        try {
            $config = Get-Content $configPath -Raw
            if ($config -match "Mode=Portable") {
                Add-TestResult "Portable Configuration Content" "Passed" "Portable mode configured"
            } else {
                Add-TestResult "Portable Configuration Content" "Failed" "Portable mode not configured"
            }
        } catch {
            Add-TestResult "Portable Configuration Content" "Failed" $_.Exception.Message
        }
    } else {
        Add-TestResult "Portable Configuration" "Failed" "Configuration file not found"
    }

    # Test launcher script
    if (Test-Path $launcherPath) {
        Add-TestResult "Portable Launcher Script" "Passed" "Found: $launcherPath"
    } else {
        Add-TestResult "Portable Launcher Script" "Failed" "Launcher script not found"
    }

    # Test required directories
    $requiredDirs = @("Data", "Config", "Logs", "Temp", "Snapshots")
    foreach ($dir in $requiredDirs) {
        $dirPath = Join-Path $appDir $dir
        if (Test-Path $dirPath) {
            Add-TestResult "Portable Directory: $dir" "Passed" "Found: $dirPath"
        } else {
            Add-TestResult "Portable Directory: $dir" "Failed" "Directory not found: $dirPath"
        }
    }
}

# Function to run integration tests
function Test-Integration {
    Write-Host "Running Integration Tests..." -ForegroundColor Yellow

    # Test version consistency
    $projectFiles = Get-ChildItem -Path "$SolutionDir\src" -Filter "*.csproj" -Recurse
    $versions = @()

    foreach ($projectFile in $projectFiles) {
        try {
            $content = Get-Content $projectFile.FullName -Raw
            $versionMatch = [regex]::Match($content, '<Version>(.*?)</Version>')
            if ($versionMatch.Success) {
                $versions += $versionMatch.Groups[1].Value
            }
        } catch {
            # Ignore errors
        }
    }

    if ($versions.Count -gt 0) {
        $uniqueVersions = $versions | Sort-Object -Unique
        if ($uniqueVersions.Count -eq 1) {
            Add-TestResult "Version Consistency" "Passed" "All projects use version: $($uniqueVersions[0])"
        } else {
            Add-TestResult "Version Consistency" "Failed" "Multiple versions found: $($uniqueVersions -join ', ')"
        }
    } else {
        Add-TestResult "Version Consistency" "Skipped" "No version information found"
    }

    # Test deployment artifacts exist
    $artifacts = @{
        "MSI" = "$DeploymentDir\msi\bin\installer\DirectorySnapshotTool-$Version.msi"
        "ClickOnce Setup" = "$SolutionDir\src\DirectorySnapshot.App\publish\setup.exe"
        "Portable ZIP" = "$DeploymentDir\portable\DirectorySnapshotTool-Portable-$Version.zip"
    }

    foreach ($artifact in $artifacts.Keys) {
        $path = $artifacts[$artifact]
        if (Test-Path $path) {
            $info = Get-Item $path
            Add-TestResult "Artifact: $artifact" "Passed" "Size: $([math]::Round($info.Length / 1MB, 2)) MB"
        } else {
            Add-TestResult "Artifact: $artifact" "Failed" "Not found: $path"
        }
    }

    # Test configuration files
    $configs = @{
        "Build Script" = "$DeploymentDir\msi\build-msi.ps1"
        "ClickOnce Script" = "$DeploymentDir\clickonce\publish-clickonce.ps1"
        "Portable Script" = "$DeploymentDir\portable\create-portable.ps1"
        "Security Script" = "$DeploymentDir\security\code-signing.ps1"
    }

    foreach ($config in $configs.Keys) {
        $path = $configs[$config]
        if (Test-Path $path) {
            Add-TestResult "Configuration: $config" "Passed" "Found: $path"
        } else {
            Add-TestResult "Configuration: $config" "Failed" "Not found: $path"
        }
    }
}

# Main execution
try {
    $overallStartTime = Get-Date

    Write-Host "Starting deployment tests..." -ForegroundColor Yellow
    Write-Host ""

    # Run tests based on suite
    if ($TestSuite -eq "all" -or $TestSuite -eq "msi") {
        $msiPath = "$DeploymentDir\msi\bin\installer\DirectorySnapshotTool-$Version.msi"
        Test-MSIInstallation -MSIPath $msiPath
        Write-Host ""
    }

    if ($TestSuite -eq "all" -or $TestSuite -eq "clickonce") {
        $clickOncePath = "$SolutionDir\src\DirectorySnapshot.App\publish"
        Test-ClickOnceDeployment -ClickOncePath $clickOncePath
        Write-Host ""
    }

    if ($TestSuite -eq "all" -or $TestSuite -eq "portable") {
        $portablePath = "$DeploymentDir\portable\portable-release"
        Test-PortableDistribution -PortablePath $portablePath
        Write-Host ""
    }

    if ($TestSuite -eq "all" -or $TestSuite -eq "integration") {
        Test-Integration
        Write-Host ""
    }

    # Calculate overall duration
    $TestResults.EndTime = Get-Date
    $TestResults.Duration = $TestResults.EndTime - $TestResults.StartTime

    # Generate reports
    $jsonReport = Join-Path $OutputDir "test-results.json"
    $TestResults | ConvertTo-Json -Depth 10 | Out-File -FilePath $jsonReport -Encoding UTF8

    $htmlReport = Join-Path $OutputDir "test-report.html"
    $htmlContent = @"
<!DOCTYPE html>
<html>
<head>
    <title>Deployment Test Report - Directory Snapshot Tool</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 20px; }
        .header { background-color: #f0f0f0; padding: 15px; border-radius: 5px; }
        .summary { background-color: #e7f4e7; padding: 10px; margin: 10px 0; border-radius: 5px; }
        .test-passed { color: green; }
        .test-failed { color: red; }
        .test-skipped { color: orange; }
        .test-result { margin: 5px 0; padding: 5px; border-left: 3px solid #ddd; }
        .passed { border-left-color: green; }
        .failed { border-left-color: red; }
        .skipped { border-left-color: orange; }
    </style>
</head>
<body>
    <div class="header">
        <h1>Deployment Test Report</h1>
        <p><strong>Test Suite:</strong> $($TestResults.TestSuite)</p>
        <p><strong>Version:</strong> $($TestResults.Version)</p>
        <p><strong>Environment:</strong> $($TestResults.Environment)</p>
        <p><strong>Start Time:</strong> $($TestResults.StartTime)</p>
        <p><strong>Duration:</strong> $($TestResults.Duration)</p>
    </div>

    <div class="summary">
        <h2>Summary</h2>
        <p><strong>Total Tests:</strong> $($TestResults.Summary.Total)</p>
        <p class="test-passed"><strong>Passed:</strong> $($TestResults.Summary.Passed)</p>
        <p class="test-failed"><strong>Failed:</strong> $($TestResults.Summary.Failed)</p>
        <p class="test-skipped"><strong>Skipped:</strong> $($TestResults.Summary.Skipped)</p>
    </div>

    <div>
        <h2>Test Results</h2>
"@

    foreach ($test in $TestResults.Tests) {
        $statusClass = $test.Status.ToLower()
        $htmlContent += @"
        <div class="test-result $statusClass">
            <h3 class="test-$statusClass">$($test.Name) - $($test.Status)</h3>
            <p><strong>Time:</strong> $($test.Timestamp)</p>
"@

        if ($test.Duration -and $test.Duration.TotalSeconds -gt 0) {
            $htmlContent += "<p><strong>Duration:</strong> $($test.Duration.TotalSeconds) seconds</p>"
        }

        if ($test.Message) {
            $htmlContent += "<p><strong>Message:</strong> $($test.Message)</p>"
        }

        if ($test.Details) {
            $htmlContent += "<p><strong>Details:</strong> $($test.Details)</p>"
        }

        $htmlContent += "</div>"
    }

    $htmlContent += @"
    </div>
</body>
</html>
"@

    $htmlContent | Out-File -FilePath $htmlReport -Encoding UTF8

    # Output summary
    Write-Host "=== Deployment Test Summary ===" -ForegroundColor Green
    Write-Host "Test Suite: $($TestResults.TestSuite)"
    Write-Host "Total Tests: $($TestResults.Summary.Total)"
    Write-Host "Passed: $($TestResults.Summary.Passed)" -ForegroundColor Green
    Write-Host "Failed: $($TestResults.Summary.Failed)" -ForegroundColor Red
    Write-Host "Skipped: $($TestResults.Summary.Skipped)" -ForegroundColor Yellow
    Write-Host "Duration: $($TestResults.Duration)"
    Write-Host ""
    Write-Host "JSON Report: $jsonReport"
    Write-Host "HTML Report: $htmlReport"

    # Exit with appropriate code
    if ($TestResults.Summary.Failed -gt 0) {
        Write-Host ""
        Write-Host "Some tests failed! Check the reports for details." -ForegroundColor Red
        exit 1
    } else {
        Write-Host ""
        Write-Host "All tests passed successfully!" -ForegroundColor Green
        exit 0
    }

} catch {
    Write-Error "Deployment testing failed: $($_.Exception.Message)"
    exit 1
}