# Version Management Script for Directory Snapshot Tool
# This script handles automatic version generation and updates across the project

param(
    [Parameter(Mandatory=$false)]
    [string]$VersionType = "auto",  # auto, major, minor, patch, build

    [Parameter(Mandatory=$false)]
    [string]$CustomVersion = "",

    [Parameter(Mandatory=$false)]
    [switch]$UpdateFiles = $false,

    [Parameter(Mandatory=$false)]
    [switch]$CommitChanges = $false,

    [Parameter(Mandatory=$false)]
    [string]$BranchName = "",

    [Parameter(Mandatory=$false)]
    [string]$BuildNumber = ""
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)

Write-Host "=== Directory Snapshot Tool Version Manager ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Version Type: $VersionType"
Write-Host ""

# Function to read current version from project file
function Get-CurrentVersion {
    param([string]$ProjectPath)

    if (-not (Test-Path $ProjectPath)) {
        return "1.0.0.0"
    }

    $content = Get-Content $ProjectPath -Raw
    $versionMatch = [regex]::Match($content, '<Version>(.*?)</Version>')
    if ($versionMatch.Success) {
        return $versionMatch.Groups[1].Value
    }

    $assemblyVersionMatch = [regex]::Match($content, '<AssemblyVersion>(.*?)</AssemblyVersion>')
    if ($assemblyVersionMatch.Success) {
        return $assemblyVersionMatch.Groups[1].Value
    }

    return "1.0.0.0"
}

# Function to increment version
function Get-NextVersion {
    param(
        [string]$CurrentVersion,
        [string]$VersionType,
        [string]$BranchName,
        [string]$BuildNumber
    )

    $parts = $CurrentVersion.Split('.')
    if ($parts.Length -lt 3) {
        $parts = @("1", "0", "0", "0")
    } elseif ($parts.Length -eq 3) {
        $parts += "0"
    }

    $major = [int]$parts[0]
    $minor = [int]$parts[1]
    $patch = [int]$parts[2]
    $build = [int]$parts[3]

    switch ($VersionType.ToLower()) {
        "major" {
            $major++
            $minor = 0
            $patch = 0
            $build = 0
        }
        "minor" {
            $minor++
            $patch = 0
            $build = 0
        }
        "patch" {
            $patch++
            $build = 0
        }
        "build" {
            $build++
        }
        "auto" {
            # Auto-generate based on date and build number
            $date = Get-Date
            $year = $date.Year - 2020  # Offset to keep numbers smaller
            $month = $date.Month
            $day = $date.Day

            if ($BuildNumber) {
                $build = [int]$BuildNumber
            } else {
                $build = [int]$date.ToString("HHmm")  # Use time as build number
            }

            # Check if we're on main branch or a release tag
            if ($BranchName -eq "main" -or $BranchName -like "v*") {
                $major = $year
                $minor = $month
                $patch = $day
            } else {
                # For feature branches, increment patch version
                $patch++
            }
        }
    }

    $newVersion = "$major.$minor.$patch.$build"

    # Add pre-release suffix for non-main branches
    if ($BranchName -and $BranchName -ne "main" -and $BranchName -notlike "v*") {
        $safeBranchName = $BranchName -replace '[^a-zA-Z0-9]', ''
        $newVersion += "-$safeBranchName"
    }

    return $newVersion
}

