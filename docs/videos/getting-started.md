# Video Tutorial Scripts

## Getting Started Tutorial (5 minutes)

### Pre-Production Notes
- **Target Audience**: New users with basic Windows knowledge
- **Recording Software**: OBS Studio or Camtasia
- **Screen Resolution**: 1920x1080
- **Voice**: Clear, moderate pace
- **Length**: 4-5 minutes

### Script

#### Intro (30 seconds)
**[Screen: Desktop with Directory Snapshot Tool icon]**

> "Hello! Welcome to Directory Snapshot Tool. I'm going to show you how to get started with this powerful application that lets you save and restore complete directory states with just a few keystrokes. In this 5-minute tutorial, we'll cover installation, basic setup, and creating your first snapshot."

#### Installation (45 seconds)
**[Screen: Downloads folder with installer]**

> "First, let's install the application. I've downloaded the installer from the GitHub releases page. Right-click the installer and select 'Run as administrator' to ensure proper installation."

**[Screen: Installation wizard]**

> "The installation wizard will guide you through the process. Accept the license agreement, choose your installation directory, and select the optional components. I recommend keeping all options checked for the best experience."

**[Screen: Installation completing]**

> "The installer will automatically download and install the .NET 8.0 runtime if needed. Once complete, click 'Finish' to launch the application."

#### First Launch and Setup (90 seconds)
**[Screen: Welcome dialog]**

> "When you first launch Directory Snapshot Tool, you'll see this welcome screen. Click 'Get Started' to begin the setup wizard."

**[Screen: Directory selection dialog]**

> "The first step is adding a target directory. This is the folder you want to create snapshots of. I'll choose my project folder here. Click 'Browse' to select your directory, then give it a descriptive name like 'My Project'."

**[Screen: Hotkey configuration]**

> "Next, we'll configure hotkeys. These keyboard shortcuts let you create and restore snapshots from anywhere in Windows. The defaults are Ctrl+Alt+S for save and Ctrl+Alt+R for restore. You can customize these if they conflict with other applications."

**[Screen: Storage location]**

> "Choose where to store your snapshots. The default location in your AppData folder works well, but you can select a different drive if you prefer. Make sure you have sufficient space for your snapshots."

**[Screen: Screenshot settings]**

> "Configure screenshot capture. Screenshots provide visual context for each snapshot. I recommend keeping 'Primary Monitor' selected unless you specifically need to capture multiple screens."

#### Creating Your First Snapshot (75 seconds)
**[Screen: Working in target directory]**

> "Now let's create our first snapshot. I'm working in the directory we just configured. To save a snapshot, press Ctrl+Alt+S."

**[Screen: Save dialog appearing]**

> "The save dialog appears with a screenshot of your current screen. Enter a descriptive title like 'Initial project setup' and optionally add a description. You can see the preview of files that will be included."

**[Screen: Saving progress]**

> "Click 'Save Snapshot' and watch the progress. The application compresses all files and creates a snapshot with your screenshot and metadata."

**[Screen: Success notification]**

> "Success! Your first snapshot is created. The system tray icon shows a brief notification confirming the operation."

#### Viewing and Restoring Snapshots (60 seconds)
**[Screen: Main application window]**

> "To view your snapshots, double-click the system tray icon or press Ctrl+Alt+D. Here you can see all snapshots for your configured directories, sorted by date."

**[Screen: Snapshot list with thumbnails]**

> "Each snapshot shows the title, creation date, and thumbnail screenshot. Click on any snapshot to see details like file count and total size."

**[Screen: Restore dialog]**

> "To restore a snapshot, select it and click 'Restore' or press Ctrl+Alt+R. The restore dialog shows exactly what will change. I recommend keeping 'Create backup' checked for safety."

**[Screen: Restore confirmation]**

> "Click 'Restore' to proceed. The application will backup your current state, then restore all files from the selected snapshot."

#### System Tray and Quick Operations (30 seconds)
**[Screen: System tray context menu]**

> "The system tray icon provides quick access to common operations. Right-click to see options like quick save, restore most recent, and application settings."

**[Screen: Hotkey demonstration]**

> "Remember those hotkeys we configured? Press Ctrl+Shift+S for quick save - it creates a snapshot with an automatic timestamp title. Press Ctrl+Shift+R to restore the most recent snapshot instantly."

#### Wrap-up (30 seconds)
**[Screen: Settings dialog briefly, then main window]**

> "That's the basics! You can explore more features in the settings dialog, like cleanup policies, ignore patterns, and advanced options. Check out our user manual for detailed information on all features."

**[Screen: Documentation links]**

> "Thanks for watching! Links to the user manual, FAQ, and troubleshooting guide are in the description. Happy snapshotting!"

### Post-Production Checklist
- [ ] Audio levels consistent throughout
- [ ] Screen captures are crisp and readable
- [ ] Transitions are smooth
- [ ] Captions/subtitles added
- [ ] Video exported in 1080p
- [ ] Thumbnail created
- [ ] Video uploaded with proper title and description

