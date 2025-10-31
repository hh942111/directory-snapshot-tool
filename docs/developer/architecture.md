# Architecture Design Document

## Table of Contents
1. [System Overview](#system-overview)
2. [Architectural Principles](#architectural-principles)
3. [System Architecture](#system-architecture)
4. [Component Design](#component-design)
5. [Data Flow](#data-flow)
6. [Technology Stack](#technology-stack)
7. [Design Patterns](#design-patterns)
8. [Security Architecture](#security-architecture)
9. [Performance Considerations](#performance-considerations)
10. [Deployment Architecture](#deployment-architecture)

## System Overview

Directory Snapshot Tool is a Windows desktop application built using Clean Architecture principles with a layered approach. The system provides directory snapshot management with visual context through screenshot integration and global hotkey accessibility.

### High-Level Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                    Presentation Layer                       │
├─────────────────────────────────────────────────────────────┤
│                    Application Layer                        │
├─────────────────────────────────────────────────────────────┤
│                      Core Domain                            │
├─────────────────────────────────────────────────────────────┤
│                 Infrastructure Layer                        │
└─────────────────────────────────────────────────────────────┘
```

### Core Capabilities
- **Snapshot Management**: Create, restore, and manage directory snapshots
- **Global Hotkeys**: System-wide keyboard shortcuts for instant access
- **Screenshot Integration**: Visual context for each snapshot
- **Configuration Management**: Flexible application and directory settings
- **Performance Monitoring**: Resource usage tracking and optimization
- **System Tray Integration**: Unobtrusive background operation

## Architectural Principles

### 1. Clean Architecture
- **Dependency Inversion**: High-level modules don't depend on low-level modules
- **Separation of Concerns**: Each layer has distinct responsibilities
- **Independence**: Core business logic independent of frameworks and UI

### 2. SOLID Principles
- **Single Responsibility**: Each class has one reason to change
- **Open/Closed**: Open for extension, closed for modification
- **Liskov Substitution**: Derived classes must be substitutable for base classes
- **Interface Segregation**: Clients shouldn't depend on interfaces they don't use
- **Dependency Inversion**: Depend on abstractions, not concretions

### 3. Domain-Driven Design
- **Ubiquitous Language**: Shared vocabulary between developers and domain experts
- **Bounded Contexts**: Clear boundaries between different parts of the system
- **Aggregate Roots**: Consistent entry points for domain operations

### 4. CQRS (Command Query Responsibility Segregation)
- **Command Side**: Operations that modify state
- **Query Side**: Operations that read state
- **Event Sourcing**: Track state changes as events

## System Architecture

### Layer Breakdown

#### 1. Presentation Layer
```
DirectorySnapshot.Desktop/       # WPF Desktop Application
DirectorySnapshot.UI/           # Shared UI Components
DirectorySnapshot.App/          # Console Application Interface
```

**Responsibilities:**
- User interface rendering
- User input handling
- View model binding
- Command dispatching
- Event handling

**Key Components:**
- `MainWindow` - Primary application window
- `SnapshotListView` - Snapshot management interface
- `SettingsDialog` - Configuration interface
- `TrayIcon` - System tray integration
- `HotkeyHandler` - Global hotkey processing

#### 2. Application Layer
```
Services/
├── SnapshotOrchestrationService    # Coordinates snapshot operations
├── HotkeyManagementService         # Manages global hotkeys
├── ScreenshotOrchestrationService  # Coordinates screenshot capture
└── ConfigurationOrchestrationService # Manages application configuration
```

**Responsibilities:**
- Use case orchestration
- Transaction management
- Cross-cutting concerns
- Event coordination
- Business rule enforcement

#### 3. Core Domain Layer
```
DirectorySnapshot.Core/
├── Interfaces/                 # Service contracts
├── Models/                     # Domain entities
├── Services/                   # Domain services
├── Enums/                      # Domain enumerations
└── Exceptions/                 # Domain exceptions
```

**Responsibilities:**
- Core business logic
- Domain entity definitions
- Business rule validation
- Domain event definitions
- Service contracts

**Key Entities:**
- `Snapshot` - Core snapshot entity
- `DirectoryConfiguration` - Directory settings
- `SnapshotMetadata` - Snapshot information
- `ConfigurationSettings` - Application settings

#### 4. Infrastructure Layer
```
DirectorySnapshot.Infrastructure/
├── Services/                   # Service implementations
├── Repositories/               # Data access
├── FileSystem/                 # File operations
├── Windows/                    # Windows API integration
└── Persistence/                # Data persistence
```

**Responsibilities:**
- External system integration
- Data persistence
- File system operations
- Windows API calls
- Third-party service integration

### Cross-Cutting Concerns

#### Logging
```
Serilog Configuration:
├── Console Sink (Development)
├── File Sink (Production)
├── Windows Event Log (System Events)
└── Structured Logging (JSON Format)
```

#### Configuration
```
Configuration Sources:
├── appsettings.json (Default)
├── appsettings.{Environment}.json (Environment-specific)
├── User Settings (Per-user overrides)
└── Command Line Arguments (Runtime overrides)
```

#### Dependency Injection
```
Microsoft.Extensions.DependencyInjection:
├── Service Registration
├── Lifetime Management
├── Configuration Binding
└── Factory Patterns
```

## Component Design

### Core Components

#### 1. Snapshot Service Architecture

```
ISnapshotService
├── CreateSnapshotAsync()
├── RestoreSnapshotAsync()
├── GetSnapshotsAsync()
├── SearchSnapshotsAsync()
└── DeleteSnapshotAsync()

Implementation:
SnapshotService
├── IFileOperationsService      # File system operations
├── IDirectoryConfigService     # Directory configuration
├── IScreenshotService          # Screenshot integration
└── IPerformanceMonitoringService # Performance tracking
```

#### 2. Hotkey Service Architecture

```
IHotkeyService
├── RegisterHotkeyAsync()
├── UnregisterHotkeyAsync()
├── IsHotkeyAvailableAsync()
└── ValidateHotkeyAsync()

Windows Integration:
├── RegisterHotKey() Win32 API
├── UnregisterHotKey() Win32 API
├── WM_HOTKEY Message Handling
└── Conflict Detection
```

#### 3. Screenshot Service Architecture

```
IScreenshotService
├── CaptureScreenshotAsync()
├── CreateThumbnailAsync()
├── GetMonitorInfoAsync()
└── SaveScreenshotAsync()

Capture Modes:
├── Primary Monitor
├── Active Window
├── Full Desktop
└── All Monitors
```

#### 4. Configuration Service Architecture

```
IApplicationConfigService
├── LoadConfigurationAsync()
├── SaveConfigurationAsync()
├── ValidateConfigurationAsync()
└── WatchConfigurationChanges()

Configuration Hierarchy:
├── Default Settings
├── System Settings
├── User Settings
└── Runtime Overrides
```

### Data Models

#### Core Entities

```csharp
public class Snapshot
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DirectoryConfiguration Directory { get; set; }
    public SnapshotMetadata Metadata { get; set; }
    public string? ScreenshotPath { get; set; }
    public ICollection<string> Tags { get; set; }
}

public class DirectoryConfiguration
{
    public Guid Id { get; set; }
    public string Path { get; set; }
    public string Name { get; set; }
    public ICollection<string> IncludePatterns { get; set; }
    public ICollection<string> ExcludePatterns { get; set; }
    public bool IsEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime LastSnapshotAt { get; set; }
}

public class SnapshotMetadata
{
    public int FileCount { get; set; }
    public long TotalSize { get; set; }
    public long CompressedSize { get; set; }
    public TimeSpan CreationDuration { get; set; }
    public string CompressionAlgorithm { get; set; }
    public IDictionary<string, object> ExtendedProperties { get; set; }
}
```

## Data Flow

### Snapshot Creation Flow

```
User Input
    ↓
Hotkey Service → Screenshot Service
    ↓                    ↓
Application Layer ← Screenshot Result
    ↓
Snapshot Service
    ↓
File Operations Service
    ↓
Infrastructure Layer
    ↓
File System + Compression
    ↓
Snapshot Repository
    ↓
Database/JSON Storage
```

### Snapshot Restoration Flow

```
User Selection
    ↓
Application Layer
    ↓
Snapshot Service
    ↓
Validation Service
    ↓
Backup Service (Optional)
    ↓
File Operations Service
    ↓
Progress Reporting
    ↓
Infrastructure Layer
    ↓
File System Operations
    ↓
Completion Notification
```

### Configuration Flow

```
Application Startup
    ↓
Configuration Service
    ↓
Configuration Sources
    ├── Default Settings
    ├── User Settings
    ├── Environment Settings
    └── Command Line Args
    ↓
Configuration Validation
    ↓
Service Registration
    ↓
Application Ready
```

## Technology Stack

### Core Technologies
- **.NET 8.0** - Runtime platform
- **C# 12.0** - Programming language
- **WPF** - Desktop UI framework
- **MVVM Pattern** - UI architecture pattern

### UI and UX
- **WPF** - Windows Presentation Foundation
- **CommunityToolkit.Mvvm** - MVVM helpers
- **Material Design** - UI design system
- **System.Drawing** - Graphics and imaging

### Data and Storage
- **System.Text.Json** - JSON serialization
- **SQLite** - Local database (optional)
- **ZIP Compression** - Snapshot storage
- **File System** - Primary storage

### System Integration
- **Win32 API** - Windows system integration
- **Windows.Graphics.Capture** - Screenshot capture
- **System.IO** - File operations
- **Microsoft.Extensions.Hosting** - Service hosting

### Development Tools
- **Serilog** - Structured logging
- **Microsoft.Extensions.DependencyInjection** - IoC container
- **Microsoft.Extensions.Configuration** - Configuration management
- **StyleCop.Analyzers** - Code style analysis

### Testing
- **xUnit** - Unit testing framework
- **Moq** - Mocking framework
- **FluentAssertions** - Assertion library
- **Microsoft.Extensions.Hosting.Testing** - Host testing

## Design Patterns

### 1. Repository Pattern
```csharp
public interface ISnapshotRepository
{
    Task<Snapshot?> GetByIdAsync(Guid id);
    Task<IEnumerable<Snapshot>> GetByDirectoryAsync(Guid directoryId);
    Task<Snapshot> AddAsync(Snapshot snapshot);
    Task UpdateAsync(Snapshot snapshot);
    Task DeleteAsync(Guid id);
}
```

### 2. Factory Pattern
```csharp
public interface ISnapshotFactory
{
    Snapshot CreateSnapshot(DirectoryConfiguration directory, string title);
    Snapshot CreateQuickSnapshot(DirectoryConfiguration directory);
}
```

### 3. Strategy Pattern
```csharp
public interface ICompressionStrategy
{
    Task<string> CompressAsync(string sourceDirectory, string targetFile);
    Task ExtractAsync(string sourceFile, string targetDirectory);
}

// Implementations: ZipCompressionStrategy, TarCompressionStrategy
```

### 4. Observer Pattern
```csharp
public interface IFileSystemWatcher
{
    event EventHandler<FileChangedEventArgs> FileChanged;
    void StartWatching(string directory);
    void StopWatching();
}
```

### 5. Command Pattern
```csharp
public interface ICommand
{
    Task ExecuteAsync();
    Task UndoAsync();
    bool CanExecute();
}

// Implementations: CreateSnapshotCommand, RestoreSnapshotCommand
```

### 6. Chain of Responsibility
```csharp
public abstract class ValidationHandler
{
    protected ValidationHandler? NextHandler;

    public abstract ValidationResult Handle(ValidationRequest request);
    public ValidationHandler SetNext(ValidationHandler handler);
}

// Chain: ConfigValidation → PathValidation → PermissionValidation
```

## Security Architecture

### 1. Data Protection
- **Encryption at Rest**: Optional AES-256 encryption for snapshots
- **Secure Storage**: Windows Credential Manager integration
- **File Permissions**: Proper ACL management
- **Sensitive Data**: Secure handling of configuration data

### 2. Access Control
- **User Context**: Runs under user account permissions
- **Elevation**: Prompts for admin rights when needed
- **File Access**: Respects Windows file security
- **Resource Limits**: Memory and disk usage constraints

### 3. Input Validation
- **Path Validation**: Prevents directory traversal attacks
- **Configuration Validation**: JSON schema validation
- **User Input Sanitization**: Prevents injection attacks
- **File Type Validation**: Validates file extensions and content

### 4. Network Security
- **No Network Dependency**: Fully offline operation
- **Optional Cloud Sync**: Secure upload protocols (future)
- **Update Mechanism**: Signed update packages
- **Certificate Validation**: Validates code signatures

## Performance Considerations

### 1. Memory Management
- **Streaming Operations**: Large file processing without loading into memory
- **Disposal Patterns**: Proper resource cleanup
- **Weak References**: Prevents memory leaks in event handling
- **Garbage Collection**: Optimized object lifetime management

### 2. I/O Optimization
- **Async Operations**: Non-blocking file operations
- **Parallel Processing**: Multi-threaded file operations
- **Buffer Management**: Optimal buffer sizes for file operations
- **Progress Reporting**: Efficient progress update mechanisms

### 3. CPU Optimization
- **Compression**: Hardware-accelerated compression when available
- **Thumbnail Generation**: Optimized image processing
- **Background Tasks**: CPU-intensive operations on background threads
- **Caching**: Intelligent caching of frequently accessed data

### 4. Storage Optimization
- **Compression**: Reduces storage footprint
- **Deduplication**: Avoids storing duplicate files
- **Cleanup Policies**: Automatic removal of old snapshots
- **Incremental Backups**: Store only changes when possible

## Deployment Architecture

### Desktop Application Deployment

#### 1. Installation Packages
```
Distribution Formats:
├── MSI Installer (Windows Installer)
├── MSIX Package (Microsoft Store)
├── Portable ZIP (No installation required)
└── Self-contained EXE (Single file deployment)
```

#### 2. Dependency Management
```
.NET 8.0 Runtime:
├── Bundled with installer
├── Download on demand
├── Framework-dependent deployment
└── Self-contained deployment
```

#### 3. Configuration Deployment
```
Configuration Locations:
├── %ProgramFiles%\DirectorySnapshotTool\ (Application)
├── %AppData%\DirectorySnapshotTool\ (User settings)
├── %LocalAppData%\DirectorySnapshotTool\ (Cache)
└── Registry (Windows integration)
```

### Update Mechanism
```
Update Process:
├── Version Check Service
├── Delta Updates (when possible)
├── Full Package Updates
├── Rollback Capability
└── Silent Updates (configurable)
```

## Extension Points

### 1. Plugin Architecture
```csharp
public interface ISnapshotPlugin
{
    string Name { get; }
    Version Version { get; }
    Task<bool> CanHandleAsync(SnapshotContext context);
    Task ProcessAsync(SnapshotContext context);
}
```

### 2. Custom Compression
```csharp
public interface ICompressionProvider
{
    string Name { get; }
    string FileExtension { get; }
    Task<CompressionResult> CompressAsync(CompressionRequest request);
    Task<ExtractionResult> ExtractAsync(ExtractionRequest request);
}
```

### 3. Storage Providers
```csharp
public interface IStorageProvider
{
    string Name { get; }
    Task<bool> IsAvailableAsync();
    Task<StorageResult> StoreAsync(StorageRequest request);
    Task<RetrievalResult> RetrieveAsync(RetrievalRequest request);
}
```

## Future Architecture Considerations

### 1. Cloud Integration
- **Cloud Storage**: OneDrive, Google Drive, Dropbox integration
- **Synchronization**: Multi-device snapshot synchronization
- **Backup Services**: Automatic cloud backup of critical snapshots
- **Collaboration**: Shared snapshots between team members

### 2. Advanced Features
- **AI Integration**: Smart snapshot recommendations
- **Machine Learning**: Predictive snapshot creation
- **Version Control**: Git-like branching and merging
- **Database Integration**: Track database schema changes

### 3. Cross-Platform Support
- **Linux Support**: .NET 8.0 cross-platform capabilities
- **macOS Support**: Native macOS application
- **Web Interface**: Browser-based snapshot management
- **Mobile Apps**: Companion mobile applications

### 4. Enterprise Features
- **Central Management**: Enterprise policy management
- **Audit Logging**: Compliance and audit trails
- **Role-Based Access**: User and group permissions
- **Integration APIs**: Third-party tool integration

## Conclusion

The Directory Snapshot Tool architecture is designed for scalability, maintainability, and extensibility. The clean architecture approach ensures that the core business logic remains independent of external frameworks and infrastructure concerns, making the system resilient to change and easy to test.

The modular design allows for incremental feature development and provides clear extension points for future enhancements. The performance-conscious implementation ensures smooth operation even with large directories and frequent snapshot operations.

For detailed implementation guidance, see:
- [Development Setup Guide](development-setup.md)
- [Contributing Guide](contributing.md)
- [API Documentation](../api/index.html)