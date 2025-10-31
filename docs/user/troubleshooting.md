# Troubleshooting Guide

## Quick Problem Solver

### Application Won't Start
```
Issue: Double-clicking DirectorySnapshot.Desktop.exe does nothing
Solutions:
1. Check if .NET 8.0 Runtime is installed
2. Run as Administrator
3. Check Windows Event Viewer for errors
4. Try portable version
5. Temporarily disable antivirus
```

### Hotkeys Don't Work
```
Issue: Global hotkeys not responding
Solutions:
1. Run application as Administrator
2. Check for conflicting applications
3. Verify hotkey settings in configuration
4. Test with different key combinations
5. Restart Windows Explorer
```

### High Memory Usage
```
Issue: Application consuming too much RAM
Solutions:
1. Reduce MaxWorkerThreads in settings
2. Enable compression for snapshots
3. Reduce thumbnail size in screenshot settings
4. Clear old snapshots and cache
5. Restart application
```

## Detailed Troubleshooting

### Installation Issues

#### Problem: "This app can't run on your PC"
**Cause**: Incompatible Windows version or architecture
**Solution**:
1. Verify Windows 10 (1903+) or Windows 11
2. Ensure 64-bit (x64) system
3. Check processor compatibility
4. Update Windows to latest version

```cmd
# Check Windows version
winver

# Check system architecture
wmic os get osarchitecture

# Check processor compatibility
wmic cpu get name
```

