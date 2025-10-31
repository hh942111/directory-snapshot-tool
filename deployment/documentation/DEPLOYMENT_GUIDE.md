# Directory Snapshot Tool - Deployment Guide

## Table of Contents
1. [Overview](#overview)
2. [System Requirements](#system-requirements)
3. [Deployment Options](#deployment-options)
4. [Installation Methods](#installation-methods)
5. [Configuration](#configuration)
6. [Troubleshooting](#troubleshooting)
7. [Maintenance](#maintenance)

## Overview

This guide provides comprehensive instructions for deploying the Directory Snapshot Tool in various environments. The application supports multiple deployment methods to accommodate different organizational needs and technical constraints.

### Deployment Architecture

```
Directory Snapshot Tool Deployment
├── MSI Installer (Enterprise)
│   ├── System-wide installation
│   ├── Windows Installer service
│   ├── Registry integration
│   └── Group Policy support
├── ClickOnce (Web Deployment)
│   ├── Web-based installation
│   ├── Automatic updates
│   ├── User-level installation
│   └── .NET Framework integration
└── Portable (Standalone)
    ├── No installation required
    ├── Self-contained deployment
    ├── USB/network drive compatible
    └── Isolated configuration
```

## System Requirements

### Minimum Requirements
- **Operating System:** Windows 7 SP1 (x64) or later
- **Framework:** .NET 8.0 Desktop Runtime
- **Memory:** 512 MB RAM
- **Storage:** 100 MB available disk space
- **Display:** 1024x768 screen resolution
- **Privileges:** Standard user account (MSI requires Administrator)

### Recommended Requirements
- **Operating System:** Windows 10 version 1903 or later
- **Framework:** .NET 8.0 Desktop Runtime (latest)
- **Memory:** 2 GB RAM or more
- **Storage:** 500 MB available disk space
- **Display:** 1920x1080 or higher resolution
- **Privileges:** Administrator account for full functionality

### Network Requirements (ClickOnce only)
- **Internet Connection:** Required for initial installation and updates
- **Firewall:** Allow outbound HTTPS connections
- **Proxy:** Proxy server configuration may be required

## Deployment Options

### 1. MSI Installer (Recommended for Enterprise)

**Use Cases:**
- Enterprise environments
- Domain-joined computers
- Group Policy deployment
- Silent installation requirements
- System-wide availability

**Features:**
- Windows Installer technology
- Administrative installation
- Repair and rollback capabilities
- Custom installation paths
- Start menu and desktop shortcuts
- Uninstall support

**File Location:** `deployment/msi/bin/installer/DirectorySnapshotTool-{version}.msi`

### 2. ClickOnce Deployment

**Use Cases:**
- Web-based deployment
- Automatic update requirements
- User-initiated installation
- Limited administrative rights
- Development/testing environments

**Features:**
- Browser-based installation
- Automatic application updates
- User-level installation
- Security sandbox
- Version rollback capability
- Offline availability after installation

**File Location:** `src/DirectorySnapshot.App/publish/`

### 3. Portable Distribution

**Use Cases:**
- USB drive deployment
- Network share deployment
- Temporary installations
- Testing environments
- Isolated deployments

**Features:**
- No installation required
- Self-contained deployment
- Portable configuration
- Multiple instance support
- No registry modifications
- Easy cleanup

**File Location:** `deployment/portable/portable-release/`

## Installation Methods

### MSI Installation

#### Interactive Installation
1. Download the MSI file from the official distribution site
2. Double-click the MSI file to start the installer
3. Follow the installation wizard prompts
4. Choose installation directory (default: `C:\Program Files\DirectorySnapshot\`)
5. Select additional options (desktop shortcut, start menu items)
6. Click "Install" to begin installation
7. Launch the application from Start Menu or desktop shortcut

#### Silent Installation
```batch
REM Silent installation with default options
msiexec /i "DirectorySnapshotTool-1.0.0.0.msi" /quiet /norestart

REM Silent installation with custom path
msiexec /i "DirectorySnapshotTool-1.0.0.0.msi" /quiet /norestart INSTALLFOLDER="C:\Apps\DirectorySnapshot"

REM Silent installation with logging
msiexec /i "DirectorySnapshotTool-1.0.0.0.msi" /quiet /norestart /l*v "install.log"
```

#### Group Policy Deployment
1. Copy MSI file to a network share accessible by target computers
2. Open Group Policy Management Console
3. Create or edit a Group Policy Object
4. Navigate to Computer Configuration > Policies > Software Settings > Software Installation
5. Right-click and select "New > Package"
6. Browse to the MSI file location
7. Select "Assigned" deployment method
8. Configure installation options as needed
9. Link the GPO to appropriate organizational units

#### PowerShell Installation
```powershell
# Download and install MSI
$msiPath = "C:\Temp\DirectorySnapshotTool-1.0.0.0.msi"
Invoke-WebRequest -Uri "https://releases.example.com/DirectorySnapshotTool-1.0.0.0.msi" -OutFile $msiPath

# Install with logging
Start-Process -FilePath "msiexec.exe" -ArgumentList "/i `"$msiPath`" /quiet /norestart /l*v `"C:\Temp\install.log`"" -Wait

# Verify installation
if (Get-WmiObject -Class Win32_Product | Where-Object { $_.Name -like "*Directory Snapshot*" }) {
    Write-Host "Installation completed successfully"
} else {
    Write-Error "Installation failed"
}
```

### ClickOnce Installation

#### Web Browser Installation
1. Navigate to the ClickOnce deployment URL
2. Click on the application manifest link (`.application` file)
3. Browser will prompt to run or save the application
4. Click "Run" to start the installation
5. Accept security prompts and trust the publisher
6. Application will download and install automatically
7. Launch from Start Menu or desktop shortcut

#### Direct Manifest Installation
```batch
REM Install from local manifest file
rundll32 dfshim CleanOnlineAppCache
start "" "DirectorySnapshot.App.application"
```

#### Corporate Deployment
1. Host the ClickOnce files on an internal web server or file share
2. Configure IIS with appropriate MIME types:
   - `.application` → `application/x-ms-application`
   - `.manifest` → `application/x-ms-manifest`
   - `.deploy` → `application/octet-stream`
3. Distribute the installation URL to users
4. Users can install via web browser or direct link

### Portable Installation

#### Manual Deployment
1. Download the portable ZIP file
2. Extract to desired location (e.g., `C:\PortableApps\DirectorySnapshot\`)
3. Navigate to the extracted folder
4. Run `Start DirectorySnapshot.bat` to launch the application
5. Application will create necessary folders on first run

#### Network Deployment
```batch
REM Copy portable version to network share
xcopy /E /I "DirectorySnapshotTool" "\\server\share\Apps\DirectorySnapshot\"

REM Create desktop shortcut for users
echo [InternetShortcut] > "%USERPROFILE%\Desktop\Directory Snapshot.url"
echo URL=file://\\server\share\Apps\DirectorySnapshot\Start DirectorySnapshot.bat >> "%USERPROFILE%\Desktop\Directory Snapshot.url"
```

#### USB Drive Deployment
1. Extract portable version to USB drive root or subfolder
2. Create `autorun.inf` file for automatic launching (optional):
```ini
[autorun]
open=DirectorySnapshotTool\Start DirectorySnapshot.bat
icon=DirectorySnapshotTool\app.ico
label=Directory Snapshot Tool
```

## Configuration

### Application Configuration

#### System-wide Configuration (MSI)
- Configuration files: `%ProgramFiles%\DirectorySnapshot\config\`
- User settings: `%APPDATA%\DirectorySnapshot\`
- Application logs: `%ProgramData%\DirectorySnapshot\Logs\`
- Temporary files: `%TEMP%\DirectorySnapshot\`

#### User-level Configuration (ClickOnce)
- Application files: `%LOCALAPPDATA%\Apps\2.0\[hash]\DirectorySnapshot\`
- User settings: `%LOCALAPPDATA%\DirectorySnapshot\`
- Application logs: `%LOCALAPPDATA%\DirectorySnapshot\Logs\`

#### Portable Configuration
- Configuration files: `[App Directory]\Config\`
- User settings: `[App Directory]\Config\settings.json`
- Application logs: `[App Directory]\Logs\`
- Data files: `[App Directory]\Data\`

#### Configuration File Format
```json
{
  "general": {
    "theme": "light",
    "language": "en-US",
    "autoSave": true,
    "maxRecentItems": 10
  },
  "snapshots": {
    "defaultPath": "Documents\\Snapshots",
    "compressionLevel": "medium",
    "includeHiddenFiles": false,
    "maxSnapshotSize": "1GB"
  },
  "performance": {
    "maxThreads": 4,
    "cacheSize": "256MB",
    "enableLogging": true,
    "logLevel": "information"
  },
  "security": {
    "allowExternalPlugins": false,
    "encryptSnapshots": false,
    "requireAuthentication": false
  }
}
```

### Registry Settings (MSI only)

#### Application Registry Keys
```
HKEY_LOCAL_MACHINE\SOFTWARE\DirectorySnapshot
├── InstallPath (REG_SZ): Installation directory
├── Version (REG_SZ): Application version
├── InstallDate (REG_SZ): Installation date
└── Features (REG_DWORD): Enabled features bitmask

HKEY_CURRENT_USER\SOFTWARE\DirectorySnapshot
├── FirstRun (REG_DWORD): First run indicator
├── Theme (REG_SZ): UI theme preference
├── WindowState (REG_SZ): Last window state
└── RecentFiles (REG_MULTI_SZ): Recent file list
```

#### Uninstall Registry Entry
```
HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{ProductCode}
├── DisplayName (REG_SZ): Directory Snapshot Tool
├── DisplayVersion (REG_SZ): 1.0.0.0
├── Publisher (REG_SZ): DirectorySnapshot
├── InstallLocation (REG_SZ): C:\Program Files\DirectorySnapshot\
├── UninstallString (REG_SZ): MsiExec.exe /X{ProductCode}
└── QuietUninstallString (REG_SZ): MsiExec.exe /X{ProductCode} /quiet
```

### Group Policy Configuration

#### Administrative Templates
Create custom ADMX files for centralized configuration:

```xml
<!-- DirectorySnapshot.admx -->
<policyDefinitions>
  <policyNamespaces>
    <target prefix="directorySnapshot" namespace="DirectorySnapshot.Policies" />
  </policyNamespaces>

  <categories>
    <category name="DirectorySnapshotSettings" displayName="Directory Snapshot Settings" />
  </categories>

  <policies>
    <policy name="DisableAutoUpdate"
            class="Both"
            displayName="Disable Automatic Updates"
            explainText="Prevents the application from checking for and installing updates automatically."
            key="SOFTWARE\Policies\DirectorySnapshot">
      <parentCategory ref="DirectorySnapshotSettings" />
      <supportedOn ref="windows:SUPPORTED_WindowsVista" />
      <enabledValue>
        <decimal value="1" />
      </enabledValue>
      <disabledValue>
        <decimal value="0" />
      </disabledValue>
      <valueName>DisableAutoUpdate</valueName>
    </policy>
  </policies>
</policyDefinitions>
```

## Troubleshooting

### Common Installation Issues

#### MSI Installation Problems

**Error 1603: Fatal error during installation**
- **Cause:** Insufficient privileges, corrupted installer, or conflicting software
- **Solution:**
  ```batch
  REM Run as administrator
  runas /user:Administrator "msiexec /i DirectorySnapshotTool.msi"

  REM Clean up previous installation attempts
  msiexec /x {ProductCode} /quiet
  reg delete "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{ProductCode}" /f
  ```

**Error 2502/2503: Internal Error**
- **Cause:** Temporary folder permissions issue
- **Solution:**
  ```batch
  REM Fix temporary folder permissions
  takeown /f %TEMP% /r /d y
  icacls %TEMP% /grant %USERNAME%:(OI)(CI)F /t
  ```

#### ClickOnce Installation Problems

**Application cannot be started**
- **Cause:** .NET Framework version mismatch or corrupted cache
- **Solution:**
  ```batch
  REM Clear ClickOnce cache
  rundll32 dfshim CleanOnlineAppCache

  REM Reset user settings
  del /q "%LOCALAPPDATA%\Apps\2.0\*"
  ```

**Trust not granted**
- **Cause:** Untrusted publisher or restrictive security policy
- **Solution:**
  - Install publisher certificate to Trusted Publishers store
  - Configure ClickOnce trust prompts in Internet Options
  - Use Group Policy to configure trusted sites

#### Portable Distribution Problems

**Application fails to start**
- **Cause:** Missing dependencies or corrupted files
- **Solution:**
  ```batch
  REM Verify file integrity
  dir /s DirectorySnapshotTool\

  REM Check for required files
  if not exist "DirectorySnapshotTool\DirectorySnapshot.App.exe" (
      echo Missing main executable
  )

  if not exist "DirectorySnapshotTool\portable.config" (
      echo Missing portable configuration
  )
  ```

### Runtime Issues

#### Performance Problems
- **High memory usage:** Increase virtual memory or reduce cache size
- **Slow startup:** Exclude application folder from antivirus scans
- **File access errors:** Run with elevated privileges or check file permissions

#### Configuration Issues
- **Settings not persisting:** Check folder write permissions
- **Invalid configuration:** Reset to defaults by deleting config files
- **Licensing errors:** Verify application integrity and reinstall if necessary

### Diagnostic Tools

#### Log Analysis
```powershell
# Analyze application logs
$logPath = "$env:LOCALAPPDATA\DirectorySnapshot\Logs\application.log"
if (Test-Path $logPath) {
    Get-Content $logPath | Where-Object { $_ -match "ERROR|FATAL" } | Select-Object -Last 20
}
```

#### System Information Collection
```batch
REM Collect system information for support
systeminfo > system_info.txt
msinfo32 /report system_report.txt
dxdiag /t directx_info.txt
```

## Maintenance

### Update Management

#### MSI Updates
- Download new MSI version
- Run installation over existing version
- MSI handles upgrade automatically
- Previous version is uninstalled during upgrade

#### ClickOnce Updates
- Updates are automatic by default
- Check update settings in application
- Force update check from Help menu
- Rollback available through Control Panel

#### Portable Updates
- Download new portable version
- Extract to new folder
- Copy configuration and data from old version
- Update shortcuts and launchers

### Backup and Recovery

#### Configuration Backup
```powershell
# Backup application configuration
$backupPath = "C:\Backup\DirectorySnapshot_$(Get-Date -Format 'yyyyMMdd')"
New-Item -ItemType Directory -Path $backupPath -Force

# MSI installation
if (Test-Path "$env:APPDATA\DirectorySnapshot") {
    Copy-Item "$env:APPDATA\DirectorySnapshot" "$backupPath\UserData" -Recurse
}

# Registry export
reg export "HKEY_CURRENT_USER\SOFTWARE\DirectorySnapshot" "$backupPath\registry.reg"
```

#### Configuration Restore
```powershell
# Restore from backup
$backupPath = "C:\Backup\DirectorySnapshot_20231201"

if (Test-Path "$backupPath\UserData") {
    Copy-Item "$backupPath\UserData\*" "$env:APPDATA\DirectorySnapshot\" -Recurse -Force
}

if (Test-Path "$backupPath\registry.reg") {
    reg import "$backupPath\registry.reg"
}
```

### Uninstallation

#### MSI Uninstallation
```batch
REM Interactive uninstall
appwiz.cpl

REM Silent uninstall by product name
wmic product where "name like '%Directory Snapshot%'" call uninstall /nointeractive

REM Silent uninstall by product code
msiexec /x {ProductCode} /quiet /norestart
```

#### ClickOnce Uninstallation
```batch
REM Through Control Panel
appwiz.cpl

REM Manual cleanup
rundll32 dfshim CleanOnlineAppCache
del /q "%LOCALAPPDATA%\Apps\2.0\*"
reg delete "HKCU\SOFTWARE\Classes\Software\Microsoft\Windows\CurrentVersion\Deployment\SideBySide" /f
```

#### Portable Cleanup
```batch
REM Simply delete the application folder
rmdir /s /q "C:\PortableApps\DirectorySnapshot"

REM Clean temporary files if any
del /q "%TEMP%\DirectorySnapshot*"
```

### Monitoring and Logs

#### Log Locations
- **MSI:** `%ProgramData%\DirectorySnapshot\Logs\`
- **ClickOnce:** `%LOCALAPPDATA%\DirectorySnapshot\Logs\`
- **Portable:** `[App Directory]\Logs\`

#### Log Analysis
```powershell
# Monitor application logs
Get-Content -Path "C:\ProgramData\DirectorySnapshot\Logs\application.log" -Wait -Tail 10

# Analyze error patterns
$logs = Get-Content "application.log"
$errors = $logs | Where-Object { $_ -match "ERROR|EXCEPTION" }
$errors | Group-Object { ($_ -split '\s+')[3] } | Sort-Object Count -Descending
```

---

For additional support and troubleshooting assistance, contact the IT support team or consult the online documentation at [support website].