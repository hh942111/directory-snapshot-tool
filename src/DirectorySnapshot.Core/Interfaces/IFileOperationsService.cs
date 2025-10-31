using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Models;

namespace DirectorySnapshot.Core.Interfaces
{
    /// <summary>
    /// Contract for file and directory operations with progress reporting
    /// </summary>
    public interface IFileOperationsService
    {
        /// <summary>
        /// Copies a directory and all its contents asynchronously with progress reporting
        /// </summary>
        /// <param name="sourceDirectory">Source directory path</param>
        /// <param name="destinationDirectory">Destination directory path</param>
        /// <param name="progress">Progress reporter for the operation</param>
        /// <param name="ignorePatterns">Patterns to ignore during copy operation</param>
        /// <param name="overwrite">Whether to overwrite existing files</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Result of the copy operation</returns>
        Task<FileOperationResult> CopyDirectoryAsync(
            string sourceDirectory,
            string destinationDirectory,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            bool overwrite = true,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Safely deletes a directory and all its contents asynchronously
        /// </summary>
        /// <param name="directoryPath">Directory path to delete</param>
        /// <param name="progress">Progress reporter for the operation</param>
        /// <param name="ignorePatterns">Patterns to ignore during deletion</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Result of the delete operation</returns>
        Task<FileOperationResult> DeleteDirectoryAsync(
            string directoryPath,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Calculates the total size and file count of a directory asynchronously
        /// </summary>
        /// <param name="directoryPath">Directory path to analyze</param>
        /// <param name="progress">Progress reporter for the operation</param>
        /// <param name="ignorePatterns">Patterns to ignore during calculation</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Directory size information</returns>
        Task<DirectorySizeResult> CalculateDirectorySizeAsync(
            string directoryPath,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates the directory structure without copying files
        /// </summary>
        /// <param name="sourceDirectory">Source directory to mirror structure from</param>
        /// <param name="destinationDirectory">Destination where structure should be created</param>
        /// <param name="progress">Progress reporter for the operation</param>
        /// <param name="ignorePatterns">Patterns to ignore during structure creation</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Result of the structure creation operation</returns>
        Task<FileOperationResult> CreateDirectoryStructureAsync(
            string sourceDirectory,
            string destinationDirectory,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Validates that the application has necessary access permissions to a directory
        /// </summary>
        /// <param name="directoryPath">Directory path to validate</param>
        /// <param name="requireWrite">Whether write access is required</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Access validation result</returns>
        Task<AccessValidationResult> ValidateDirectoryAccessAsync(
            string directoryPath,
            bool requireWrite = false,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Calculates SHA-256 checksum for a file
        /// </summary>
        /// <param name="filePath">File path to calculate checksum for</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>SHA-256 checksum as hexadecimal string</returns>
        Task<string> GetFileChecksumAsync(
            string filePath,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a backup of a directory with timestamped name
        /// </summary>
        /// <param name="sourceDirectory">Directory to backup</param>
        /// <param name="backupDirectory">Directory where backup should be stored</param>
        /// <param name="progress">Progress reporter for the operation</param>
        /// <param name="ignorePatterns">Patterns to ignore during backup</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Backup operation result including backup path</returns>
        Task<BackupResult> BackupDirectoryAsync(
            string sourceDirectory,
            string backupDirectory,
            IProgress<FileOperationProgress>? progress = null,
            IEnumerable<string>? ignorePatterns = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Restores a directory from a backup
        /// </summary>
        /// <param name="backupPath">Path to the backup directory</param>
        /// <param name="targetDirectory">Directory where backup should be restored</param>
        /// <param name="progress">Progress reporter for the operation</param>
        /// <param name="overwrite">Whether to overwrite existing files</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Restore operation result</returns>
        Task<FileOperationResult> RestoreDirectoryAsync(
            string backupPath,
            string targetDirectory,
            IProgress<FileOperationProgress>? progress = null,
            bool overwrite = true,
            CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Result of a file operation
    /// </summary>
    public class FileOperationResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether the operation was successful
        /// </summary>
        public bool Success { get; set; }

        /// <summary>
        /// Gets or sets the number of files processed
        /// </summary>
        public long FilesProcessed { get; set; }

        /// <summary>
        /// Gets or sets the number of directories processed
        /// </summary>
        public long DirectoriesProcessed { get; set; }

        /// <summary>
        /// Gets or sets the total bytes processed
        /// </summary>
        public long BytesProcessed { get; set; }

        /// <summary>
        /// Gets or sets the error message if operation failed
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the exception that caused the failure
        /// </summary>
        public Exception? Exception { get; set; }

        /// <summary>
        /// Gets or sets the duration of the operation
        /// </summary>
        public TimeSpan Duration { get; set; }

        /// <summary>
        /// Gets or sets any warnings that occurred during the operation
        /// </summary>
        public IList<string> Warnings { get; set; } = new List<string>();
    }

    /// <summary>
    /// Result of a directory size calculation
    /// </summary>
    public class DirectorySizeResult : FileOperationResult
    {
        /// <summary>
        /// Gets or sets the total size in bytes
        /// </summary>
        public long TotalSize { get; set; }

        /// <summary>
        /// Gets or sets the total number of files
        /// </summary>
        public long FileCount { get; set; }

        /// <summary>
        /// Gets or sets the total number of directories
        /// </summary>
        public long DirectoryCount { get; set; }
    }

    /// <summary>
    /// Result of an access validation operation
    /// </summary>
    public class AccessValidationResult
    {
        /// <summary>
        /// Gets or sets a value indicating whether access is valid
        /// </summary>
        public bool HasAccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether read access is available
        /// </summary>
        public bool CanRead { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether write access is available
        /// </summary>
        public bool CanWrite { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the directory exists
        /// </summary>
        public bool DirectoryExists { get; set; }

        /// <summary>
        /// Gets or sets the error message if validation failed
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the exception that occurred during validation
        /// </summary>
        public Exception? Exception { get; set; }
    }

    /// <summary>
    /// Result of a backup operation
    /// </summary>
    public class BackupResult : FileOperationResult
    {
        /// <summary>
        /// Gets or sets the path to the created backup
        /// </summary>
        public string? BackupPath { get; set; }

        /// <summary>
        /// Gets or sets the timestamp when backup was created
        /// </summary>
        public DateTime BackupTimestamp { get; set; }
    }
}