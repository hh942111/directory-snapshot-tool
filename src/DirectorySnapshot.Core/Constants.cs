namespace DirectorySnapshot.Core;

/// <summary>
/// Application-wide constants
/// </summary>
public static class Constants
{
    /// <summary>
    /// Default values for configuration
    /// </summary>
    public static class Defaults
    {
        /// <summary>
        /// Default maximum number of snapshots per directory
        /// </summary>
        public const int MaxSnapshots = 50;

        /// <summary>
        /// Default maximum retention period in days
        /// </summary>
        public const int MaxRetentionDays = 90;

        /// <summary>
        /// Default maximum storage usage in gigabytes
        /// </summary>
        public const double MaxStorageGB = 10.0;

        /// <summary>
        /// Default screenshot thumbnail width in pixels
        /// </summary>
        public const int ScreenshotThumbnailWidth = 256;

        /// <summary>
        /// Default save hotkey combination
        /// </summary>
        public const string SaveHotkey = "Ctrl+Alt+S";

        /// <summary>
        /// Default restore hotkey combination
        /// </summary>
        public const string RestoreHotkey = "Ctrl+Alt+R";

        /// <summary>
        /// Default quick save hotkey combination
        /// </summary>
        public const string QuickSaveHotkey = "Ctrl+Alt+Shift+S";

        /// <summary>
        /// Default quick restore hotkey combination
        /// </summary>
        public const string QuickRestoreHotkey = "Ctrl+Alt+Shift+R";
    }

    /// <summary>
    /// File and directory naming constants
    /// </summary>
    public static class FileNames
    {
        /// <summary>
        /// Global configuration file name
        /// </summary>
        public const string GlobalConfig = "config.json";

        /// <summary>
        /// Directory configuration file name
        /// </summary>
        public const string DirectoryConfig = "directory-config.json";

        /// <summary>
        /// Snapshot metadata file name
        /// </summary>
        public const string SnapshotMetadata = "metadata.json";

        /// <summary>
        /// Screenshot thumbnail file name
        /// </summary>
        public const string Screenshot = "screenshot.png";

        /// <summary>
        /// Application log file name
        /// </summary>
        public const string ApplicationLog = "application.log";
    }

    /// <summary>
    /// Directory structure constants
    /// </summary>
    public static class Directories
    {
        /// <summary>
        /// Directory configurations folder name
        /// </summary>
        public const string DirectoriesFolder = "directories";

        /// <summary>
        /// Snapshots folder name
        /// </summary>
        public const string SnapshotsFolder = "snapshots";

        /// <summary>
        /// Files folder name within snapshots
        /// </summary>
        public const string FilesFolder = "files";

        /// <summary>
        /// Logs folder name
        /// </summary>
        public const string LogsFolder = "logs";
    }

    /// <summary>
    /// Performance and validation limits
    /// </summary>
    public static class Limits
    {
        /// <summary>
        /// Maximum title length in characters
        /// </summary>
        public const int MaxTitleLength = 200;

        /// <summary>
        /// Maximum description length in characters
        /// </summary>
        public const int MaxDescriptionLength = 1000;

        /// <summary>
        /// Maximum directory name length in characters
        /// </summary>
        public const int MaxDirectoryNameLength = 100;

        /// <summary>
        /// Maximum UI response time in milliseconds
        /// </summary>
        public const int MaxUIResponseTime = 200;

        /// <summary>
        /// Minimum file size for checksum calculation in bytes (1MB)
        /// </summary>
        public const long MinChecksumFileSize = 1024 * 1024;

        /// <summary>
        /// Progress reporting interval for file operations
        /// </summary>
        public const int ProgressReportingInterval = 100;
    }

    /// <summary>
    /// Application metadata constants
    /// </summary>
    public static class Application
    {
        /// <summary>
        /// Application name
        /// </summary>
        public const string Name = "Windows Directory Snapshot Tool";

        /// <summary>
        /// Application short name
        /// </summary>
        public const string ShortName = "DirectorySnapshot";

        /// <summary>
        /// Current version
        /// </summary>
        public const string Version = "1.0.0";

        /// <summary>
        /// Application data folder name in AppData
        /// </summary>
        public const string AppDataFolderName = "DirectorySnapshot";
    }
}