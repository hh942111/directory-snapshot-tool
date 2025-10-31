using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces
{
    /// <summary>
    /// Contract for snapshot management operations
    /// </summary>
    public interface ISnapshotService
    {
        /// <summary>
        /// Creates a new snapshot of the specified directory
        /// </summary>
        /// <param name="directoryId">Target directory configuration ID</param>
        /// <param name="title">User-provided snapshot title</param>
        /// <param name="description">Optional description</param>
        /// <param name="screenshotPath">Path to captured screenshot</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Created snapshot information</returns>
        Task<SnapshotResult> CreateSnapshotAsync(
            Guid directoryId,
            string title,
            string? description = null,
            string? screenshotPath = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a quick snapshot with auto-generated title
        /// </summary>
        /// <param name="directoryId">Target directory configuration ID</param>
        /// <param name="screenshotPath">Path to captured screenshot</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Created snapshot information</returns>
        Task<SnapshotResult> CreateQuickSnapshotAsync(
            Guid directoryId,
            string? screenshotPath = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Restores a snapshot to its original directory
        /// </summary>
        /// <param name="snapshotId">Snapshot ID to restore</param>
        /// <param name="createBackup">Whether to backup current state before restore</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Restore operation result</returns>
        Task<RestoreResult> RestoreSnapshotAsync(
            Guid snapshotId,
            bool createBackup = true,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Restores the most recent snapshot for a directory
        /// </summary>
        /// <param name="directoryId">Directory configuration ID</param>
        /// <param name="createBackup">Whether to backup current state before restore</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Restore operation result</returns>
        Task<RestoreResult> RestoreMostRecentSnapshotAsync(
            Guid directoryId,
            bool createBackup = true,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets all snapshots for a directory configuration
        /// </summary>
        /// <param name="directoryId">Directory configuration ID</param>
        /// <returns>List of snapshots ordered by creation date (newest first)</returns>
        Task<IEnumerable<SnapshotInfo>> GetSnapshotsAsync(Guid directoryId);

        /// <summary>
        /// Searches snapshots by title, description, or tags
        /// </summary>
        /// <param name="directoryId">Directory configuration ID</param>
        /// <param name="searchQuery">Search term</param>
        /// <returns>Matching snapshots</returns>
        Task<IEnumerable<SnapshotInfo>> SearchSnapshotsAsync(Guid directoryId, string searchQuery);

        /// <summary>
        /// Deletes a snapshot permanently
        /// </summary>
        /// <param name="snapshotId">Snapshot ID to delete</param>
        /// <returns>True if successfully deleted</returns>
        Task<bool> DeleteSnapshotAsync(Guid snapshotId);

        /// <summary>
        /// Deletes multiple snapshots in batch
        /// </summary>
        /// <param name="snapshotIds">Snapshot IDs to delete</param>
        /// <returns>Number of successfully deleted snapshots</returns>
        Task<int> DeleteSnapshotsAsync(IEnumerable<Guid> snapshotIds);

        /// <summary>
        /// Checks if target directory has unsaved changes
        /// </summary>
        /// <param name="directoryId">Directory configuration ID</param>
        /// <returns>True if directory has changes since last snapshot</returns>
        Task<bool> HasUnsavedChangesAsync(Guid directoryId);

        /// <summary>
        /// Overwrites an existing snapshot with current directory state
        /// </summary>
        /// <param name="snapshotId">Snapshot ID to overwrite</param>
        /// <param name="title">New title</param>
        /// <param name="description">New description</param>
        /// <param name="screenshotPath">New screenshot path</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Updated snapshot information</returns>
        Task<SnapshotResult> OverwriteSnapshotAsync(
            Guid snapshotId,
            string title,
            string? description = null,
            string? screenshotPath = null,
            CancellationToken cancellationToken = default);
    }

    public class SnapshotResult
    {
        public bool Success { get; set; }

        public SnapshotInfo? Snapshot { get; set; }

        public string? ErrorMessage { get; set; }

        public Exception? Exception { get; set; }
    }

    public class RestoreResult
    {
        public bool Success { get; set; }

        public string? BackupSnapshotId { get; set; }

        public string? ErrorMessage { get; set; }

        public Exception? Exception { get; set; }

        public int FilesRestored { get; set; }

        public long BytesRestored { get; set; }
    }

    public class SnapshotInfo
    {
        public Guid Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; }

        public string SourceDirectoryPath { get; set; } = string.Empty;

        public string? ScreenshotPath { get; set; }

        public int FileCount { get; set; }

        public long TotalSize { get; set; }

        public bool IsAutoGenerated { get; set; }

        public IEnumerable<string> Tags { get; set; } = new List<string>();
    }
}
