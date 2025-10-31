# ClickOnce Publishing Script for Directory Snapshot Tool
param(
    [Parameter(Mandatory=$false)]
    [string]$Configuration = "Release",

    [Parameter(Mandatory=$false)]
    [string]$Version = "1.0.0.0",

    [Parameter(Mandatory=$false)]
    [string]$PublishUrl = "publish\",

    [Parameter(Mandatory=$false)]
    [string]$InstallUrl = "",

    [Parameter(Mandatory=$false)]
    [string]$SigningCertificate = "",

    [Parameter(Mandatory=$false)]
    [switch]$UpdateEnabled = $true,

    [Parameter(Mandatory=$false)]
    [int]$UpdateInterval = 7
)

$ErrorActionPreference = "Stop"

# Script directory
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SolutionDir = Split-Path -Parent (Split-Path -Parent $ScriptDir)
$AppProjectDir = Join-Path $SolutionDir "src\DirectorySnapshot.App"

Write-Host "=== Directory Snapshot Tool ClickOnce Publisher ===" -ForegroundColor Green
Write-Host "Solution Directory: $SolutionDir"
Write-Host "Configuration: $Configuration"
Write-Host "Version: $Version"
Write-Host "Publish URL: $PublishUrl"
Write-Host "Install URL: $InstallUrl"
Write-Host ""

# Check prerequisites
Write-Host "Checking prerequisites..." -ForegroundColor Yellow

# Check if MSBuild is available
$MSBuildPath = Get-Command "msbuild.exe" -ErrorAction SilentlyContinue
if (-not $MSBuildPath) {
    Write-Error "MSBuild not found. Please ensure Visual Studio or Build Tools are installed."
    exit 1
}

Write-Host "MSBuild found: $($MSBuildPath.Source)" -ForegroundColor Green

# Prepare publish directory
$FullPublishPath = Join-Path $AppProjectDir $PublishUrl
if (Test-Path $FullPublishPath) {
    Write-Host "Cleaning existing publish directory..." -ForegroundColor Yellow
    Remove-Item $FullPublishPath -Recurse -Force
}

# Create temporary project file with ClickOnce settings
$TempProjectFile = Join-Path $AppProjectDir "DirectorySnapshot.App.temp.csproj"
$OriginalProjectFile = Join-Path $AppProjectDir "DirectorySnapshot.App.csproj"

# Read original project file
$ProjectContent = Get-Content $OriginalProjectFile -Raw

# Create enhanced project content with ClickOnce properties
$EnhancedProjectContent = @"
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>

    <!-- ClickOnce Publishing Properties -->
    <PublishUrl>$PublishUrl</PublishUrl>
    <InstallUrl>$InstallUrl</InstallUrl>
    <ApplicationRevision>0</ApplicationRevision>
    <ApplicationVersion>$Version</ApplicationVersion>
    <IsWebBootstrapper>true</IsWebBootstrapper>
    <UseApplicationTrust>false</UseApplicationTrust>
    <PublishWizardShown>false</PublishWizardShown>
    <BootstrapperEnabled>true</BootstrapperEnabled>
    <CreateDesktopShortcut>true</CreateDesktopShortcut>

    <!-- Auto-update configuration -->
    <Install>true</Install>
    <InstallFrom>Web</InstallFrom>
    <UpdateEnabled>$($UpdateEnabled.ToString().ToLower())</UpdateEnabled>
    <UpdateMode>Background</UpdateMode>
    <UpdateInterval>$UpdateInterval</UpdateInterval>
    <UpdateIntervalUnits>Days</UpdateIntervalUnits>
    <UpdatePeriodically>false</UpdatePeriodically>
    <UpdateRequired>false</UpdateRequired>
    <MapFileExtensions>true</MapFileExtensions>

    <!-- Application properties -->
    <ProductName>Directory Snapshot Tool</ProductName>
    <PublisherName>DirectorySnapshot</PublisherName>
    <SuiteName>Directory Management Tools</SuiteName>
    <ApplicationManifest>app.manifest</ApplicationManifest>

    <!-- Security and trust -->
    <TrustUrlParameters>false</TrustUrlParameters>
    <TargetZone>LocalIntranet</TargetZone>
    <GenerateManifests>true</GenerateManifests>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\DirectorySnapshot.Core\DirectorySnapshot.Core.csproj" />
    <ProjectReference Include="..\DirectorySnapshot.UI\DirectorySnapshot.UI.csproj" />
    <ProjectReference Include="..\DirectorySnapshot.Infrastructure\DirectorySnapshot.Infrastructure.csproj" />
    <ProjectReference Include="..\DirectorySnapshot.Hotkeys\DirectorySnapshot.Hotkeys.csproj" />
  </ItemGroup>

  <ItemGroup>
    <BootstrapperPackage Include="Microsoft.NetCore.DesktopRuntime.8.0.x64">
      <Visible>False</Visible>
      <ProductName>.NET Desktop Runtime 8.0.0 (x64)</ProductName>
      <Install>true</Install>
    </BootstrapperPackage>
  </ItemGroup>

