using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Models;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// Extended snapshot service interface for UI operations
    /// </summary>
    public interface ISnapshotService
    {
        /// <summary>
        /// Creates a snapshot for a directory path with progress reporting
        /// </summary>
        /// <param name="directoryPath">The directory path to snapshot</param>
        /// <param name="progress">Progress reporter</param>
        /// <returns>Created snapshot</returns>
        Task<Snapshot> CreateSnapshotAsync(string directoryPath, IProgress<double>? progress = null);

        /// <summary>
        /// Restores a snapshot with progress reporting
        /// </summary>
        /// <param name="snapshotId">The snapshot ID to restore</param>
        /// <param name="progress">Progress reporter</param>
        /// <returns>Task representing the restore operation</returns>
        Task RestoreSnapshotAsync(Guid snapshotId, IProgress<double>? progress = null);

        /// <summary>
        /// Deletes a snapshot
        /// </summary>
        /// <param name="snapshotId">The snapshot ID to delete</param>
        /// <returns>True if successfully deleted</returns>
        Task<bool> DeleteSnapshotAsync(Guid snapshotId);

        /// <summary>
        /// Gets all snapshots for a directory path
        /// </summary>
        /// <param name="directoryPath">The directory path</param>
        /// <returns>List of snapshots</returns>
        Task<IEnumerable<Snapshot>> GetSnapshotsAsync(string directoryPath);
    }
}