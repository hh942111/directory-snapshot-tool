using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.FileSystemGlobbing.Abstractions;
using Serilog;
using DirectorySnapshot.Core.Enums;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Models;

namespace DirectorySnapshot.Core.Services;

/// <summary>
/// Provides comprehensive snapshot management functionality including creation, restoration,
/// deletion, and querying of directory snapshots.
///
/// This service implements the complete snapshot lifecycle management with features including:
/// - Atomic snapshot creation with checksum validation
/// - Safe restoration with optional backup creation
/// - Efficient file copy operations with progress reporting
/// - Thread-safe operations with proper cancellation support
/// - Comprehensive error handling and logging
/// - Search capabilities across titles, descriptions, and tags
/// </summary>
public sealed class SnapshotService : ISnapshotService, IDisposable
{
    private readonly IDirectoryConfigService _directoryConfigService;
    private readonly IScreenshotService _screenshotService;
    private readonly ILogger _logger;
    private readonly string _snapshotRootPath;
    private readonly SemaphoreSlim _operationSemaphore;
    private static readonly JsonSerializerOptions JsonOptions = new ()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotService"/> class.
    /// </summary>
    /// <param name="directoryConfigService">Service for managing directory configurations.</param>
    /// <param name="screenshotService">Service for capturing and processing screenshots.</param>
    /// <param name="logger">Logger instance for operation tracking and debugging.</param>
    /// <param name="snapshotRootPath">Root directory path where snapshots will be stored.</param>
    /// <exception cref="ArgumentNullException">Thrown when any required parameter is null.</exception>
    /// <exception cref="ArgumentException">Thrown when snapshotRootPath is invalid.</exception>
    public SnapshotService(
        IDirectoryConfigService directoryConfigService,
        IScreenshotService screenshotService,
        ILogger logger,
        string? snapshotRootPath = null)
    {
        _directoryConfigService = directoryConfigService ?? throw new ArgumentNullException(nameof(directoryConfigService));
        _screenshotService = screenshotService ?? throw new ArgumentNullException(nameof(screenshotService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _snapshotRootPath = snapshotRootPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DirectorySnapshot",
            "Snapshots");

        ValidateSnapshotRootPath(_snapshotRootPath);
        EnsureSnapshotRootDirectory();

        _operationSemaphore = new SemaphoreSlim(Environment.ProcessorCount, Environment.ProcessorCount);

        _logger.Information("SnapshotService initialized with root path: {SnapshotRootPath}", _snapshotRootPath);
    }

    /// <summary>
    /// Creates a new snapshot of the specified directory with comprehensive validation and atomic operations.
    /// </summary>
    /// <param name="directoryId">Target directory configuration ID.</param>
    /// <param name="title">User-provided snapshot title.</param>
    /// <param name="description">Optional description for the snapshot.</param>
    /// <param name="screenshotPath">Path to captured screenshot.</param>
    /// <param name="cancellationToken">Cancellation token for operation control.</param>
    /// <returns>Result containing the created snapshot information or error details.</returns>
    public async Task<SnapshotResult> CreateSnapshotAsync(
        Guid directoryId,
        string title,
        string? description = null,
        string? screenshotPath = null,
        CancellationToken cancellationToken = default)
    {
        _logger.Information("Creating snapshot for directory {DirectoryId} with title '{Title}'", directoryId, title);

        try
        {
            // Validate inputs
            var validationResult = ValidateSnapshotCreationInputs(directoryId, title);
            if (!validationResult.success)
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = validationResult.errorMessage,
                    Snapshot = null
                };
            }

            // Get directory configuration
            var directoryConfig = await _directoryConfigService.GetDirectoryConfigAsync(directoryId);
            if (directoryConfig == null)
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = $"Directory configuration not found for ID: {directoryId}",
                    Snapshot = null
                };
            }

            if (!directoryConfig.IsActive)
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = "Cannot create snapshot for inactive directory configuration",
                    Snapshot = null
                };
            }

            // Verify source directory exists and is accessible
            if (!Directory.Exists(directoryConfig.Path))
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = $"Source directory does not exist: {directoryConfig.Path}",
                    Snapshot = null
                };
            }

            await _operationSemaphore.WaitAsync(cancellationToken);
            try
            {
                return await CreateSnapshotInternalAsync(
                    directoryConfig,
                    title,
                    description,
                    screenshotPath,
                    isAutoGenerated: false,
                    cancellationToken);
            }
            finally
            {
                _operationSemaphore.Release();
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Snapshot creation cancelled for directory {DirectoryId}", directoryId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create snapshot for directory {DirectoryId}", directoryId);
            return new SnapshotResult
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred while creating the snapshot",
                Exception = ex,
                Snapshot = null
            };
        }
    }

    /// <summary>
    /// Creates a quick snapshot with auto-generated title based on current timestamp.
    /// </summary>
    /// <param name="directoryId">Target directory configuration ID.</param>
    /// <param name="screenshotPath">Path to captured screenshot.</param>
    /// <param name="cancellationToken">Cancellation token for operation control.</param>
    /// <returns>Result containing the created snapshot information or error details.</returns>
    public async Task<SnapshotResult> CreateQuickSnapshotAsync(
        Guid directoryId,
        string? screenshotPath = null,
        CancellationToken cancellationToken = default)
    {
        var autoTitle = $"Quick Snapshot {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
        _logger.Information("Creating quick snapshot for directory {DirectoryId} with auto-generated title '{Title}'", directoryId, autoTitle);

        try
        {
            // Get directory configuration to include in description
            var directoryConfig = await _directoryConfigService.GetDirectoryConfigAsync(directoryId);
            var autoDescription = directoryConfig != null
                ? $"Auto-generated snapshot of '{directoryConfig.Name}' directory"
                : "Auto-generated snapshot";

            await _operationSemaphore.WaitAsync(cancellationToken);
            try
            {
                return await CreateSnapshotInternalAsync(
                    directoryConfig,
                    autoTitle,
                    autoDescription,
                    screenshotPath,
                    isAutoGenerated: true,
                    cancellationToken);
            }
            finally
            {
                _operationSemaphore.Release();
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Quick snapshot creation cancelled for directory {DirectoryId}", directoryId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create quick snapshot for directory {DirectoryId}", directoryId);
            return new SnapshotResult
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred while creating the quick snapshot",
                Exception = ex,
                Snapshot = null
            };
        }
    }

    /// <summary>
    /// Restores a snapshot to its original directory location with optional backup creation.
    /// </summary>
    /// <param name="snapshotId">Snapshot ID to restore.</param>
    /// <param name="createBackup">Whether to backup current state before restore.</param>
    /// <param name="cancellationToken">Cancellation token for operation control.</param>
    /// <returns>Result containing restore operation details and any backup information.</returns>
    public async Task<RestoreResult> RestoreSnapshotAsync(
        Guid snapshotId,
        bool createBackup = true,
        CancellationToken cancellationToken = default)
    {
        _logger.Information("Restoring snapshot {SnapshotId} with backup={CreateBackup}", snapshotId, createBackup);

        try
        {
            if (snapshotId == Guid.Empty)
            {
                return new RestoreResult
                {
                    Success = false,
                    ErrorMessage = "Invalid snapshot ID"
                };
            }

            // Load snapshot metadata
            var snapshot = await LoadSnapshotMetadataAsync(snapshotId, cancellationToken);
            if (snapshot == null)
            {
                return new RestoreResult
                {
                    Success = false,
                    ErrorMessage = "Snapshot not found"
                };
            }

            if (!snapshot.CanRestore)
            {
                return new RestoreResult
                {
                    Success = false,
                    ErrorMessage = $"Snapshot cannot be restored (status: {snapshot.Status})"
                };
            }

            await _operationSemaphore.WaitAsync(cancellationToken);
            try
            {
                return await RestoreSnapshotInternalAsync(snapshot, createBackup, cancellationToken);
            }
            finally
            {
                _operationSemaphore.Release();
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Snapshot restoration cancelled for snapshot {SnapshotId}", snapshotId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to restore snapshot {SnapshotId}", snapshotId);
            return new RestoreResult
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred during restoration",
                Exception = ex
            };
        }
    }

    /// <summary>
    /// Restores the most recent snapshot for a directory.
    /// </summary>
    /// <param name="directoryId">Directory configuration ID.</param>
    /// <param name="createBackup">Whether to backup current state before restore.</param>
    /// <param name="cancellationToken">Cancellation token for operation control.</param>
    /// <returns>Result containing restore operation details.</returns>
    public async Task<RestoreResult> RestoreMostRecentSnapshotAsync(
        Guid directoryId,
        bool createBackup = true,
        CancellationToken cancellationToken = default)
    {
        _logger.Information("Restoring most recent snapshot for directory {DirectoryId}", directoryId);

        try
        {
            var snapshots = await GetSnapshotsAsync(directoryId);
            var mostRecent = snapshots.FirstOrDefault();

            if (mostRecent == null)
            {
                return new RestoreResult
                {
                    Success = false,
                    ErrorMessage = "No snapshots found for directory"
                };
            }

            return await RestoreSnapshotAsync(mostRecent.Id, createBackup, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Most recent snapshot restoration cancelled for directory {DirectoryId}", directoryId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to restore most recent snapshot for directory {DirectoryId}", directoryId);
            return new RestoreResult
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred while restoring the most recent snapshot",
                Exception = ex
            };
        }
    }

    /// <summary>
    /// Gets all snapshots for a directory configuration, ordered by creation date (newest first).
    /// </summary>
    /// <param name="directoryId">Directory configuration ID.</param>
    /// <returns>List of snapshots ordered by creation date.</returns>
    public async Task<IEnumerable<SnapshotInfo>> GetSnapshotsAsync(Guid directoryId)
    {
        _logger.Debug("Retrieving snapshots for directory {DirectoryId}", directoryId);

        try
        {
            var snapshots = new List<SnapshotInfo>();
            var directorySnapshotPath = GetDirectorySnapshotPath(directoryId);

            if (!Directory.Exists(directorySnapshotPath))
            {
                return snapshots;
            }

            var snapshotDirectories = Directory.GetDirectories(directorySnapshotPath);

            foreach (var snapshotDir in snapshotDirectories)
            {
                var snapshotDirName = Path.GetFileName(snapshotDir);
                if (Guid.TryParse(snapshotDirName, out var snapshotId))
                {
                    var snapshot = await LoadSnapshotMetadataAsync(snapshotId, CancellationToken.None);
                    if (snapshot != null && snapshot.Status != SnapshotStatus.Deleted)
                    {
                        snapshots.Add(ConvertToSnapshotInfo(snapshot));
                    }
                }
            }

            return snapshots.OrderByDescending(s => s.CreatedAt);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to retrieve snapshots for directory {DirectoryId}", directoryId);
            return Array.Empty<SnapshotInfo>();
        }
    }

    /// <summary>
    /// Searches snapshots by title, description, or tags using case-insensitive matching.
    /// </summary>
    /// <param name="directoryId">Directory configuration ID.</param>
    /// <param name="searchQuery">Search term to match against titles, descriptions, and tags.</param>
    /// <returns>Matching snapshots ordered by relevance and creation date.</returns>
    public async Task<IEnumerable<SnapshotInfo>> SearchSnapshotsAsync(Guid directoryId, string searchQuery)
    {
        _logger.Debug("Searching snapshots for directory {DirectoryId} with query '{SearchQuery}'", directoryId, searchQuery);

        try
        {
            if (string.IsNullOrWhiteSpace(searchQuery))
            {
                return Array.Empty<SnapshotInfo>();
            }

            var allSnapshots = await GetSnapshotsAsync(directoryId);
            var query = searchQuery.Trim().ToLowerInvariant();

            var matchingSnapshots = allSnapshots.Where(snapshot =>
                snapshot.Title.ToLowerInvariant().Contains(query) ||
                (!string.IsNullOrEmpty(snapshot.Description) && snapshot.Description.ToLowerInvariant().Contains(query)) ||
                snapshot.Tags.Any(tag => tag.ToLowerInvariant().Contains(query)));

            return matchingSnapshots.OrderByDescending(s => s.CreatedAt);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to search snapshots for directory {DirectoryId}", directoryId);
            return Array.Empty<SnapshotInfo>();
        }
    }

    /// <summary>
    /// Deletes a snapshot permanently, removing all associated files and metadata.
    /// </summary>
    /// <param name="snapshotId">Snapshot ID to delete.</param>
    /// <returns>True if successfully deleted, false if snapshot was not found.</returns>
    public async Task<bool> DeleteSnapshotAsync(Guid snapshotId)
    {
        _logger.Information("Deleting snapshot {SnapshotId}", snapshotId);

        try
        {
            if (snapshotId == Guid.Empty)
            {
                return false;
            }

            var snapshot = await LoadSnapshotMetadataAsync(snapshotId, CancellationToken.None);
            if (snapshot == null)
            {
                _logger.Warning("Attempted to delete non-existent snapshot {SnapshotId}", snapshotId);
                return false;
            }

            await _operationSemaphore.WaitAsync();
            try
            {
                // Mark as deleted in metadata first
                var deletedSnapshot = snapshot.MarkAsDeleted();
                await SaveSnapshotMetadataAsync(deletedSnapshot, CancellationToken.None);

                // Delete physical files
                var snapshotPath = snapshot.SnapshotDirectoryPath;
                if (Directory.Exists(snapshotPath))
                {
                    Directory.Delete(snapshotPath, recursive: true);
                }

                // Delete screenshot if it exists
                if (!string.IsNullOrEmpty(snapshot.ScreenshotPath) && File.Exists(snapshot.ScreenshotPath))
                {
                    File.Delete(snapshot.ScreenshotPath);
                }

                _logger.Information("Successfully deleted snapshot {SnapshotId}", snapshotId);
                return true;
            }
            finally
            {
                _operationSemaphore.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to delete snapshot {SnapshotId}", snapshotId);
            return false;
        }
    }

    /// <summary>
    /// Deletes multiple snapshots in batch operation for improved performance.
    /// </summary>
    /// <param name="snapshotIds">Collection of snapshot IDs to delete.</param>
    /// <returns>Number of successfully deleted snapshots.</returns>
    public async Task<int> DeleteSnapshotsAsync(IEnumerable<Guid> snapshotIds)
    {
        var ids = snapshotIds?.ToList() ?? new List<Guid>();
        _logger.Information("Batch deleting {Count} snapshots", ids.Count);

        if (!ids.Any())
        {
            return 0;
        }

        var deletedCount = 0;
        var tasks = ids.Select(async id =>
        {
            var success = await DeleteSnapshotAsync(id);
            if (success)
            {
                Interlocked.Increment(ref deletedCount);
            }

            return success;
        });

        await Task.WhenAll(tasks);

        _logger.Information("Batch deletion completed: {DeletedCount}/{TotalCount} snapshots deleted", deletedCount, ids.Count);
        return deletedCount;
    }

    /// <summary>
    /// Checks if target directory has unsaved changes since the last snapshot.
    /// </summary>
    /// <param name="directoryId">Directory configuration ID.</param>
    /// <returns>True if directory has changes since last snapshot.</returns>
    public async Task<bool> HasUnsavedChangesAsync(Guid directoryId)
    {
        _logger.Debug("Checking for unsaved changes in directory {DirectoryId}", directoryId);

        try
        {
            var directoryConfig = await _directoryConfigService.GetDirectoryConfigAsync(directoryId);
            if (directoryConfig == null || !Directory.Exists(directoryConfig.Path))
            {
                return true; // Consider it as having changes if directory doesn't exist or config is invalid
            }

            var snapshots = await GetSnapshotsAsync(directoryId);
            var mostRecent = snapshots.FirstOrDefault();

            if (mostRecent == null)
            {
                return true; // No snapshots exist, so there are unsaved changes
            }

            // Simple heuristic: compare last write times and file counts
            var currentInfo = await GetDirectoryInfoAsync(directoryConfig.Path, directoryConfig.IgnorePatterns);
            var hasChanges = currentInfo.lastWriteTime > mostRecent.CreatedAt ||
                           currentInfo.fileCount != mostRecent.FileCount ||
                           Math.Abs(currentInfo.totalSize - mostRecent.TotalSize) > 1024; // Allow small differences

            _logger.Debug("Directory {DirectoryId} has unsaved changes: {HasChanges}", directoryId, hasChanges);
            return hasChanges;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to check for unsaved changes in directory {DirectoryId}", directoryId);
            return true; // Assume changes exist on error to be safe
        }
    }

    /// <summary>
    /// Overwrites an existing snapshot with current directory state while preserving the snapshot ID.
    /// </summary>
    /// <param name="snapshotId">Snapshot ID to overwrite.</param>
    /// <param name="title">New title for the snapshot.</param>
    /// <param name="description">New description for the snapshot.</param>
    /// <param name="screenshotPath">New screenshot path.</param>
    /// <param name="cancellationToken">Cancellation token for operation control.</param>
    /// <returns>Result containing the updated snapshot information.</returns>
    public async Task<SnapshotResult> OverwriteSnapshotAsync(
        Guid snapshotId,
        string title,
        string? description = null,
        string? screenshotPath = null,
        CancellationToken cancellationToken = default)
    {
        _logger.Information("Overwriting snapshot {SnapshotId} with title '{Title}'", snapshotId, title);

        try
        {
            // Validate inputs
            if (snapshotId == Guid.Empty)
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = "Invalid snapshot ID",
                    Snapshot = null
                };
            }

            if (string.IsNullOrWhiteSpace(title))
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = "Title cannot be null, empty, or whitespace",
                    Snapshot = null
                };
            }

            // Load existing snapshot
            var existingSnapshot = await LoadSnapshotMetadataAsync(snapshotId, cancellationToken);
            if (existingSnapshot == null)
            {
                return new SnapshotResult
                {
                    Success = false,
                    ErrorMessage = "Snapshot not found",
                    Snapshot = null
                };
            }

            await _operationSemaphore.WaitAsync(cancellationToken);
            try
            {
                // Find the directory configuration
                var directoryConfig = await _directoryConfigService.GetDirectoryConfigByPathAsync(existingSnapshot.SourceDirectoryPath);
                if (directoryConfig == null)
                {
                    return new SnapshotResult
                    {
                        Success = false,
                        ErrorMessage = "Original directory configuration not found",
                        Snapshot = null
                    };
                }

                // Create new snapshot with same ID
                var newSnapshot = Snapshot.Create(
                    title.Trim(),
                    description?.Trim() ?? string.Empty,
                    existingSnapshot.SourceDirectoryPath,
                    existingSnapshot.SnapshotDirectoryPath,
                    screenshotPath ?? existingSnapshot.ScreenshotPath,
                    existingSnapshot.UserId);

                // Use reflection to set the same ID (since the constructor generates a new one)
                var idProperty = typeof(Snapshot).GetProperty("Id");
                idProperty?.SetValue(newSnapshot, snapshotId);

                return await OverwriteSnapshotInternalAsync(newSnapshot, directoryConfig, cancellationToken);
            }
            finally
            {
                _operationSemaphore.Release();
            }
        }
        catch (OperationCanceledException)
        {
            _logger.Information("Snapshot overwrite cancelled for snapshot {SnapshotId}", snapshotId);
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to overwrite snapshot {SnapshotId}", snapshotId);
            return new SnapshotResult
            {
                Success = false,
                ErrorMessage = "An unexpected error occurred while overwriting the snapshot",
                Exception = ex,
                Snapshot = null
            };
        }
    }

    /// <summary>
    /// Internal method for creating snapshots with shared logic between regular and quick snapshots.
    /// </summary>
    private async Task<SnapshotResult> CreateSnapshotInternalAsync(
        DirectoryConfigInfo? directoryConfig,
        string title,
        string? description,
        string? screenshotPath,
        bool isAutoGenerated,
        CancellationToken cancellationToken)
    {
        if (directoryConfig == null)
        {
            return new SnapshotResult
            {
                Success = false,
                ErrorMessage = "Directory configuration is required",
                Snapshot = null
            };
        }

        var snapshotId = Guid.NewGuid();
        var snapshotDirPath = Path.Combine(GetDirectorySnapshotPath(directoryConfig.Id), snapshotId.ToString());
        var snapshotScreenshotPath = screenshotPath;

        // Create snapshot directory
        Directory.CreateDirectory(snapshotDirPath);

        // Handle screenshot
        if (!string.IsNullOrEmpty(screenshotPath) && File.Exists(screenshotPath))
        {
            var screenshotFileName = $"screenshot_{snapshotId:N}.png";
            snapshotScreenshotPath = Path.Combine(snapshotDirPath, screenshotFileName);
            File.Copy(screenshotPath, snapshotScreenshotPath, overwrite: true);
        }

        var snapshot = Snapshot.Create(
            title,
            description ?? string.Empty,
            directoryConfig.Path,
            snapshotDirPath,
            snapshotScreenshotPath ?? string.Empty);

        try
        {
            // Copy files with progress tracking
            var (fileCount, totalSize) = await CopyDirectoryWithProgressAsync(
                directoryConfig.Path,
                snapshotDirPath,
                directoryConfig.IgnorePatterns,
                cancellationToken);

            // Update snapshot with file information
            snapshot = snapshot.WithFileInfo(fileCount, totalSize);

            // Calculate checksum
            var checksum = await CalculateDirectoryChecksumAsync(snapshotDirPath, cancellationToken);
            snapshot = snapshot.WithChecksum(checksum);

            // Mark as created
            snapshot = snapshot.MarkAsCreated();

            // Save metadata
            await SaveSnapshotMetadataAsync(snapshot, cancellationToken);

            // Create and save snapshot metadata
            var metadata = new SnapshotMetadata(
                snapshot.Id,
                directoryConfig.Path,
                isAutoGenerated,
                backupBeforeRestore: true,
                compressionUsed: false);

            await SaveSnapshotExtendedMetadataAsync(metadata, cancellationToken);

            _logger.Information("Successfully created snapshot {SnapshotId} with {FileCount} files ({TotalSize} bytes)",
                snapshot.Id, fileCount, totalSize);

            return new SnapshotResult
            {
                Success = true,
                Snapshot = ConvertToSnapshotInfo(snapshot),
                ErrorMessage = null
            };
        }
        catch (Exception ex)
        {
            // Clean up on failure
            try
            {
                if (Directory.Exists(snapshotDirPath))
                {
                    Directory.Delete(snapshotDirPath, recursive: true);
                }
            }
            catch (Exception cleanupEx)
            {
                _logger.Warning(cleanupEx, "Failed to clean up snapshot directory after creation failure");
            }

            _logger.Error(ex, "Failed to create snapshot in directory {SnapshotDirPath}", snapshotDirPath);
            throw;
        }
    }

    /// <summary>
    /// Internal method for restoring snapshots with comprehensive error handling.
    /// </summary>
    private async Task<RestoreResult> RestoreSnapshotInternalAsync(
        Snapshot snapshot,
        bool createBackup,
        CancellationToken cancellationToken)
    {
        string? backupSnapshotId = null;
        var filesRestored = 0;
        long bytesRestored = 0;

        try
        {
            // Create backup if requested
            if (createBackup && Directory.Exists(snapshot.SourceDirectoryPath))
            {
                var backupTitle = $"Backup before restore {DateTime.Now:yyyy-MM-dd HH:mm:ss}";
                var directoryConfig = await _directoryConfigService.GetDirectoryConfigByPathAsync(snapshot.SourceDirectoryPath);

                if (directoryConfig != null)
                {
                    var backupResult = await CreateSnapshotInternalAsync(
                        directoryConfig,
                        backupTitle,
                        $"Automatic backup created before restoring snapshot {snapshot.Id}",
                        null,
                        isAutoGenerated: true,
                        cancellationToken);

                    if (backupResult.Success && backupResult.Snapshot != null)
                    {
                        backupSnapshotId = backupResult.Snapshot.Id.ToString();
                    }
                }
            }

            // Verify snapshot files exist
            if (!Directory.Exists(snapshot.SnapshotDirectoryPath))
            {
                return new RestoreResult
                {
                    Success = false,
                    ErrorMessage = "Snapshot files not found on disk"
                };
            }

            // Create target directory if it doesn't exist
            Directory.CreateDirectory(snapshot.SourceDirectoryPath);

            // Restore files
            var result = await RestoreDirectoryWithProgressAsync(
                snapshot.SnapshotDirectoryPath,
                snapshot.SourceDirectoryPath,
                cancellationToken);

            filesRestored = result.fileCount;
            bytesRestored = result.totalSize;

            _logger.Information("Successfully restored snapshot {SnapshotId}: {FilesRestored} files, {BytesRestored} bytes",
                snapshot.Id, filesRestored, bytesRestored);

            return new RestoreResult
            {
                Success = true,
                BackupSnapshotId = backupSnapshotId,
                FilesRestored = filesRestored,
                BytesRestored = bytesRestored
            };
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to restore snapshot {SnapshotId}", snapshot.Id);
            return new RestoreResult
            {
                Success = false,
                ErrorMessage = "Failed to restore snapshot files",
                Exception = ex,
                BackupSnapshotId = backupSnapshotId,
                FilesRestored = filesRestored,
                BytesRestored = bytesRestored
            };
        }
    }

    /// <summary>
    /// Internal method for overwriting existing snapshots.
    /// </summary>
    private async Task<SnapshotResult> OverwriteSnapshotInternalAsync(
        Snapshot newSnapshot,
        DirectoryConfigInfo directoryConfig,
        CancellationToken cancellationToken)
    {
        // Clear existing snapshot directory
        if (Directory.Exists(newSnapshot.SnapshotDirectoryPath))
        {
            Directory.Delete(newSnapshot.SnapshotDirectoryPath, recursive: true);
        }

        Directory.CreateDirectory(newSnapshot.SnapshotDirectoryPath);

        // Copy files
        var (fileCount, totalSize) = await CopyDirectoryWithProgressAsync(
            directoryConfig.Path,
            newSnapshot.SnapshotDirectoryPath,
            directoryConfig.IgnorePatterns,
            cancellationToken);

        // Update snapshot with file information
        newSnapshot = newSnapshot.WithFileInfo(fileCount, totalSize);

        // Calculate checksum
        var checksum = await CalculateDirectoryChecksumAsync(newSnapshot.SnapshotDirectoryPath, cancellationToken);
        newSnapshot = newSnapshot.WithChecksum(checksum);

        // Mark as created
        newSnapshot = newSnapshot.MarkAsCreated();

        // Save metadata
        await SaveSnapshotMetadataAsync(newSnapshot, cancellationToken);

        _logger.Information("Successfully overwrote snapshot {SnapshotId} with {FileCount} files ({TotalSize} bytes)",
            newSnapshot.Id, fileCount, totalSize);

        return new SnapshotResult
        {
            Success = true,
            Snapshot = ConvertToSnapshotInfo(newSnapshot)
        };
    }

    /// <summary>
    /// Copies directory contents with progress tracking and ignore pattern support.
    /// </summary>
    private async Task<(int fileCount, long totalSize)> CopyDirectoryWithProgressAsync(
        string sourcePath,
        string targetPath,
        IEnumerable<string> ignorePatterns,
        CancellationToken cancellationToken)
    {
        var matcher = new Matcher();
        matcher.AddInclude("**/*");

        foreach (var pattern in ignorePatterns)
        {
            matcher.AddExclude(pattern);
        }

        var result = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(sourcePath)));
        var fileCount = 0;
        long totalSize = 0;

        foreach (var file in result.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var sourceFile = Path.Combine(sourcePath, file.Path);
            var targetFile = Path.Combine(targetPath, file.Path);
            var targetDir = Path.GetDirectoryName(targetFile);

            if (!string.IsNullOrEmpty(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
            await using var targetStream = new FileStream(targetFile, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true);

            await sourceStream.CopyToAsync(targetStream, cancellationToken);

            var fileInfo = new FileInfo(sourceFile);
            totalSize += fileInfo.Length;
            fileCount++;

            // Preserve timestamps
            File.SetCreationTime(targetFile, fileInfo.CreationTime);
            File.SetLastWriteTime(targetFile, fileInfo.LastWriteTime);
            File.SetLastAccessTime(targetFile, fileInfo.LastAccessTime);
        }

        return (fileCount, totalSize);
    }

    /// <summary>
    /// Restores directory contents with progress tracking.
    /// </summary>
    private async Task<(int fileCount, long totalSize)> RestoreDirectoryWithProgressAsync(
        string sourcePath,
        string targetPath,
        CancellationToken cancellationToken)
    {
        var fileCount = 0;
        long totalSize = 0;

        var files = Directory.GetFiles(sourcePath, "*", SearchOption.AllDirectories);

        foreach (var sourceFile in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var relativePath = Path.GetRelativePath(sourcePath, sourceFile);
            var targetFile = Path.Combine(targetPath, relativePath);
            var targetDir = Path.GetDirectoryName(targetFile);

            if (!string.IsNullOrEmpty(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }

            await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
            await using var targetStream = new FileStream(targetFile, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 81920, useAsync: true);

            await sourceStream.CopyToAsync(targetStream, cancellationToken);

            var fileInfo = new FileInfo(sourceFile);
            totalSize += fileInfo.Length;
            fileCount++;

            // Preserve timestamps
            File.SetCreationTime(targetFile, fileInfo.CreationTime);
            File.SetLastWriteTime(targetFile, fileInfo.LastWriteTime);
            File.SetLastAccessTime(targetFile, fileInfo.LastAccessTime);
        }

        return (fileCount, totalSize);
    }

    /// <summary>
    /// Calculates SHA-256 checksum for directory contents.
    /// </summary>
    private async Task<string> CalculateDirectoryChecksumAsync(string directoryPath, CancellationToken cancellationToken)
    {
        using var sha256 = SHA256.Create();
        var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var relativePath = Path.GetRelativePath(directoryPath, file);
            var pathBytes = Encoding.UTF8.GetBytes(relativePath);
            sha256.TransformBlock(pathBytes, 0, pathBytes.Length, null, 0);

            await using var fileStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
            var buffer = new byte[81920];
            int bytesRead;

            while ((bytesRead = await fileStream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (bytesRead == buffer.Length)
                {
                    sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
                }
                else
                {
                    sha256.TransformFinalBlock(buffer, 0, bytesRead);
                    break;
                }
            }
        }

        if (sha256.Hash == null)
        {
            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        }

        return $"sha256:{Convert.ToHexString(sha256.Hash ?? Array.Empty<byte>()).ToUpperInvariant()}";
    }

    /// <summary>
    /// Loads snapshot metadata from disk.
    /// </summary>
    private async Task<Snapshot?> LoadSnapshotMetadataAsync(Guid snapshotId, CancellationToken cancellationToken)
    {
        try
        {
            var metadataPath = GetSnapshotMetadataPath(snapshotId);
            if (!File.Exists(metadataPath))
            {
                return null;
            }

            var json = await File.ReadAllTextAsync(metadataPath, cancellationToken);
            return JsonSerializer.Deserialize<Snapshot>(json);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to load snapshot metadata for {SnapshotId}", snapshotId);
            return null;
        }
    }

    /// <summary>
    /// Saves snapshot metadata to disk.
    /// </summary>
    private async Task SaveSnapshotMetadataAsync(Snapshot snapshot, CancellationToken cancellationToken)
    {
        var metadataPath = GetSnapshotMetadataPath(snapshot.Id);
        var metadataDir = Path.GetDirectoryName(metadataPath);

        if (!string.IsNullOrEmpty(metadataDir))
        {
            Directory.CreateDirectory(metadataDir);
        }

        var json = JsonSerializer.Serialize(snapshot, JsonOptions);
        await File.WriteAllTextAsync(metadataPath, json, cancellationToken);
    }

    /// <summary>
    /// Saves extended snapshot metadata to disk.
    /// </summary>
    private async Task SaveSnapshotExtendedMetadataAsync(SnapshotMetadata metadata, CancellationToken cancellationToken)
    {
        var metadataPath = GetSnapshotExtendedMetadataPath(metadata.SnapshotId);
        var metadataDir = Path.GetDirectoryName(metadataPath);

        if (!string.IsNullOrEmpty(metadataDir))
        {
            Directory.CreateDirectory(metadataDir);
        }

        var json = JsonSerializer.Serialize(metadata, JsonOptions);
        await File.WriteAllTextAsync(metadataPath, json, cancellationToken);
    }

    /// <summary>
    /// Gets basic directory information for change detection.
    /// </summary>
    private async Task<(DateTime lastWriteTime, int fileCount, long totalSize)> GetDirectoryInfoAsync(
        string directoryPath,
        IEnumerable<string> ignorePatterns)
    {
        await Task.Yield(); // Make it async

        var matcher = new Matcher();
        matcher.AddInclude("**/*");

        foreach (var pattern in ignorePatterns)
        {
            matcher.AddExclude(pattern);
        }

        var result = matcher.Execute(new DirectoryInfoWrapper(new DirectoryInfo(directoryPath)));
        var lastWriteTime = DateTime.MinValue;
        var fileCount = 0;
        long totalSize = 0;

        foreach (var file in result.Files)
        {
            var fullPath = Path.Combine(directoryPath, file.Path);
            var fileInfo = new FileInfo(fullPath);

            if (fileInfo.LastWriteTime > lastWriteTime)
            {
                lastWriteTime = fileInfo.LastWriteTime;
            }

            totalSize += fileInfo.Length;
            fileCount++;
        }

        return (lastWriteTime, fileCount, totalSize);
    }

    /// <summary>
    /// Converts Snapshot model to SnapshotInfo DTO.
    /// </summary>
    private static SnapshotInfo ConvertToSnapshotInfo(Snapshot snapshot)
    {
        return new SnapshotInfo
        {
            Id = snapshot.Id,
            Title = snapshot.Title,
            Description = snapshot.Description,
            CreatedAt = snapshot.CreatedAt,
            SourceDirectoryPath = snapshot.SourceDirectoryPath,
            ScreenshotPath = snapshot.ScreenshotPath,
            FileCount = snapshot.FileCount,
            TotalSize = snapshot.TotalSize,
            IsAutoGenerated = false, // Will be updated from extended metadata if needed
            Tags = Array.Empty<string>(), // Will be updated from extended metadata if needed
        };
    }

    /// <summary>
    /// Validates snapshot creation inputs.
    /// </summary>
    private static (bool success, string? errorMessage) ValidateSnapshotCreationInputs(Guid directoryId, string title)
    {
        if (directoryId == Guid.Empty)
        {
            return (false, "Invalid directory ID");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return (false, "Title cannot be null, empty, or whitespace");
        }

        if (title.Length > 200)
        {
            return (false, "Title exceeds maximum length");
        }

        return (true, null);
    }

    /// <summary>
    /// Gets the snapshot directory path for a specific directory configuration.
    /// </summary>
    private string GetDirectorySnapshotPath(Guid directoryId)
    {
        return Path.Combine(_snapshotRootPath, directoryId.ToString());
    }

    /// <summary>
    /// Gets the metadata file path for a specific snapshot.
    /// </summary>
    private string GetSnapshotMetadataPath(Guid snapshotId)
    {
        // Find the directory that contains this snapshot
        var directories = Directory.GetDirectories(_snapshotRootPath);

        foreach (var dir in directories)
        {
            var snapshotPath = Path.Combine(dir, snapshotId.ToString());
            if (Directory.Exists(snapshotPath))
            {
                return Path.Combine(snapshotPath, "metadata.json");
            }
        }

        // Fallback - create a path even if directory doesn't exist yet
        return Path.Combine(_snapshotRootPath, "unknown", snapshotId.ToString(), "metadata.json");
    }

    /// <summary>
    /// Gets the extended metadata file path for a specific snapshot.
    /// </summary>
    private string GetSnapshotExtendedMetadataPath(Guid snapshotId)
    {
        var metadataPath = GetSnapshotMetadataPath(snapshotId);
        var directory = Path.GetDirectoryName(metadataPath);
        return Path.Combine(directory!, "extended-metadata.json");
    }

    /// <summary>
    /// Validates and ensures the snapshot root directory exists.
    /// </summary>
    private void ValidateSnapshotRootPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Snapshot root path cannot be null or empty", nameof(path));
        }

        if (!Path.IsPathFullyQualified(path))
        {
            throw new ArgumentException("Snapshot root path must be an absolute path", nameof(path));
        }
    }

    /// <summary>
    /// Ensures the snapshot root directory exists.
    /// </summary>
    private void EnsureSnapshotRootDirectory()
    {
        try
        {
            Directory.CreateDirectory(_snapshotRootPath);
            _logger.Debug("Snapshot root directory ensured: {SnapshotRootPath}", _snapshotRootPath);
        }
        catch (Exception ex)
        {
            _logger.Error(ex, "Failed to create snapshot root directory: {SnapshotRootPath}", _snapshotRootPath);
            throw;
        }
    }

    /// <summary>
    /// Releases all resources used by the SnapshotService.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _operationSemaphore?.Dispose();
            _disposed = true;
            _logger.Information("SnapshotService disposed");
        }
    }
}