#### Problem: ".NET Runtime not found"
**Cause**: Missing .NET 8.0 Runtime
**Solution**:
1. Download from [Microsoft .NET Downloads](https://dotnet.microsoft.com/download/dotnet/8.0)
2. Install ".NET 8.0 Runtime" (not SDK unless developing)
3. Restart computer after installation
4. Verify installation:

```cmd
dotnet --list-runtimes
```

#### Problem: "Access Denied" during installation
**Cause**: Insufficient permissions
**Solution**:
1. Right-click installer
2. Select "Run as administrator"
3. Choose installation directory you have write access to
4. Temporarily disable antivirus during installation

### Startup Issues

#### Problem: Application starts but immediately crashes
**Diagnostics**:
```cmd
# Generate crash report
DirectorySnapshot.Desktop.exe --diagnostic-report

# Check Windows Event Viewer
eventvwr.msc
# Navigate to: Windows Logs > Application
# Look for errors from DirectorySnapshot
```

**Common Causes and Solutions**:

1. **Corrupted Configuration**
   ```cmd
   # Reset to defaults
   DirectorySnapshot.Desktop.exe --reset-settings
   ```

2. **Missing Dependencies**
   ```cmd
   # Verify all required files
   DirectorySnapshot.Desktop.exe --verify-installation
   ```

3. **Antivirus Interference**
   - Add installation folder to antivirus exclusions
   - Add executable to antivirus whitelist
   - Temporarily disable real-time protection

#### Problem: Application starts but UI doesn't appear
**Cause**: Hidden or minimized to system tray
**Solution**:
1. Check system tray for application icon
2. Right-click tray icon → "Show Main Window"
3. If no tray icon, reset window position:

```cmd
DirectorySnapshot.Desktop.exe --reset-window-position
```

### Hotkey Issues

#### Problem: Global hotkeys not registering
**Diagnostic Steps**:
1. **Check Current Hotkey Registration**:
   ```
   Settings → Hotkeys → Test Hotkeys
   ```

2. **Identify Conflicts**:
   - Open Task Manager
   - Check running applications for hotkey conflicts
   - Common conflicts: Steam, Discord, OBS, IDEs

3. **Windows Hotkey Restrictions**:
   - Some combinations reserved by Windows
   - Avoid: Win+L, Ctrl+Alt+Del, Alt+Tab
   - Try alternative combinations

**Solutions**:

1. **Run as Administrator**:
   ```cmd
   # Right-click executable
   # Select "Run as administrator"
   ```

2. **Change Hotkey Combinations**:
   ```json
   {
     "Hotkeys": {
       "SaveSnapshot": "Ctrl+Alt+F1",
       "RestoreSnapshot": "Ctrl+Alt+F2"
     }
   }
   ```

3. **Restart Windows Explorer**:
   ```cmd
   # Open Task Manager
   # Find "Windows Explorer"
   # Right-click → Restart
   ```

#### Problem: Hotkeys work intermittently
**Causes and Solutions**:
- **Focus Issues**: Ensure "Global" is enabled in hotkey settings
- **Application Conflicts**: Close conflicting applications temporarily
- **System Load**: High CPU usage can delay hotkey processing
- **Window Focus**: Some applications block global hotkeys

### Performance Issues

#### Problem: Slow snapshot creation
**Performance Analysis**:
```cmd
# Enable performance logging
DirectorySnapshot.Desktop.exe --enable-performance-logging

# Check performance metrics
DirectorySnapshot.Desktop.exe --performance-report
```

**Optimization Steps**:

1. **File System Optimization**:
   ```json
   {
     "Performance": {
       "MaxWorkerThreads": 4,
       "ChunkSize": 2048,
       "UseParallelProcessing": true
     }
   }
   ```

2. **Exclude Large/Unnecessary Files**:
   ```json
   {
     "DirectorySettings": {
       "ExcludePatterns": [
         "*.tmp", "*.log", "*.cache",
         "bin/", "obj/", "node_modules/",
         "*.mp4", "*.avi", "*.iso"
       ]
     }
   }
   ```

3. **Storage Optimization**:
   - Use SSD instead of HDD for snapshot storage
   - Ensure sufficient free space (20% minimum)
   - Defragment traditional hard drives

#### Problem: High memory usage during operations
**Memory Optimization**:
```json
{
  "Performance": {
    "MemoryLimit": 1073741824,
    "EnableMemoryOptimization": true,
    "UseStreamingMode": true,
    "MaxConcurrentFiles": 10
  }
}
```

**Monitoring Tools**:
```cmd
# Windows Performance Monitor
perfmon.exe

# Task Manager Memory Details
taskmgr.exe

# Application-specific memory info
DirectorySnapshot.Desktop.exe --memory-info
```

### Snapshot Issues

#### Problem: Snapshot creation fails
**Common Error Messages and Solutions**:

1. **"Access denied to file [filename]"**:
   ```
   Causes:
   - File in use by another application
   - Insufficient permissions
   - File is locked or corrupted

   Solutions:
   - Close applications using the file
   - Run as administrator
   - Add file to exclude patterns
   - Check file permissions
   ```

2. **"Insufficient disk space"**:
   ```
   Causes:
   - Target drive full
   - Snapshot directory out of space
   - Temporary space exhausted

   Solutions:
   - Free up disk space
   - Change snapshot storage location
   - Enable cleanup policies
   - Use compression
   ```

3. **"Path too long"**:
   ```
   Causes:
   - Windows 260-character path limit
   - Deeply nested directory structures

   Solutions:
   - Enable long path support in Windows
   - Move directories to shorter paths
   - Use symbolic links
   ```

#### Problem: Snapshots appear corrupted
**Verification and Repair**:
```cmd
# Verify snapshot integrity
DirectorySnapshot.Desktop.exe --verify-snapshots

# Repair corrupted snapshots
DirectorySnapshot.Desktop.exe --repair-snapshots

# Export snapshot for analysis
DirectorySnapshot.Desktop.exe --export-snapshot [snapshot-id]
```

### Restore Issues

#### Problem: Restore operation fails
**Diagnostic Information**:
```cmd
# Check restore prerequisites
DirectorySnapshot.Desktop.exe --check-restore-requirements

# Preview restore operation
DirectorySnapshot.Desktop.exe --preview-restore [snapshot-id]
```

**Common Issues and Solutions**:

1. **Files in Use**:
   ```
   Error: "Cannot overwrite file, it is in use"

   Solutions:
   - Close applications using target files
   - Use Process Explorer to find file handles
   - Restart in Safe Mode for system files
   - Use "Force Restore" option (dangerous)
   ```

2. **Permission Errors**:
   ```
   Error: "Access denied during restore"

   Solutions:
   - Run as administrator
   - Take ownership of target directory
   - Check file/folder permissions
   - Disable antivirus temporarily
   ```

3. **Space Issues**:
   ```
   Error: "Insufficient space for restore"

   Solutions:
   - Free up disk space
   - Use selective restore
   - Restore to different location
   - Enable compression during restore
   ```

### Configuration Issues

#### Problem: Settings not saving
**Diagnostics**:
```cmd
# Check configuration file permissions
DirectorySnapshot.Desktop.exe --check-config-permissions

# Validate configuration syntax
DirectorySnapshot.Desktop.exe --validate-config

# Reset to defaults
DirectorySnapshot.Desktop.exe --reset-config
```

**Common Causes**:
- Configuration file is read-only
- Insufficient permissions to settings directory
- Corrupted JSON syntax
- Antivirus blocking file writes

#### Problem: Application keeps resetting settings
**Possible Causes and Solutions**:
1. **Multiple Instances**: Only run one instance at a time
2. **Sync Conflicts**: Check if settings are in cloud-synced folder
3. **Permission Issues**: Ensure write access to settings directory
4. **Antivirus**: Add settings folder to exclusions

### Network and Cloud Storage Issues

#### Problem: Slow performance with network drives
**Optimization for Network Storage**:
```json
{
  "Network": {
    "EnableNetworkOptimization": true,
    "NetworkTimeout": 30000,
    "RetryAttempts": 3,
    "UseLocalCache": true
  }
}
```

**Best Practices**:
- Use local storage for active snapshots
- Network storage for archives only
- Ensure stable network connection
- Use wired connection for large transfers

#### Problem: Cloud sync conflicts
**Cloud Storage Compatibility**:
- **OneDrive**: Generally compatible, occasional sync delays
- **Dropbox**: Works well, use selective sync
- **Google Drive**: May have issues with large files
- **iCloud**: Not recommended due to file system limitations

## Advanced Troubleshooting

### Registry Issues

#### Cleaning Registry Entries (if needed)
```reg
# Export current registry (backup)
regedit /e backup.reg

# Remove application entries (if corrupted)
reg delete "HKEY_CURRENT_USER\Software\DirectorySnapshotTool" /f
reg delete "HKEY_LOCAL_MACHINE\SOFTWARE\DirectorySnapshotTool" /f
```

### Windows Event Log Analysis

#### Check Application Logs
```cmd
# Open Event Viewer
eventvwr.msc

# Navigate to: Applications and Services Logs
# Look for: DirectorySnapshotTool

# Export logs for analysis
wevtutil epl Application app_log.evtx
```

### Performance Monitoring

#### Monitor System Resources
```cmd
# CPU and Memory usage
typeperf "\Process(DirectorySnapshot*)\% Processor Time" "\Process(DirectorySnapshot*)\Working Set"

# Disk I/O monitoring
typeperf "\PhysicalDisk(_Total)\Disk Reads/sec" "\PhysicalDisk(_Total)\Disk Writes/sec"
```

### Safe Mode Troubleshooting

#### Running in Safe Mode
1. Boot Windows in Safe Mode
2. Navigate to application directory
3. Run: `DirectorySnapshot.Desktop.exe --safe-mode`
4. Test basic functionality
5. Export logs and settings

## Recovery Procedures

### Complete Application Reset
```cmd
# 1. Export important snapshots
DirectorySnapshot.Desktop.exe --export-all-snapshots

# 2. Uninstall application
# 3. Delete remaining folders:
rmdir /s "%AppData%\DirectorySnapshotTool"
rmdir /s "%LocalAppData%\DirectorySnapshotTool"

# 4. Clean registry (optional)
# 5. Reinstall application
# 6. Import snapshots
```

### Data Recovery
```cmd
# Recover from backup snapshots
DirectorySnapshot.Desktop.exe --recover-from-backup

# Extract from corrupted snapshot
DirectorySnapshot.Desktop.exe --emergency-extract [snapshot-file]

# Rebuild snapshot database
DirectorySnapshot.Desktop.exe --rebuild-database
```

## Getting Support

### Before Contacting Support

1. **Collect System Information**:
   ```cmd
   DirectorySnapshot.Desktop.exe --system-info > system-info.txt
   ```

2. **Generate Diagnostic Report**:
   ```cmd
   DirectorySnapshot.Desktop.exe --diagnostic-report > diagnostic.txt
   ```

3. **Gather Log Files**:
   ```
   Location: %AppData%\DirectorySnapshotTool\Logs\
   Files: application.log, error.log, performance.log
   ```

### Support Channels

1. **GitHub Issues**: For bugs and feature requests
2. **GitHub Discussions**: For questions and help
3. **Email**: support@directorysnapshoottool.com
4. **Documentation**: Check [FAQ](faq.md) and [User Manual](user-manual.md)

### Information to Include

When reporting issues, please include:
- Windows version and build number
- Application version
- Exact error messages
- Steps to reproduce the problem
- System information file
- Relevant log files
- Screenshots of error dialogs

## Preventive Measures

### Regular Maintenance
```cmd
# Weekly maintenance script
DirectorySnapshot.Desktop.exe --cleanup-temp-files
DirectorySnapshot.Desktop.exe --optimize-database
DirectorySnapshot.Desktop.exe --verify-snapshots
DirectorySnapshot.Desktop.exe --update-check
```

### Backup Strategies
1. **Export Important Snapshots**: Regularly export critical snapshots
2. **Settings Backup**: Export application settings weekly
3. **System Backup**: Include snapshot directory in system backups
4. **Version Control**: Keep installer files for application versions

### Monitor System Health
- Check available disk space regularly
- Monitor application performance metrics
- Review error logs monthly
- Update Windows and .NET runtime
- Keep antivirus definitions current

---

**Still having issues?**
Contact support with detailed information about your problem. We're here to help!