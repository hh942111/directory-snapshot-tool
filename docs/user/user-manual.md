# User Manual

## Table of Contents
1. [Getting Started](#getting-started)
2. [Basic Operations](#basic-operations)
3. [Advanced Features](#advanced-features)
4. [Configuration](#configuration)
5. [Tips and Best Practices](#tips-and-best-practices)
6. [Keyboard Shortcuts](#keyboard-shortcuts)

## Getting Started

### First Launch

When you first launch Directory Snapshot Tool, you'll see the Welcome Screen with setup wizard:

1. **Welcome & Introduction**
   - Overview of features and capabilities
   - Link to video tutorials

2. **Directory Configuration**
   - Add your first target directory
   - Configure snapshot storage location
   - Set up ignore patterns for files you don't want to snapshot

3. **Hotkey Setup**
   - Configure global hotkeys for quick access
   - Test hotkey combinations
   - Ensure no conflicts with other applications

### Main Interface Overview

The main window consists of:

- **Directory Panel** (Left): List of configured directories
- **Snapshot Panel** (Center): Timeline of snapshots for selected directory
- **Preview Panel** (Right): Screenshot and metadata for selected snapshot
- **Toolbar** (Top): Quick access buttons for common operations
- **Status Bar** (Bottom): Current operation status and statistics

## Basic Operations

### Adding a Target Directory

1. **Method 1: Main Interface**
   - Click "Add Directory" button in toolbar
   - Browse and select target directory
   - Configure directory-specific settings
   - Click "Add"

2. **Method 2: Drag and Drop**
   - Drag folder from Windows Explorer
   - Drop onto Directory Panel
   - Confirm settings in dialog

3. **Method 3: Right-click Context**
   - Right-click in Directory Panel
   - Select "Add Directory"
   - Browse and configure

### Creating Snapshots

#### Standard Save (Ctrl+Alt+S)
1. Navigate to or work in your target directory
2. Press `Ctrl+Alt+S` (or configured hotkey)
3. **Screenshot Capture**: Automatic screenshot taken
4. **Save Dialog Opens**:
   - **Title**: Enter descriptive title (required)
   - **Description**: Add optional detailed description
   - **Tags**: Add searchable tags (comma-separated)
   - **Screenshot Preview**: Review captured screenshot
   - **Directory Info**: View files/folders to be included
5. Click "Save Snapshot"

#### Quick Save (Ctrl+Shift+S)
1. Press `Ctrl+Shift+S` in target directory
2. **Automatic Processing**:
   - Screenshot captured automatically
   - Title generated with timestamp
   - Snapshot saved immediately
3. **Notification**: Toast notification confirms success

### Restoring Snapshots

#### Standard Restore (Ctrl+Alt+R)
1. Press `Ctrl+Alt+R` (or click Restore button)
2. **Restore Dialog Opens**:
   - **Snapshot List**: Browse available versions
   - **Preview Panel**: View screenshot and metadata
   - **File Changes**: See what will be modified
   - **Backup Option**: Choose to backup current state
3. Select desired snapshot
4. Review changes in preview
5. Click "Restore"

#### Quick Restore (Ctrl+Shift+R)
1. Press `Ctrl+Shift+R`
2. **Automatic Restore**: Latest snapshot restored immediately
3. **Backup**: Current state automatically backed up
4. **Notification**: Confirms restoration success

### Managing Snapshots

#### Viewing Snapshots
- **Timeline View**: Default chronological list
- **Grid View**: Thumbnail grid with screenshots
- **Tree View**: Organized by date/directory
- **Search**: Filter by title, description, or tags

#### Snapshot Actions
- **Rename**: Double-click title to edit
- **Add Description**: Click description area to edit
- **Add Tags**: Click tags area to add/remove
- **View Details**: Right-click → Properties
- **Export**: Right-click → Export to ZIP
- **Delete**: Right-click → Delete (with confirmation)

## Advanced Features

### Batch Operations

#### Multiple Snapshot Creation
1. Select multiple directories in Directory Panel
2. Press `Ctrl+Alt+Shift+S`
3. Configure batch settings:
   - Common title prefix
   - Description template
   - Screenshot for each directory
4. Click "Create All Snapshots"

#### Bulk Cleanup
1. Go to "Manage" → "Cleanup Wizard"
2. Configure cleanup criteria:
   - Age limit (delete older than X days)
   - Count limit (keep only latest X snapshots)
   - Size limit (delete when total exceeds X GB)
3. Preview what will be deleted
4. Confirm cleanup operation

### Smart Restore Features

#### Selective File Restore
1. Open snapshot in restore dialog
2. Click "Advanced" → "Selective Restore"
3. **File Tree**: Browse snapshot contents
4. **Check/Uncheck**: Select specific files/folders
5. **Preview Changes**: See what will be modified
6. Click "Restore Selected"

#### Merge Mode
1. In restore dialog, enable "Merge Mode"
2. **Options**:
   - Keep newer files from current directory
   - Keep older files from snapshot
   - Prompt for each conflict
3. **Preview**: Review merge conflicts
4. Resolve conflicts manually if needed

### Automated Features

#### Scheduled Snapshots
1. Go to directory settings
2. Enable "Automated Snapshots"
3. Configure schedule:
   - **Frequency**: Hourly, Daily, Weekly
   - **Time**: Specific time of day
   - **Conditions**: Only if changes detected
4. Set retention policy for auto-snapshots

#### Change Monitoring
1. Enable "Monitor Changes" for directory
2. **Real-time Monitoring**: Watches for file modifications
3. **Smart Notifications**: Alerts for significant changes
4. **Auto-snapshot Triggers**: Create snapshots on major changes

### Version Control Integration

#### Git-like Features
- **Commit-style Messages**: Structured snapshot descriptions
- **Branch Simulation**: Multiple snapshot chains
- **Diff Viewer**: Compare between snapshots
- **Merge Conflicts**: Handle overlapping changes

#### Export to Version Control
1. Select snapshot
2. Click "Export" → "Git Repository"
3. Creates Git repo with snapshot as initial commit
4. Includes snapshot metadata in commit message

## Configuration

### Application Settings

#### General Settings
```
Appearance:
  - Theme: Light, Dark, Auto
  - Language: English, Chinese, Spanish, etc.
  - Font Size: Small, Medium, Large
  - Animations: Enabled/Disabled

Behavior:
  - Start with Windows: Yes/No
  - Minimize to System Tray: Yes/No
  - Show Notifications: Yes/No
  - Confirm Deletions: Yes/No
```

#### Hotkey Configuration
```
Core Operations:
  - Save Snapshot: Ctrl+Alt+S
  - Quick Save: Ctrl+Shift+S
  - Restore Snapshot: Ctrl+Alt+R
  - Quick Restore: Ctrl+Shift+R

Window Management:
  - Show Main Window: Ctrl+Alt+D
  - Hide to Tray: Ctrl+Alt+H
  - Exit Application: Ctrl+Alt+X

Advanced:
  - Batch Snapshot: Ctrl+Alt+Shift+S
  - Cleanup Wizard: Ctrl+Alt+C
  - Settings Dialog: Ctrl+,
```

### Directory-Specific Settings

#### Include/Exclude Patterns
```
Include Patterns (whitelist):
  - *.cs, *.xaml, *.json  (source code files)
  - *.txt, *.md           (documentation)
  - *.config, *.settings  (configuration)

Exclude Patterns (blacklist):
  - *.tmp, *.log          (temporary files)
  - bin/, obj/            (build outputs)
  - node_modules/         (dependencies)
  - .git/, .svn/          (version control)
```

#### Size Limits
```
Per-File Limits:
  - Max File Size: 100 MB
  - Skip Binary Files: Yes/No
  - Compress Large Files: Yes/No

Per-Directory Limits:
  - Max Total Size: 1 GB
  - Max File Count: 10,000
  - Max Depth: 20 levels
```

### Storage Configuration

#### Storage Locations
```
Primary Storage:
  - Base Path: %AppData%\DirectorySnapshotTool\Snapshots
  - Compression: Enabled (ZIP format)
  - Encryption: Optional (AES-256)

Backup Storage:
  - Enable Backup: Yes/No
  - Backup Path: Different drive recommended
  - Sync Frequency: Real-time, Daily, Weekly
```

#### Cleanup Policies
```
Automatic Cleanup:
  - Enable: Yes/No
  - Max Snapshots per Directory: 100
  - Max Age: 365 days
  - Max Total Size: 20 GB
  - Cleanup Frequency: Daily

Manual Cleanup:
  - Prompt before cleanup: Yes/No
  - Show cleanup preview: Yes/No
  - Backup before cleanup: Yes/No
```

## Tips and Best Practices

### Performance Optimization

#### For Large Directories
1. **Use Exclude Patterns**: Skip unnecessary files
2. **Enable Compression**: Reduces storage usage
3. **Limit File Count**: Use max file count limits
4. **Regular Cleanup**: Don't let snapshots accumulate

#### For Frequent Operations
1. **Use Quick Save**: Faster than standard save
2. **Batch Operations**: Process multiple directories at once
3. **Monitor Mode**: Automatic snapshots reduce manual work
4. **Preload Screenshots**: Enable in performance settings

### Organization Strategies

#### Naming Conventions
```
Good Examples:
  - "Feature-X-Implementation-Complete"
  - "Config-Update-Database-Settings"
  - "Backup-Before-Major-Refactor"
  - "Working-Version-2024-01-15"

Poor Examples:
  - "test"
  - "backup"
  - "temp"
  - "asdf"
```

#### Tagging Strategy
```
Suggested Tags:
  - Feature: feature-auth, feature-ui, feature-api
  - Phase: development, testing, production
  - Quality: stable, experimental, broken
  - Purpose: backup, milestone, release
```

### Workflow Integration

#### Development Workflow
1. **Before Major Changes**: Create "stable" snapshot
2. **During Development**: Use quick save frequently
3. **After Features**: Create "milestone" snapshots
4. **Before Deployment**: Create "release" snapshots

#### Content Creation Workflow
1. **Project Start**: Create initial snapshot
2. **Version Iterations**: Save major revisions
3. **Client Reviews**: Snapshot before changes
4. **Final Delivery**: Create "final" snapshot

## Keyboard Shortcuts

### Global Shortcuts (Work Anywhere)
| Shortcut | Action | Description |
|----------|--------|-------------|
| `Ctrl+Alt+S` | Save Snapshot | Open save dialog with screenshot |
| `Ctrl+Shift+S` | Quick Save | Auto-save with timestamp |
| `Ctrl+Alt+R` | Restore Snapshot | Open restore dialog |
| `Ctrl+Shift+R` | Quick Restore | Restore latest snapshot |
| `Ctrl+Alt+D` | Show Main Window | Bring app to foreground |

### Application Shortcuts
| Shortcut | Action | Description |
|----------|--------|-------------|
| `Ctrl+N` | New Directory | Add target directory |
| `Ctrl+O` | Open Snapshot | Browse and open snapshot |
| `Ctrl+S` | Save Settings | Save current configuration |
| `Ctrl+R` | Refresh | Reload snapshot list |
| `Ctrl+F` | Find | Search snapshots |
| `Ctrl+,` | Settings | Open settings dialog |
| `F5` | Refresh | Reload current view |
| `F11` | Full Screen | Toggle full screen mode |
| `Esc` | Cancel | Cancel current operation |

### Navigation Shortcuts
| Shortcut | Action | Description |
|----------|--------|-------------|
| `Tab` | Next Panel | Move focus to next panel |
| `Shift+Tab` | Previous Panel | Move focus to previous panel |
| `Arrow Keys` | Navigate List | Move selection in lists |
| `Enter` | Activate | Activate selected item |
| `Space` | Preview | Toggle preview panel |
| `Delete` | Delete | Delete selected snapshot |

### Advanced Shortcuts
| Shortcut | Action | Description |
|----------|--------|-------------|
| `Ctrl+Alt+Shift+S` | Batch Snapshot | Create snapshots for all directories |
| `Ctrl+Alt+C` | Cleanup Wizard | Open cleanup dialog |
| `Ctrl+Alt+E` | Export | Export selected snapshot |
| `Ctrl+Alt+I` | Import | Import snapshot |
| `Ctrl+Alt+P` | Properties | Show snapshot properties |

## Troubleshooting Quick Reference

### Common Issues
- **Hotkeys not working**: Check for conflicts, run as admin
- **Large snapshots slow**: Use exclude patterns, enable compression
- **Restore fails**: Check file permissions, close applications using files
- **High memory usage**: Reduce worker threads, limit file count

### Support Resources
- See [Troubleshooting Guide](troubleshooting.md) for detailed solutions
- Check [FAQ](faq.md) for common questions
- Visit [GitHub Issues](../../issues) for bug reports
- Join [Community Discussions](../../discussions) for help

## What's Next?

- Explore [Advanced Configuration](../technical/advanced-configuration.md)
- Learn about [Performance Tuning](../technical/performance.md)
- Check out [Video Tutorials](../videos/getting-started.md)
- Read [Best Practices Guide](best-practices.md)