# Research Document: Windows Directory Snapshot Tool

## Technology Stack Research

### UI Framework Decision
**Decision**: WPF (Windows Presentation Foundation)
**Rationale**:
- Mature, stable framework with extensive documentation
- Better suited for complex UI layouts with multiple dialogs
- Excellent data binding and MVVM support
- More community resources and examples for desktop applications
**Alternatives considered**:
- WinUI 3: Newer but less mature, fewer resources
- Windows Forms: Too limited for modern UI requirements

### Screenshot Capture Technology
**Decision**: Windows.Graphics.Capture API + Win32 GDI fallback
**Rationale**:
- Windows.Graphics.Capture provides modern, efficient screen capture on Windows 10+
- Win32 GDI fallback ensures compatibility with older Windows versions
- Supports both full screen and window-specific capture
**Alternatives considered**:
- Pure Win32 GDI: Works but less efficient
- Third-party libraries: Unnecessary dependency

### Global Hotkey Implementation
**Decision**: Win32 RegisterHotKey API with WPF integration
**Rationale**:
- Native Windows solution, most reliable
- No additional dependencies required
- Well-documented integration patterns with WPF
**Alternatives considered**:
- Low-level keyboard hooks: More complex, potential security issues
- Third-party hotkey libraries: Unnecessary dependency

### File Operations Strategy
**Decision**: System.IO with async/await + CopyFileEx for progress
**Rationale**:
- Native .NET file operations for reliability
- CopyFileEx provides progress callbacks for large file operations
- Async operations prevent UI blocking
**Alternatives considered**:
- Robocopy process: External dependency, harder to control
- Third-party file copy libraries: Unnecessary complexity

### Metadata Storage Format
**Decision**: JSON files with System.Text.Json
**Rationale**:
- Human-readable format for debugging
- Built-in .NET serialization support
- Easy to extend with new metadata fields
**Alternatives considered**:
- SQLite: Overkill for single-user application
- Binary format: Less debuggable, harder to extend

### Testing Strategy
**Decision**: MSTest + Moq for unit testing, manual testing for UI
**Rationale**:
- MSTest is built into Visual Studio, no additional setup
- Moq provides clean mocking capabilities
- UI testing automation is complex for this type of application
**Alternatives considered**:
- xUnit: Similar capabilities, MSTest is more integrated
- Full UI automation: Too complex for the scope

## Architecture Patterns

### MVVM Pattern Implementation
**Decision**: Use MVVM pattern with INotifyPropertyChanged
**Rationale**:
- Standard pattern for WPF applications
- Enables clean separation of concerns
- Facilitates unit testing of view logic
**Implementation**: Use CommunityToolkit.Mvvm for base classes

### Dependency Injection
**Decision**: Microsoft.Extensions.DependencyInjection
**Rationale**:
- Built-in .NET dependency injection container
- Lightweight and sufficient for application needs
- No external dependencies

### Error Handling Strategy
**Decision**: Global exception handling + logging with Serilog
**Rationale**:
- Centralized error handling prevents crashes
- Serilog provides structured logging
- File-based logging for troubleshooting

## Performance Considerations

### Large Directory Handling
**Strategy**:
- Asynchronous file enumeration with cancellation tokens
- Progress reporting every 100 files to maintain UI responsiveness
- Memory-efficient file processing (avoid loading all file info at once)

### Concurrent Operations
**Strategy**:
- Single background operation at a time to avoid conflicts
- Queue system for multiple user requests
- Proper cancellation support

### Memory Management
**Strategy**:
- Dispose of large objects (screenshots, file streams) promptly
- Use WeakEventManager for UI event subscriptions
- Monitor memory usage in large directory scenarios