### Video Metadata

#### Title
"Directory Snapshot Tool - Getting Started in 5 Minutes"

#### Description
```
Learn how to get started with Directory Snapshot Tool in just 5 minutes! This tutorial covers:

⏰ Timestamps:
0:00 Introduction
0:30 Installation
1:15 First Launch and Setup
2:45 Creating Your First Snapshot
4:00 Viewing and Restoring Snapshots
5:00 System Tray and Quick Operations
5:30 Wrap-up

🔗 Useful Links:
• Download: [GitHub Releases Link]
• User Manual: [Link to docs/user/user-manual.md]
• FAQ: [Link to docs/user/faq.md]
• Troubleshooting: [Link to docs/user/troubleshooting.md]

📝 What You'll Learn:
• How to install and set up the application
• Configuring directories and hotkeys
• Creating your first snapshot with screenshots
• Viewing and managing saved snapshots
• Restoring snapshots safely with backups
• Using quick operations and system tray

🎯 Perfect for:
• Developers who want to experiment safely
• Content creators managing project versions
• Anyone who needs quick directory backups
• Users who want visual context for their saves

👍 Don't forget to like and subscribe for more tutorials!

#DirectorySnapshot #WindowsTools #BackupSoftware #DeveloperTools
```

#### Tags
```
directory snapshot, backup software, windows tools, developer tools, version control, file management, system tray, hotkeys, visual backup, screenshot integration
```

---

## Advanced Features Tutorial (10 minutes)

### Script Outline

#### Introduction (30 seconds)
- Welcome back message
- What we'll cover in this advanced tutorial
- Prerequisites (basic tutorial completed)

#### Advanced Configuration (2 minutes)
- Custom ignore patterns
- Include/exclude rules
- Storage optimization settings
- Cleanup policies configuration

#### Batch Operations (1.5 minutes)
- Multiple directory management
- Batch snapshot creation
- Cleanup wizard usage
- Search and filtering

#### Power User Features (2 minutes)
- Selective file restore
- Merge mode operations
- Advanced hotkey combinations
- Custom screenshot modes

#### Automation and Integration (2 minutes)
- Scheduled snapshots
- Command-line interface
- Integration with development workflows
- PowerShell scripting examples

#### Troubleshooting and Optimization (1.5 minutes)
- Performance optimization for large directories
- Memory usage optimization
- Common issues and solutions
- Best practices

#### Advanced Security (1 minute)
- Snapshot encryption setup
- Password protection
- Secure storage configuration
- Access control

#### Wrap-up and Next Steps (30 seconds)
- Summary of advanced features
- Links to additional resources
- Community and support information

---

## Configuration Tutorial (8 minutes)

### Script Outline

#### Introduction (30 seconds)
- Focus on customization and configuration
- Target audience: users wanting to optimize their setup

#### Directory Configuration Deep Dive (2 minutes)
- Multiple directory setup
- Ignore patterns for different project types
- Size and count limitations
- Performance tuning per directory

#### Hotkey Customization (1.5 minutes)
- Advanced hotkey combinations
- Conflict resolution
- Context-specific hotkeys
- Testing and validation

#### Storage and Performance Settings (2 minutes)
- Storage location strategies
- Compression settings and trade-offs
- Memory optimization
- Network storage considerations

#### Screenshot and Visual Settings (1 minute)
- Multi-monitor configuration
- Screenshot quality settings
- Thumbnail customization
- Capture mode selection

#### Application Behavior (1.5 minutes)
- Startup behavior
- System tray configuration
- Notification settings
- Update preferences

#### Import/Export Configuration (30 seconds)
- Backing up settings
- Sharing configurations
- Migration between computers

#### Wrap-up (30 seconds)
- Configuration best practices
- Links to detailed documentation

### Production Notes for All Videos

#### Equipment Requirements
- **Microphone**: USB microphone or headset with noise cancellation
- **Screen Recording**: OBS Studio (free) or Camtasia (paid)
- **Video Editing**: DaVinci Resolve (free) or Adobe Premiere Pro
- **Audio Editing**: Audacity (free) for audio cleanup

#### Recording Settings
- **Resolution**: 1920x1080 at 30fps
- **Audio**: 48kHz, 16-bit minimum
- **Compression**: H.264 for compatibility
- **File Format**: MP4 for universal playback

#### Quality Standards
- Clear, well-lit screen capture
- Consistent audio levels throughout
- Smooth mouse movements
- Readable text size (minimum 12pt)
- Professional pace (not too fast/slow)

#### Accessibility
- Captions/subtitles for all videos
- Audio descriptions where helpful
- High contrast cursors and highlights
- Clear pronunciation and diction

#### Distribution Platforms
- YouTube (primary platform)
- GitHub repository (embedded)
- Documentation website
- Project blog/newsletter

#### Analytics and Feedback
- Track view duration and drop-off points
- Monitor comments for common questions
- Use feedback to improve future videos
- Create follow-up videos for popular topics