# Function to update version in project files
function Update-ProjectVersion {
    param(
        [string]$ProjectPath,
        [string]$Version
    )

    if (-not (Test-Path $ProjectPath)) {
        Write-Warning "Project file not found: $ProjectPath"
        return
    }

    $content = Get-Content $ProjectPath -Raw

    # Remove any pre-release suffix for file versions
    $fileVersion = $Version -replace '-.*$', ''

    # Update or add Version property
    if ($content -match '<Version>.*?</Version>') {
        $content = $content -replace '<Version>.*?</Version>', "<Version>$Version</Version>"
    } else {
        $content = $content -replace '(<PropertyGroup[^>]*>)', "`$1`n    <Version>$Version</Version>"
    }

    # Update or add AssemblyVersion property
    if ($content -match '<AssemblyVersion>.*?</AssemblyVersion>') {
        $content = $content -replace '<AssemblyVersion>.*?</AssemblyVersion>', "<AssemblyVersion>$fileVersion</AssemblyVersion>"
    } else {
        $content = $content -replace '(<PropertyGroup[^>]*>)', "`$1`n    <AssemblyVersion>$fileVersion</AssemblyVersion>"
    }

    # Update or add FileVersion property
    if ($content -match '<FileVersion>.*?</FileVersion>') {
        $content = $content -replace '<FileVersion>.*?</FileVersion>', "<FileVersion>$fileVersion</FileVersion>"
    } else {
        $content = $content -replace '(<PropertyGroup[^>]*>)', "`$1`n    <FileVersion>$fileVersion</FileVersion>"
    }

    $content | Out-File -FilePath $ProjectPath -Encoding UTF8
    Write-Host "Updated: $ProjectPath" -ForegroundColor Green
}

# Function to update version in other files
function Update-VersionInFiles {
    param([string]$Version)

    # Update GlobalAssemblyInfo if it exists
    $globalAssemblyInfo = Join-Path $SolutionDir "GlobalAssemblyInfo.cs"
    if (Test-Path $globalAssemblyInfo) {
        $content = Get-Content $globalAssemblyInfo -Raw
        $fileVersion = $Version -replace '-.*$', ''

        $content = $content -replace 'AssemblyVersion\(".*?"\)', "AssemblyVersion(`"$fileVersion`")"
        $content = $content -replace 'AssemblyFileVersion\(".*?"\)', "AssemblyFileVersion(`"$fileVersion`")"
        $content = $content -replace 'AssemblyInformationalVersion\(".*?"\)', "AssemblyInformationalVersion(`"$Version`")"

        $content | Out-File -FilePath $globalAssemblyInfo -Encoding UTF8
        Write-Host "Updated: $globalAssemblyInfo" -ForegroundColor Green
    }

    # Update WiX files
    $wixFiles = Get-ChildItem -Path $SolutionDir -Filter "*.wxs" -Recurse
    foreach ($wixFile in $wixFiles) {
        $content = Get-Content $wixFile.FullName -Raw
        $fileVersion = $Version -replace '-.*$', ''

        $content = $content -replace 'Version="[\d\.]+"', "Version=`"$fileVersion`""
        $content | Out-File -FilePath $wixFile.FullName -Encoding UTF8
        Write-Host "Updated: $($wixFile.FullName)" -ForegroundColor Green
    }

    # Update ClickOnce manifest template
    $clickOnceManifest = Join-Path $SolutionDir "deployment\clickonce\DirectorySnapshot.App.csproj.publish"
    if (Test-Path $clickOnceManifest) {
        $content = Get-Content $clickOnceManifest -Raw
        $content = $content -replace '<ApplicationVersion>.*?</ApplicationVersion>', "<ApplicationVersion>$Version</ApplicationVersion>"
        $content | Out-File -FilePath $clickOnceManifest -Encoding UTF8
        Write-Host "Updated: $clickOnceManifest" -ForegroundColor Green
    }
}

