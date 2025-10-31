# Installation and Configuration Guide

## System Requirements

### Minimum Requirements
- **Operating System**: Windows 10 version 1903 (Build 18362) or later
- **Architecture**: x64 (64-bit)
- **.NET Runtime**: .NET 8.0 Runtime
- **Memory**: 512 MB RAM
- **Storage**: 500 MB free disk space
- **Display**: 1024x768 resolution

### Recommended Requirements
- **Operating System**: Windows 11 (latest version)
- **Architecture**: x64 (64-bit)
- **.NET Runtime**: .NET 8.0 SDK (for development)
- **Memory**: 2 GB RAM or more
- **Storage**: 2 GB free disk space
- **Display**: 1920x1080 resolution or higher
- **CPU**: Quad-core processor 2.0 GHz or faster

## Installation Methods

### Method 1: Installer Package (Recommended)

1. **Download the Installer**
   - Visit the [Releases](../../releases) page
   - Download the latest `DirectorySnapshotTool-Setup-x64.msi`

2. **Run the Installer**
   - Right-click the downloaded file and select "Run as administrator"
   - Follow the installation wizard
   - Choose installation directory (default: `C:\Program Files\DirectorySnapshotTool`)
   - Select additional components:
     - ✅ Desktop shortcut
     - ✅ Start menu entry
     - ✅ Context menu integration
     - ✅ File associations

3. **Complete Installation**
   - Click "Install" to begin
   - Wait for installation to complete
   - Click "Finish" to launch the application

### Method 2: Portable Version

1. **Download Portable Package**
   - Download `DirectorySnapshotTool-Portable-x64.zip`
   - Extract to your preferred location (e.g., `C:\Tools\DirectorySnapshot`)

2. **First Run Setup**
   - Navigate to the extracted folder
   - Run `DirectorySnapshot.Desktop.exe`
   - The application will create necessary configuration files

### Method 3: Build from Source

See [Development Setup Guide](../developer/development-setup.md) for building from source.

## Prerequisites Installation

### Install .NET 8.0 Runtime

#### Automatic Installation
The installer will automatically download and install .NET 8.0 Runtime if not present.

