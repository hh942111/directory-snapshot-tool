# Frequently Asked Questions (FAQ)

## General Questions

### What is Directory Snapshot Tool?
Directory Snapshot Tool is a Windows application that allows you to capture, manage, and restore complete directory states with visual context. It's like a version control system for any folder on your computer, with automatic screenshot capture to help you remember what each version was about.

### How is this different from regular backup software?
Unlike traditional backup software that focuses on disaster recovery, Directory Snapshot Tool is designed for:
- **Quick experimentation**: Save current state before trying changes
- **Visual context**: Screenshots help you remember what each version looked like
- **Instant access**: Global hotkeys for immediate save/restore
- **Development workflow**: Perfect for configuration files, projects, and creative work

### What file types and sizes are supported?
- **File Types**: All file types are supported
- **File Size Limits**: Up to 100MB per file (configurable)
- **Directory Size**: Up to 1GB per snapshot (configurable)
- **File Count**: Up to 10,000 files per snapshot (configurable)
- **Special Files**: System files, hidden files, and locked files are handled automatically

### How much disk space do I need?
- **Minimum**: 500MB for application and basic snapshots
- **Recommended**: 2GB or more for regular use
- **Calculation**: Each snapshot size depends on your directory contents
- **Compression**: Enabled by default, typically reduces size by 30-70%
- **Cleanup**: Automatic cleanup policies prevent unlimited growth

## Installation and Setup

### Do I need administrator rights to install?
- **Installation**: Yes, administrator rights required for initial installation
- **Daily Use**: No, runs normally under standard user account
- **Portable Version**: No administrator rights needed, extract and run
- **Global Hotkeys**: Some antivirus software may require approval

### Can I run this on Windows 7 or 8?
No, Directory Snapshot Tool requires:
- **Windows 10**: Version 1903 (Build 18362) or later
- **Windows 11**: All versions supported
- **.NET 8.0**: Automatically installed with application
- **Architecture**: 64-bit (x64) systems only

### How do I move the application to another computer?
1. **Export Settings**: File → Export → Application Settings
2. **Copy Snapshots**: Backup entire snapshot directory
3. **Install on New PC**: Use installer or portable version
4. **Import Settings**: File → Import → Application Settings
5. **Restore Snapshots**: Copy snapshot files to new location

## Usage Questions

### Why aren't my hotkeys working?
Common causes and solutions:
1. **Application Conflicts**: Check if other software uses same hotkeys
2. **Administrator Mode**: Some applications require elevated privileges
3. **Antivirus Blocking**: Add application to antivirus whitelist
4. **Invalid Combinations**: Some key combinations are reserved by Windows
5. **Focus Issues**: Ensure hotkeys are configured as "Global"

**Troubleshooting Steps**:
```
1. Open Settings → Hotkeys
2. Click "Test Hotkeys" button
3. Try different key combinations
4. Check for conflicts in Task Manager
5. Restart application as administrator
```

### How do I exclude certain files from snapshots?
Configure exclude patterns in Directory Settings:

**Common Exclude Patterns**:
```
Temporary Files:
  *.tmp, *.log, *.cache, ~*

Build Outputs:
  bin/, obj/, target/, dist/

Dependencies:
  node_modules/, packages/, .git/

Large Media:
  *.mp4, *.avi, *.iso (if over size limit)
```

**Configuration Steps**:
1. Right-click directory in main panel
2. Select "Directory Settings"
3. Go to "Include/Exclude" tab
4. Add patterns to exclude list
5. Test with "Preview" button

### Can I restore just specific files from a snapshot?
Yes, use Selective Restore:
1. Open snapshot in restore dialog
2. Click "Advanced" → "Selective Restore"
3. Browse snapshot file tree
4. Check/uncheck specific files or folders
5. Click "Restore Selected"

