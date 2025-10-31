# PowerShell script to run all tests with coverage reporting
param(
    [string]$Configuration = "Release",
    [string]$OutputDirectory = "TestResults",
    [switch]$Coverage,
    [switch]$GenerateReport,
    [switch]$OpenReport,
    [string]$Filter = "",
    [switch]$Verbose,
    [switch]$Performance
)

Write-Host "Directory Snapshot Test Runner" -ForegroundColor Green
Write-Host "==============================" -ForegroundColor Green
Write-Host ""

# Get script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$RootDir = Split-Path -Parent $ScriptDir
$TestsDir = $ScriptDir
$OutputDir = Join-Path $TestsDir $OutputDirectory

# Ensure output directory exists
if (-not (Test-Path $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

# Set verbosity
$VerbosityLevel = if ($Verbose) { "normal" } else { "minimal" }

# Test projects
$TestProjects = @(
    "DirectorySnapshot.Core.Tests",
    "DirectorySnapshot.Infrastructure.Tests",
    "DirectorySnapshot.Desktop.Tests",
    "DirectorySnapshot.IntegrationTests"
)

Write-Host "Configuration: $Configuration" -ForegroundColor Cyan
Write-Host "Output Directory: $OutputDir" -ForegroundColor Cyan
Write-Host "Coverage: $($Coverage.IsPresent)" -ForegroundColor Cyan
Write-Host "Generate Report: $($GenerateReport.IsPresent)" -ForegroundColor Cyan
Write-Host ""

# Run performance tests if requested
if ($Performance) {
    Write-Host "Running Performance Tests..." -ForegroundColor Yellow
    Write-Host "=============================" -ForegroundColor Yellow

    $PerfProject = Join-Path $TestsDir "DirectorySnapshot.PerformanceTests"
    if (Test-Path $PerfProject) {
        Set-Location $PerfProject
        dotnet run --configuration $Configuration
        Set-Location $TestsDir
    } else {
        Write-Warning "Performance test project not found: $PerfProject"
    }
    Write-Host ""
}

# Build solution first
Write-Host "Building solution..." -ForegroundColor Yellow
dotnet build $RootDir --configuration $Configuration --verbosity $VerbosityLevel
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed!"
    exit $LASTEXITCODE
}
Write-Host ""

# Run tests for each project
$TotalTestsPassed = 0
$TotalTestsFailed = 0
$TotalTestsSkipped = 0

foreach ($Project in $TestProjects) {
    $ProjectPath = Join-Path $TestsDir $Project

    if (-not (Test-Path $ProjectPath)) {
        Write-Warning "Test project not found: $ProjectPath"
        continue
    }

    Write-Host "Running tests for $Project..." -ForegroundColor Yellow
    Write-Host "==============================$('=' * $Project.Length)" -ForegroundColor Yellow

    $TestArgs = @(
        "test"
        $ProjectPath
        "--configuration", $Configuration
        "--verbosity", $VerbosityLevel
        "--logger", "trx;LogFileName=$Project.trx"
        "--results-directory", $OutputDir
        "--no-build"
    )

    # Add filter if specified
    if ($Filter) {
        $TestArgs += "--filter", $Filter
    }

    # Add coverage collection if requested
    if ($Coverage) {
        $TestArgs += "--collect", "XPlat Code Coverage"
        $TestArgs += "--settings", (Join-Path $TestsDir "coverlet.runsettings")
    }

    # Run the tests
    $TestResult = & dotnet @TestArgs
    $ExitCode = $LASTEXITCODE

    # Parse test results from output
    $TestOutput = $TestResult -join "`n"
    if ($TestOutput -match "Passed!\s+-\s+Failed:\s+(\d+),\s+Passed:\s+(\d+),\s+Skipped:\s+(\d+)") {
        $Failed = [int]$Matches[1]
        $Passed = [int]$Matches[2]
        $Skipped = [int]$Matches[3]

        $TotalTestsFailed += $Failed
        $TotalTestsPassed += $Passed
        $TotalTestsSkipped += $Skipped

        Write-Host "  Results: $Passed passed, $Failed failed, $Skipped skipped" -ForegroundColor $(if ($Failed -gt 0) { "Red" } else { "Green" })
    }

    if ($ExitCode -ne 0) {
        Write-Error "Tests failed for $Project!"
    }

    Write-Host ""
}

# Generate coverage report if requested
if ($Coverage -and $GenerateReport) {
    Write-Host "Generating Coverage Report..." -ForegroundColor Yellow
    Write-Host "=============================" -ForegroundColor Yellow

    # Find coverage files
    $CoverageFiles = Get-ChildItem -Path $OutputDir -Recurse -Filter "coverage.cobertura.xml"

    if ($CoverageFiles.Count -gt 0) {
        # Check if reportgenerator is installed
        $ReportGenerator = Get-Command "reportgenerator" -ErrorAction SilentlyContinue
        if (-not $ReportGenerator) {
            Write-Host "Installing ReportGenerator tool..." -ForegroundColor Cyan
            dotnet tool install --global dotnet-reportgenerator-globaltool
        }

        $ReportDir = Join-Path $OutputDir "CoverageReport"
        $CoverageFileList = ($CoverageFiles.FullName -join ";")

        reportgenerator "-reports:$CoverageFileList" "-targetdir:$ReportDir" "-reporttypes:Html;HtmlSummary"

        Write-Host "Coverage report generated in: $ReportDir" -ForegroundColor Green

        if ($OpenReport) {
            $IndexFile = Join-Path $ReportDir "index.html"
            if (Test-Path $IndexFile) {
                Start-Process $IndexFile
            }
        }
    } else {
        Write-Warning "No coverage files found in $OutputDir"
    }

    Write-Host ""
}

# Summary
Write-Host "Test Execution Summary" -ForegroundColor Green
Write-Host "======================" -ForegroundColor Green
Write-Host "Total Passed:  $TotalTestsPassed" -ForegroundColor Green
Write-Host "Total Failed:  $TotalTestsFailed" -ForegroundColor $(if ($TotalTestsFailed -gt 0) { "Red" } else { "Green" })
Write-Host "Total Skipped: $TotalTestsSkipped" -ForegroundColor Yellow
Write-Host ""

# Exit with appropriate code
if ($TotalTestsFailed -gt 0) {
    Write-Error "Some tests failed!"
    exit 1
} else {
    Write-Host "All tests passed!" -ForegroundColor Green
    exit 0
}