</Project>
"@

# Copy app.manifest if it doesn't exist
$AppManifestSource = Join-Path $ScriptDir "app.manifest"
$AppManifestTarget = Join-Path $AppProjectDir "app.manifest"
if (Test-Path $AppManifestSource -and -not (Test-Path $AppManifestTarget)) {
    Copy-Item $AppManifestSource $AppManifestTarget
    Write-Host "Copied app.manifest to project directory" -ForegroundColor Green
}

try {
    # Write temporary project file
    $EnhancedProjectContent | Out-File -FilePath $TempProjectFile -Encoding UTF8

    # Build and publish
    Write-Host "Publishing ClickOnce application..." -ForegroundColor Yellow
    Set-Location $AppProjectDir

    $PublishArgs = @(
        $TempProjectFile
        "/p:Configuration=$Configuration"
        "/p:PublishUrl=$PublishUrl"
        "/p:ApplicationVersion=$Version"
        "/target:Publish"
        "/verbosity:minimal"
    )

    if ($SigningCertificate) {
        $PublishArgs += "/p:ManifestCertificateThumbprint=$SigningCertificate"
        $PublishArgs += "/p:ManifestKeyFile=$SigningCertificate"
        $PublishArgs += "/p:SignManifests=true"
    }

    & msbuild.exe @PublishArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "ClickOnce publish failed"
        exit 1
    }

    Write-Host "ClickOnce application published successfully" -ForegroundColor Green

    # Generate deployment information
    $DeploymentInfo = @"
# Directory Snapshot Tool - ClickOnce Deployment Information

## Deployment Details
- **Version**: $Version
- **Publish URL**: $PublishUrl
- **Install URL**: $InstallUrl
- **Configuration**: $Configuration
- **Auto-Update Enabled**: $UpdateEnabled
- **Update Interval**: $UpdateInterval days

## Installation Instructions

### For End Users
1. Navigate to the installation URL: $InstallUrl
2. Click on "setup.exe" or "DirectorySnapshot.App.application"
3. Follow the installation prompts
4. The application will be installed and a shortcut created

### For IT Administrators
```powershell
# Silent installation
start-process -FilePath "setup.exe" -ArgumentList "/S" -Wait

# Installation with logging
start-process -FilePath "setup.exe" -ArgumentList "/S", "/L*V", "install.log" -Wait
```

## File Structure
```
$PublishUrl
├── setup.exe                          # Bootstrap installer
├── DirectorySnapshot.App.application  # Application manifest
├── Application Files/
│   └── DirectorySnapshot.App_${Version}/
│       ├── DirectorySnapshot.App.exe.manifest
│       ├── DirectorySnapshot.App.exe
│       └── [Dependencies...]
└── [Prerequisites]
```

## Update Mechanism
- **Automatic Updates**: $UpdateEnabled
- **Check Interval**: Every $UpdateInterval days
- **Update Mode**: Background (non-blocking)
- **Rollback**: Supported through Windows Apps & Features

## Troubleshooting

### Common Issues
1. **Installation Blocked**: Check Windows SmartScreen settings
2. **Certificate Errors**: Ensure signing certificate is trusted
3. **Network Issues**: Verify access to installation URL
4. **Prerequisites**: Ensure .NET 8.0 Desktop Runtime is available