### What happens if I restore over a directory with unsaved changes?
The application provides multiple safety mechanisms:
1. **Change Detection**: Warns about unsaved changes before restore
2. **Automatic Backup**: Creates backup of current state (optional)
3. **Preview Mode**: Shows exactly what will be changed
4. **Rollback Capability**: Can undo restore operation if something goes wrong

## Performance and Storage

### Why is snapshot creation slow for large directories?
Several factors affect performance:
- **File Count**: Many small files take longer than few large files
- **Storage Type**: SSD is much faster than traditional hard drives
- **Antivirus**: Real-time scanning can slow file operations
- **Network Drives**: Much slower than local storage
- **System Resources**: Available RAM and CPU affect speed

**Optimization Tips**:
1. Use exclude patterns for unnecessary files
2. Enable compression to reduce I/O
3. Increase worker thread count for multi-core systems
4. Close other applications during large snapshots
5. Use local storage instead of network drives

### How can I reduce snapshot storage usage?
**Built-in Optimization**:
- **Compression**: Enabled by default (ZIP format)
- **Deduplication**: Identical files stored only once
- **Incremental Updates**: Only changes stored in newer snapshots
- **Smart Cleanup**: Automatic removal of old snapshots

**Manual Optimization**:
```
1. Review exclude patterns regularly
2. Delete unnecessary snapshots
3. Use selective restore instead of full snapshots
4. Configure aggressive cleanup policies
5. Move old snapshots to archive storage
```

### Can I store snapshots on a network drive?
**Supported**:
- Mapped network drives (Z:, Y:, etc.)
- UNC paths (\\server\share)
- Cloud storage folders (OneDrive, Dropbox, etc.)

**Performance Considerations**:
- Network storage is significantly slower
- Unreliable connections may cause corruption
- Large snapshots may timeout over slow connections
- Use local storage for primary snapshots, network for backups

## Security and Privacy

### Are my snapshots encrypted?
**Default**: No encryption (files stored as standard ZIP archives)
**Optional**: AES-256 encryption available in settings
**Configuration**:
```json
{
  "Security": {
    "EncryptSnapshots": true,
    "EncryptionAlgorithm": "AES256",
    "RequirePassword": true,
    "PasswordMethod": "Windows"
  }
}
```

### What data does the application collect?
**Local Data Only**: All snapshots and settings stored locally
**No Telemetry**: No data sent to external servers by default
**Optional Analytics**: Anonymous usage statistics (opt-in only)
**Screenshots**: Stored locally, never transmitted

**Privacy Features**:
- All processing happens locally on your computer
- No cloud accounts or online services required
- Screenshots and files never leave your machine
- Open source code available for security review

### Can I password-protect my snapshots?
Yes, multiple password protection options:

**Windows Authentication**:
- Uses your Windows login credentials
- Automatic unlock when logged in
- No additional passwords to remember

**Custom Password**:
- Set unique password for snapshots
- Required every time you access snapshots
- Can be different from Windows password

**Smart Card/Biometric**:
- Windows Hello integration
- Fingerprint or face recognition
- Available on supported hardware

## Advanced Features

### Can I automate snapshot creation?
Yes, several automation options:

**Scheduled Snapshots**:
- Hourly, daily, or weekly schedules
- Time-based triggers
- Only when changes detected
- Custom retention policies

**Event-Based Triggers**:
- Before system shutdown
- When applications start/stop
- File modification detection
- Manual API triggers

**Integration Options**:
- Command-line interface for scripts
- PowerShell module available
- REST API for advanced automation
- Git hooks integration

### How do I integrate with my development workflow?
**Git Integration**:
```bash
# Pre-commit hook
DirectorySnapshot.exe --save "Pre-commit backup"

# Before merge
DirectorySnapshot.exe --save "Before merge with feature-branch"

# After successful build
DirectorySnapshot.exe --save "Build successful - v1.2.3"
```

**IDE Integration**:
- Visual Studio extension available
- VS Code extension in development
- Command palette integration
- Build process integration