# Function to create version information file
function Create-VersionInfo {
    param(
        [string]$Version,
        [string]$CommitHash,
        [string]$BranchName,
        [string]$BuildDate
    )

    $versionInfo = @"
# Directory Snapshot Tool - Version Information
# Generated on: $BuildDate

[Version]
FullVersion=$Version
Major=$($Version.Split('.')[0])
Minor=$($Version.Split('.')[1])
Patch=$($Version.Split('.')[2])
Build=$($Version.Split('.')[3] -replace '-.*$', '')

[Build]
Date=$BuildDate
Commit=$CommitHash
Branch=$BranchName
Machine=$env:COMPUTERNAME
User=$env:USERNAME

[Runtime]
TargetFramework=net8.0-windows
DotNetVersion=$(dotnet --version 2>$null)
OSVersion=$(Get-CimInstance Win32_OperatingSystem | Select-Object -ExpandProperty Caption)

[Release]
IsPreRelease=$($Version.Contains('-'))
IsStable=$($BranchName -eq 'main' -or $BranchName -like 'v*')
"@

    $versionInfoPath = Join-Path $SolutionDir "version.info"
    $versionInfo | Out-File -FilePath $versionInfoPath -Encoding UTF8
    Write-Host "Created: $versionInfoPath" -ForegroundColor Green
}

# Main logic
try {
    # Get current version
    $appProjectPath = Join-Path $SolutionDir "src\DirectorySnapshot.App\DirectorySnapshot.App.csproj"
    $currentVersion = Get-CurrentVersion $appProjectPath

    Write-Host "Current Version: $currentVersion" -ForegroundColor Yellow

    # Determine new version
    if ($CustomVersion) {
        $newVersion = $CustomVersion
        Write-Host "Using custom version: $newVersion" -ForegroundColor Cyan
    } else {
        # Try to get git information
        $gitCommitHash = ""
        $gitBranchName = $BranchName

        try {
            $gitCommitHash = git rev-parse --short HEAD 2>$null
            if (-not $gitBranchName) {
                $gitBranchName = git rev-parse --abbrev-ref HEAD 2>$null
            }
        } catch {
            Write-Warning "Git information not available"
        }

        $newVersion = Get-NextVersion -CurrentVersion $currentVersion -VersionType $VersionType -BranchName $gitBranchName -BuildNumber $BuildNumber
    }

    Write-Host "New Version: $newVersion" -ForegroundColor Green

    # Update files if requested
    if ($UpdateFiles) {
        Write-Host ""
        Write-Host "Updating project files..." -ForegroundColor Yellow

        # Find all project files
        $projectFiles = Get-ChildItem -Path $SolutionDir -Filter "*.csproj" -Recurse

        foreach ($projectFile in $projectFiles) {
            Update-ProjectVersion -ProjectPath $projectFile.FullName -Version $newVersion
        }

        # Update other version-related files
        Update-VersionInFiles -Version $newVersion

        # Create version info file
        $buildDate = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
        Create-VersionInfo -Version $newVersion -CommitHash $gitCommitHash -BranchName $gitBranchName -BuildDate $buildDate

        Write-Host ""
        Write-Host "Files updated successfully!" -ForegroundColor Green
    }

    # Commit changes if requested
    if ($CommitChanges -and $UpdateFiles) {
        Write-Host ""
        Write-Host "Committing version changes..." -ForegroundColor Yellow

        try {
            git add -A
            git commit -m "chore: bump version to $newVersion

[skip ci]

- Updated all project files with new version
- Generated version information file
- Automated version bump via version-management script"

            Write-Host "Changes committed successfully!" -ForegroundColor Green
        } catch {
            Write-Warning "Failed to commit changes: $($_.Exception.Message)"
        }
    }

    # Output final information
    Write-Host ""
    Write-Host "=== Version Information ===" -ForegroundColor Green
    Write-Host "Previous Version: $currentVersion"
    Write-Host "New Version: $newVersion"
    Write-Host "Version Type: $VersionType"

    if ($gitBranchName) {
        Write-Host "Git Branch: $gitBranchName"
    }

    if ($gitCommitHash) {
        Write-Host "Git Commit: $gitCommitHash"
    }

    # Set output variable for CI/CD systems
    Write-Host "##vso[task.setvariable variable=BuildVersion]$newVersion"
    Write-Host "::set-output name=version::$newVersion"

    Write-Host ""
    Write-Host "Version management completed successfully!" -ForegroundColor Green

} catch {
    Write-Error "Version management failed: $($_.Exception.Message)"
    exit 1
}