### Logs Location
- Application Event Log: Windows Logs > Application
- ClickOnce Cache: `%USERPROFILE%\AppData\Local\Apps\2.0\`

### Manual Cleanup
```powershell
# Remove application
rundll32 dfshim CleanOnlineAppCache

# Clean ClickOnce cache
Remove-Item -Path "$env:USERPROFILE\AppData\Local\Apps\2.0" -Recurse -Force
```

## Deployment Generated: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
"@

    $DeploymentInfo | Out-File -FilePath "$FullPublishPath\DEPLOYMENT_INFO.md" -Encoding UTF8

    # Create validation script
    $ValidationScript = @"
# ClickOnce Deployment Validation Script
param(
    [Parameter(Mandatory=`$false)]
    [string]`$SetupPath = "setup.exe",

    [Parameter(Mandatory=`$false)]
    [switch]`$TestInstall,

    [Parameter(Mandatory=`$false)]
    [switch]`$TestUninstall
)

`$ErrorActionPreference = "Stop"

if (`$TestInstall) {
    Write-Host "Testing ClickOnce installation..." -ForegroundColor Yellow

    if (-not (Test-Path `$SetupPath)) {
        Write-Error "Setup file not found: `$SetupPath"
        exit 1
    }

    # Test installation
    `$Process = Start-Process -FilePath `$SetupPath -ArgumentList "/S" -PassThru -Wait
    if (`$Process.ExitCode -eq 0) {
        Write-Host "Installation test completed successfully" -ForegroundColor Green

        # Check if application is installed
        `$Apps = Get-WmiObject -Class Win32_Product | Where-Object { `$_.Name -like "*Directory Snapshot*" }
        if (`$Apps) {
            Write-Host "Application found in installed programs" -ForegroundColor Green
        } else {
            Write-Warning "Application not found in installed programs list"
        }
    } else {
        Write-Error "Installation test failed with exit code `$(`$Process.ExitCode)"
    }
}

if (`$TestUninstall) {
    Write-Host "Testing ClickOnce uninstallation..." -ForegroundColor Yellow

    # Find and uninstall the application
    `$Apps = Get-WmiObject -Class Win32_Product | Where-Object { `$_.Name -like "*Directory Snapshot*" }
    if (`$Apps) {
        foreach (`$App in `$Apps) {
            Write-Host "Uninstalling: `$(`$App.Name)" -ForegroundColor Yellow
            `$App.Uninstall()
        }
        Write-Host "Uninstallation test completed" -ForegroundColor Green
    } else {
        Write-Warning "No Directory Snapshot applications found to uninstall"
    }
}

if (-not `$TestInstall -and -not `$TestUninstall) {
    Write-Host "=== ClickOnce Deployment Validation ===" -ForegroundColor Green
    Write-Host "Available tests:"
    Write-Host "  -TestInstall   : Test installation process"
    Write-Host "  -TestUninstall : Test uninstallation process"
    Write-Host ""
    Write-Host "Example: .\validate-clickonce.ps1 -TestInstall"
}
"@

    $ValidationScript | Out-File -FilePath "$FullPublishPath\validate-clickonce.ps1" -Encoding UTF8

    Write-Host ""
    Write-Host "=== ClickOnce Publish Complete ===" -ForegroundColor Green
    Write-Host "Publish Directory: $FullPublishPath"
    Write-Host "Setup File: $FullPublishPath\setup.exe"
    Write-Host "Application Manifest: $FullPublishPath\DirectorySnapshot.App.application"
    Write-Host "Deployment Info: $FullPublishPath\DEPLOYMENT_INFO.md"
    Write-Host "Validation Script: $FullPublishPath\validate-clickonce.ps1"
    Write-Host ""

    if ($InstallUrl) {
        Write-Host "Installation URL: $InstallUrl"
        Write-Host "Users can install from: $InstallUrl/setup.exe"
    } else {
        Write-Host "To deploy, copy the publish folder contents to your web server"
    }

} finally {
    # Clean up temporary files
    if (Test-Path $TempProjectFile) {
        Remove-Item $TempProjectFile -Force
    }
}