**CI/CD Integration**:
- Azure DevOps tasks
- GitHub Actions
- Jenkins plugins
- Custom PowerShell scripts

### Can I share snapshots with team members?
**Export Options**:
- Export to standard ZIP files
- Include/exclude screenshots
- Metadata preservation
- Cross-platform compatibility

**Sharing Methods**:
1. **File Sharing**: Export and share ZIP files
2. **Network Storage**: Shared snapshot directory
3. **Version Control**: Export to Git repositories
4. **Cloud Storage**: Sync snapshot directories
5. **Email**: Small snapshots as attachments

## Troubleshooting

### The application won't start
**Common Solutions**:
1. **Check .NET Runtime**: Ensure .NET 8.0 is installed
2. **Run as Administrator**: Required for global hotkeys
3. **Antivirus Software**: Add to exclusion list
4. **Corrupted Settings**: Delete settings file to reset
5. **Windows Updates**: Ensure system is up to date

**Diagnostic Steps**:
```cmd
# Check .NET installation
dotnet --version

# Validate configuration
DirectorySnapshot.exe --validate-config

# Reset to defaults
DirectorySnapshot.exe --reset-settings

# Generate diagnostic report
DirectorySnapshot.exe --diagnostic-report
```

### Restore operation failed
**Common Causes**:
- Files in use by other applications
- Insufficient disk space
- Permission denied errors
- Corrupted snapshot data
- Network connectivity issues

**Recovery Steps**:
1. Close applications using target files
2. Run application as administrator
3. Check available disk space
4. Verify snapshot integrity
5. Use selective restore for problem files

### High memory usage
**Normal Usage**: 50-200 MB depending on snapshot size
**High Usage Causes**:
- Very large files being processed
- Many simultaneous operations
- Memory leaks (restart application)
- Insufficient virtual memory

**Optimization**:
```json
{
  "Performance": {
    "MaxWorkerThreads": 2,
    "ChunkSize": 512,
    "MemoryLimit": 536870912,
    "EnableMemoryOptimization": true
  }
}
```

## Getting Help

### Where can I find more help?
- **Documentation**: Complete guides in docs/ folder
- **Video Tutorials**: Step-by-step video guides
- **Community Forum**: GitHub Discussions for questions
- **Bug Reports**: GitHub Issues for problems
- **Email Support**: support@directorysnapshoottool.com

### How do I report a bug?
1. **Reproduce the Issue**: Note exact steps to reproduce
2. **Collect Information**:
   - Windows version
   - Application version
   - Error messages
   - Log files
3. **Create Issue**: Use GitHub Issues template
4. **Provide Details**: More information helps faster resolution

### Can I request new features?
Yes! We welcome feature requests:
1. **Check Existing**: Search GitHub Issues for similar requests
2. **Create Request**: Use feature request template
3. **Explain Use Case**: Describe why this feature would be helpful
4. **Community Vote**: Other users can upvote popular requests

### Is there a community forum?
- **GitHub Discussions**: Main community forum
- **Discord Server**: Real-time chat (link in README)
- **Reddit Community**: r/DirectorySnapshotTool
- **Stack Overflow**: Tag questions with `directory-snapshot-tool`

## Version and Updates

### How do I check for updates?
**Automatic**: Application checks for updates weekly (configurable)
**Manual**: Help → Check for Updates
**Settings**: Configure update frequency and notification preferences

### Will my snapshots work with future versions?
Yes, backward compatibility is guaranteed:
- **File Format**: Stable ZIP-based format
- **Metadata**: JSON format with versioning
- **Migration**: Automatic upgrade when needed
- **Export**: Always available as fallback

### Can I use multiple versions?
**Not Recommended**: Multiple versions may conflict
**Alternative**: Use portable version for testing
**Best Practice**: Backup snapshots before upgrading

---

**Still have questions?**
Check our [User Manual](user-manual.md) or [Troubleshooting Guide](troubleshooting.md), or contact support at support@directorysnapshoottool.com