#### Manual Installation
1. Visit [Microsoft .NET Download](https://dotnet.microsoft.com/download/dotnet/8.0)
2. Download ".NET 8.0 Runtime" (not SDK unless developing)
3. Run the installer and follow the prompts

#### Verify Installation
```cmd
dotnet --version
```
Should display version 8.0.x or later.

## Initial Configuration

### First Launch Setup

1. **Launch Application**
   - Run `DirectorySnapshot.Desktop.exe`
   - Accept User Account Control (UAC) prompt if shown

2. **Initial Configuration Wizard**
   - **Welcome Screen**: Click "Get Started"
   - **Directory Selection**: Choose your first target directory
   - **Hotkey Configuration**: Accept defaults or customize
   - **Storage Location**: Choose where snapshots are stored
   - **Screenshot Settings**: Configure capture preferences

3. **Create First Snapshot**
   - Press `Ctrl+Alt+S` to test snapshot creation
   - Enter a title like "Initial Setup Test"
   - Click "Save Snapshot"

### Configuration Files

The application creates configuration files in:
- **User Settings**: `%AppData%\DirectorySnapshotTool\`
- **Application Data**: `%LocalAppData%\DirectorySnapshotTool\`

#### Main Configuration File
Located at: `%AppData%\DirectorySnapshotTool\appsettings.json`

```json
{
  "Application": {
    "StartMinimized": false,
    "MinimizeToTray": true,
    "ShowNotifications": true,
    "AutoStartWithWindows": false
  },
  "Hotkeys": {
    "SaveSnapshot": "Ctrl+Alt+S",
    "QuickSave": "Ctrl+Shift+S",
    "RestoreSnapshot": "Ctrl+Alt+R",
    "QuickRestore": "Ctrl+Shift+R",
    "ShowMainWindow": "Ctrl+Alt+D"
  },
  "Storage": {
    "BasePath": "%AppData%\\DirectorySnapshotTool\\Snapshots",
    "MaxSnapshots": 100,
    "MaxAgeInDays": 365,
    "AutoCleanup": true,
    "CompressionEnabled": true
  },
  "Screenshots": {
    "CaptureMode": "PrimaryMonitor",
    "ThumbnailSize": 256,
    "Quality": 85,
    "Format": "JPEG"
  },
  "Performance": {
    "MaxWorkerThreads": 4,
    "ChunkSize": 1024,
    "MemoryLimit": 1073741824
  },
  "Security": {
    "EncryptSnapshots": false,
    "RequirePassword": false,
    "BackupBeforeRestore": true
  }
}
```

## Advanced Configuration

### Hotkey Customization

#### Supported Modifier Keys
- `Ctrl` - Control key
- `Alt` - Alt key
- `Shift` - Shift key
- `Win` - Windows key

#### Supported Keys
- Letter keys: `A` through `Z`
- Number keys: `0` through `9`
- Function keys: `F1` through `F12`
- Special keys: `Space`, `Enter`, `Escape`, `Tab`

#### Example Configurations
```json
{
  "Hotkeys": {
    "SaveSnapshot": "Ctrl+Alt+S",
    "QuickSave": "Win+S",
    "RestoreSnapshot": "Ctrl+Alt+R",
    "QuickRestore": "Win+R",
    "ShowMainWindow": "Ctrl+Shift+D"
  }
}
```

### Storage Configuration

#### Custom Storage Location
```json
{
  "Storage": {
    "BasePath": "D:\\MySnapshots",
    "MaxSnapshots": 50,
    "MaxSizeInGB": 10,
    "AutoCleanup": true
  }
}
```

#### Cleanup Policies
```json
{
  "Storage": {
    "CleanupPolicies": {
      "EnableAutoCleanup": true,
      "MaxSnapshots": 100,
      "MaxAgeInDays": 365,
      "MaxTotalSizeInGB": 20,
      "CleanupFrequency": "Daily"
    }
  }
}
```

### Directory-Specific Settings

#### Ignore Patterns
```json
{
  "DirectorySettings": {
    "IgnorePatterns": [
      "*.tmp",
      "*.log",
      "node_modules/",
      ".git/",
      "bin/",
      "obj/"
    ]
  }
}
```

#### Include Only Patterns
```json
{
  "DirectorySettings": {
    "IncludePatterns": [
      "*.cs",
      "*.xaml",
      "*.json",
      "*.md"
    ]
  }
}
```

## Security Configuration

### Password Protection
```json
{
  "Security": {
    "RequirePassword": true,
    "PasswordMethod": "Windows",
    "EncryptSnapshots": true,
    "EncryptionAlgorithm": "AES256"
  }
}
```

### Backup Settings
```json
{
  "Security": {
    "BackupBeforeRestore": true,
    "BackupLocation": "%AppData%\\DirectorySnapshotTool\\Backups",
    "MaxBackups": 10
  }
}
```

## Troubleshooting Installation

### Common Issues

#### Issue: "Application failed to start"
**Solution**:
1. Verify .NET 8.0 Runtime is installed
2. Run as administrator
3. Check Windows Event Viewer for errors

#### Issue: "Hotkeys not working"
**Solution**:
1. Check for conflicting applications
2. Run as administrator
3. Verify hotkey configuration in settings

#### Issue: "Access denied errors"
**Solution**:
1. Run as administrator for initial setup
2. Grant folder permissions manually
3. Use portable version if needed

#### Issue: "High memory usage"
**Solution**:
1. Reduce MaxWorkerThreads in configuration
2. Enable compression
3. Reduce thumbnail size

### Diagnostic Information

#### System Information Command
```cmd
DirectorySnapshot.Desktop.exe --system-info
```

#### Log File Location
```
%AppData%\DirectorySnapshotTool\Logs\
```

#### Configuration Validation
```cmd
DirectorySnapshot.Desktop.exe --validate-config
```

## Uninstallation

### Method 1: Windows Settings
1. Open Windows Settings
2. Go to Apps & Features
3. Find "Directory Snapshot Tool"
4. Click "Uninstall"

### Method 2: Control Panel
1. Open Control Panel
2. Go to Programs and Features
3. Find "Directory Snapshot Tool"
4. Click "Uninstall"

### Method 3: Manual Removal (Portable)
1. Delete application folder
2. Delete configuration folder: `%AppData%\DirectorySnapshotTool\`
3. Delete cache folder: `%LocalAppData%\DirectorySnapshotTool\`

### Clean Uninstall
To remove all traces:
1. Uninstall using method 1 or 2
2. Delete remaining folders:
   - `%AppData%\DirectorySnapshotTool\`
   - `%LocalAppData%\DirectorySnapshotTool\`
3. Clean registry (optional):
   - `HKEY_CURRENT_USER\Software\DirectorySnapshotTool`

## Next Steps

After installation, see:
- [User Manual](user-manual.md) for detailed usage instructions
- [FAQ](faq.md) for common questions
- [Troubleshooting](troubleshooting.md) for problem resolution

## Support

For installation support:
- 📧 Email: support@directorysnapshoottool.com
- 💬 Community: [GitHub Discussions](../../discussions)
- 🐛 Bug Reports: [GitHub Issues](../../issues)