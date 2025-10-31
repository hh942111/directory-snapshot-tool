using System;

namespace DirectorySnapshot.Core.Models
{
    /// <summary>
    /// Represents the progress of a file operation
    /// </summary>
    public class FileOperationProgress
    {
        /// <summary>
        /// Gets or sets the type of operation being performed
        /// </summary>
        public FileOperationType OperationType { get; set; }

        /// <summary>
        /// Gets or sets the current file being processed
        /// </summary>
        public string? CurrentFile { get; set; }

        /// <summary>
        /// Gets or sets the current directory being processed
        /// </summary>
        public string? CurrentDirectory { get; set; }

        /// <summary>
        /// Gets or sets the total number of files to process
        /// </summary>
        public long TotalFiles { get; set; }

        /// <summary>
        /// Gets or sets the number of files processed so far
        /// </summary>
        public long ProcessedFiles { get; set; }

        /// <summary>
        /// Gets or sets the total size of data to process in bytes
        /// </summary>
        public long TotalBytes { get; set; }

        /// <summary>
        /// Gets or sets the number of bytes processed so far
        /// </summary>
        public long ProcessedBytes { get; set; }

        /// <summary>
        /// Gets or sets the total number of directories to process
        /// </summary>
        public long TotalDirectories { get; set; }

        /// <summary>
        /// Gets or sets the number of directories processed so far
        /// </summary>
        public long ProcessedDirectories { get; set; }

        /// <summary>
        /// Gets or sets the current transfer speed in bytes per second
        /// </summary>
        public long BytesPerSecond { get; set; }

        /// <summary>
        /// Gets or sets the estimated time remaining for the operation
        /// </summary>
        public TimeSpan? EstimatedTimeRemaining { get; set; }

        /// <summary>
        /// Gets or sets any error that occurred during the operation
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// Gets or sets the phase of the operation (e.g., "Scanning", "Copying", "Verifying")
        /// </summary>
        public string Phase { get; set; } = string.Empty;

        /// <summary>
        /// Gets the percentage of files completed (0-100)
        /// </summary>
        public double FilePercentComplete => TotalFiles > 0 ? (double)ProcessedFiles / TotalFiles * 100 : 0;

        /// <summary>
        /// Gets the percentage of bytes completed (0-100)
        /// </summary>
        public double BytePercentComplete => TotalBytes > 0 ? (double)ProcessedBytes / TotalBytes * 100 : 0;

        /// <summary>
        /// Gets the overall percentage completed based on bytes processed (0-100)
        /// </summary>
        public double PercentComplete => BytePercentComplete;

        /// <summary>
        /// Gets a value indicating whether the operation has completed
        /// </summary>
        public bool IsCompleted => ProcessedFiles >= TotalFiles && ProcessedBytes >= TotalBytes;

        /// <summary>
        /// Gets a value indicating whether an error has occurred
        /// </summary>
        public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    }

    /// <summary>
    /// Defines the types of file operations
    /// </summary>
    public enum FileOperationType
    {
        /// <summary>
        /// Copying files and directories
        /// </summary>
        Copy,

        /// <summary>
        /// Deleting files and directories
        /// </summary>
        Delete,

        /// <summary>
        /// Calculating directory size
        /// </summary>
        CalculateSize,

        /// <summary>
        /// Creating directory structure
        /// </summary>
        CreateStructure,

        /// <summary>
        /// Validating directory access
        /// </summary>
        ValidateAccess,

        /// <summary>
        /// Calculating file checksums
        /// </summary>
        Checksum,

        /// <summary>
        /// Creating backup
        /// </summary>
        Backup,

        /// <summary>
        /// Restoring from backup
        /// </summary>
        Restore,

        /// <summary>
        /// Scanning files and directories
        /// </summary>
        Scan,

        /// <summary>
        /// Verifying operation results
        /// </summary>
        Verify
    }
}