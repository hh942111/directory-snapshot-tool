# Quickstart Guide: Windows Directory Snapshot Tool

## Prerequisites
- Windows 10 or later
- .NET 8 Runtime installed
- Administrator privileges (for global hotkey registration)

## Installation & Setup

### 1. Download and Install
```bash
# Download from releases or build from source
git clone [repository-url]
cd DirectorySnapshotTool
dotnet build --configuration Release
```

### 2. First Launch
1. Run `DirectorySnapshot.App.exe`
2. Grant permissions when prompted for:
   - File system access
   - Global hotkey registration
   - Screenshot capture

### 3. Configure First Directory
1. Click "Add Directory" in main window
2. Enter directory name: "My Project"
3. Browse and select: `C:\Projects\MyApp`
4. Set ignore patterns: `bin\*, obj\*, *.tmp, .git\*`
5. Click "Save Configuration"

## Basic Usage Scenarios

### Scenario 1: Save Current State Before Major Changes
**User Story**: Before refactoring code, save current working state

1. **Setup**: Configure project directory (done above)
2. **Save**: Press `Ctrl+Alt+S` (default save hotkey)
3. **Dialog appears**:
   - Screenshot automatically captured and displayed
   - Enter title: "Before refactoring authentication"
   - Enter description: "Working auth system before restructuring"
   - Click "Save Snapshot"
4. **Verify**: Notification shows "Snapshot saved successfully"

**Expected Result**:
- New snapshot appears in main window list
- Screenshot thumbnail visible
- All project files (except ignored patterns) copied to snapshot storage

### Scenario 2: Quick Save During Development
**User Story**: Quickly save work in progress without interruption

1. **Action**: Press `Ctrl+Alt+Shift+S` (quick save hotkey)
2. **Automatic Processing**:
   - Screenshot captured silently
   - Title generated: "Quick Save 2025-09-28 14:30:15"
   - Description: "Auto-generated snapshot"
   - Snapshot saved immediately
3. **Notification**: Brief popup "Quick snapshot saved"

**Expected Result**:
- Snapshot created with minimal interruption
- Auto-generated title includes timestamp
- Available for restore like manual snapshots

### Scenario 3: Restore to Previous State
**User Story**: Something went wrong, need to rollback to previous version

1. **Trigger**: Press `Ctrl+Alt+R` (restore hotkey)
2. **Selection Dialog**:
   - List shows all snapshots (newest first)
   - Click on "Before refactoring authentication"
   - Preview shows screenshot and details
   - Check "Create backup before restore" (recommended)
3. **Confirm**: Click "Restore Snapshot"
4. **Progress**: File copy progress bar displayed
5. **Complete**: "Restore completed successfully" notification

**Expected Result**:
- Target directory contents replaced with snapshot
- Current state backed up before restore (if selected)
- All files match the saved snapshot state

### Scenario 4: Quick Restore Latest Version
**User Story**: Need to quickly revert to most recent snapshot

1. **Action**: Press `Ctrl+Alt+Shift+R` (quick restore hotkey)
2. **Automatic Processing**:
   - Most recent snapshot automatically selected
   - Optional: Creates backup of current state
   - Restore begins immediately
3. **Progress**: Minimal progress indication
4. **Complete**: Brief success notification

**Expected Result**:
- Directory restored to most recent snapshot
- No user interaction required
- Fastest restoration method

### Scenario 5: Browse and Manage Snapshots
**User Story**: Clean up old snapshots or find specific version

1. **Open Main Window**: Click system tray icon → "Open Main Window"
2. **Browse Snapshots**:
   - Select directory from dropdown
   - View snapshot list with thumbnails
   - Hover over titles to see descriptions
3. **Search**: Type "refactoring" in search box
4. **Manage**:
   - Right-click snapshot → "Delete"
   - Select multiple → "Delete Selected"
   - Click "Cleanup" → configure auto-cleanup rules

**Expected Result**:
- Easy navigation through snapshot history
- Search finds relevant snapshots
- Storage management prevents disk overflow

## Validation Checklist

### ✅ Basic Functionality
- [ ] Application launches without errors
- [ ] Directory configuration saves successfully
- [ ] Save hotkey captures screenshot and creates snapshot
- [ ] Restore hotkey shows selection dialog and restores files
- [ ] Quick save/restore work without dialogs
- [ ] System tray integration functional

### ✅ File Operations
- [ ] All files copied correctly to snapshot storage
- [ ] Ignore patterns exclude specified files/folders
- [ ] Large directories (>1000 files) process without errors
- [ ] Progress indicators show during long operations
- [ ] File permissions preserved during restore

### ✅ UI Responsiveness
- [ ] Main window loads in <2 seconds
- [ ] Save dialog appears in <200ms after hotkey
- [ ] Restore dialog responds immediately to selection
- [ ] Progress bars update smoothly during operations
- [ ] No UI freezing during file operations

### ✅ Error Handling
- [ ] Graceful handling of insufficient disk space
- [ ] Clear error messages for permission issues
- [ ] Recovery from interrupted operations
- [ ] Validation of invalid directory paths
- [ ] Proper cleanup of temporary files

### ✅ Data Integrity
- [ ] Snapshot metadata accurately reflects contents
- [ ] Screenshots match actual screen at capture time
- [ ] Restored files identical to original snapshots
- [ ] JSON configuration files remain valid
- [ ] No data corruption after application restart

## Performance Benchmarks

### File Operation Targets
- **Small directories** (<100 files): Complete save/restore in <10 seconds
- **Medium directories** (100-1000 files): Complete in <60 seconds
- **Large directories** (1000-10000 files): Complete in <300 seconds with progress
- **Very large directories** (>10000 files): Graceful handling with accurate progress

### UI Response Targets
- **Hotkey response**: Dialog appears in <200ms
- **Search response**: Results appear in <500ms
- **Thumbnail loading**: Display in <100ms per thumbnail
- **Application startup**: Main window ready in <3 seconds

### Resource Usage Targets
- **Memory usage**: <500MB during normal operation
- **Disk space**: Efficient storage with cleanup policies
- **CPU usage**: <25% during file operations on modern hardware

## Troubleshooting

### Common Issues
1. **Hotkeys not working**: Check administrator privileges
2. **Screenshots appear black**: Verify screen capture permissions
3. **Large files taking too long**: Check disk speed and available space
4. **Permission errors**: Run as administrator or check folder permissions
5. **Application crashes**: Check logs in `%AppData%\DirectorySnapshot\logs\`

### Recovery Procedures
1. **Corrupted snapshots**: Delete metadata.json and recreate
2. **Lost configuration**: Restore from `config.json` backup
3. **Partial restore**: Use file backup created before restore
4. **Disk full**: Run cleanup to remove old snapshots
5. **Hotkey conflicts**: Reconfigure in Settings → Hotkeys

This quickstart guide validates that all core user scenarios work correctly and provides clear success criteria for each feature.