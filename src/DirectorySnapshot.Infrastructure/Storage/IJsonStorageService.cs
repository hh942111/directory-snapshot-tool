using System;
using System.Threading;
using System.Threading.Tasks;

namespace DirectorySnapshot.Infrastructure.Storage
{
    /// <summary>
    /// Interface for JSON storage operations with atomic writes, backup management, and encryption support.
    /// </summary>
    public interface IJsonStorageService : IDisposable
    {
        /// <summary>
        /// Asynchronously saves an object to a JSON file with atomic write operations.
        /// </summary>
        /// <typeparam name="T">Type of object to save</typeparam>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="data">Object to serialize and save</param>
        /// <param name="createBackup">Whether to create a backup before overwriting</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if save operation succeeded, false otherwise</returns>
        Task<bool> SaveAsync<T>(string filePath, T data, bool createBackup = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously loads an object from a JSON file with automatic data integrity verification.
        /// </summary>
        /// <typeparam name="T">Type of object to deserialize</typeparam>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="defaultValue">Default value to return if file doesn't exist or loading fails</param>
        /// <param name="attemptRecovery">Whether to attempt recovery from backup on failure</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Deserialized object or default value</returns>
        Task<T?> LoadAsync<T>(string filePath, T? defaultValue = default, bool attemptRecovery = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes a JSON file and optionally creates a backup before deletion.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="createBackup">Whether to create a backup before deletion</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if deletion succeeded, false otherwise</returns>
        Task<bool> DeleteAsync(string filePath, bool createBackup = true, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously checks if a file exists in the storage system.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if file exists, false otherwise</returns>
        Task<bool> ExistsAsync(string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a backup of the specified file with timestamp.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Backup file path if successful, null otherwise</returns>
        Task<string?> BackupAsync(string filePath, CancellationToken cancellationToken = default);

        /// <summary>
        /// Restores a file from its most recent backup.
        /// </summary>
        /// <param name="filePath">Relative file path within the base directory</param>
        /// <param name="backupTimestamp">Optional specific backup timestamp to restore from</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>True if restoration succeeded, false otherwise</returns>
        Task<bool> RestoreFromBackupAsync(string filePath, DateTime? backupTimestamp = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets storage information including disk usage and file counts.
        /// </summary>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Storage information object</returns>
        Task<StorageInfo> GetStorageInfoAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Cleans up old backup files based on retention policy.
        /// </summary>
        /// <param name="maxAge">Maximum age of backups to keep</param>
        /// <param name="maxCount">Maximum number of backups to keep per file</param>
        /// <param name="cancellationToken">Cancellation token for async operation</param>
        /// <returns>Number of backup files deleted</returns>
        Task<int> CleanupOldBackupsAsync(TimeSpan? maxAge = null, int maxCount = 10, CancellationToken cancellationToken = default);
    }
}