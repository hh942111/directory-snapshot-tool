namespace DirectorySnapshot.Core.Enums;

/// <summary>
/// Screenshot capture modes
/// </summary>
public enum ScreenshotMode
{
    /// <summary>
    /// Capture from primary monitor only
    /// </summary>
    PrimaryMonitor = 0,

    /// <summary>
    /// Capture the active window
    /// </summary>
    ActiveWindow = 1,

    /// <summary>
    /// Capture all monitors (full desktop)
    /// </summary>
    FullDesktop = 2
}

/// <summary>
/// Image format options for screenshots
/// </summary>
public enum ImageFormat
{
    /// <summary>
    /// PNG format (lossless)
    /// </summary>
    Png = 0,

    /// <summary>
    /// JPEG format (lossy compression)
    /// </summary>
    Jpeg = 1,

    /// <summary>
    /// BMP format (uncompressed)
    /// </summary>
    Bmp = 2
}

/// <summary>
/// Snapshot operation status
/// </summary>
public enum SnapshotStatus
{
    /// <summary>
    /// Snapshot creation is pending
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Snapshot is being created
    /// </summary>
    Creating = 1,

    /// <summary>
    /// Snapshot creation completed successfully
    /// </summary>
    Created = 2,

    /// <summary>
    /// Snapshot creation failed
    /// </summary>
    Failed = 3,

    /// <summary>
    /// Snapshot has been deleted
    /// </summary>
    Deleted = 4
}

/// <summary>
/// Directory operation status
/// </summary>
public enum DirectoryOperationStatus
{
    /// <summary>
    /// Operation succeeded
    /// </summary>
    Success = 0,

    /// <summary>
    /// Directory not found
    /// </summary>
    DirectoryNotFound = 1,

    /// <summary>
    /// Access denied to directory
    /// </summary>
    AccessDenied = 2,

    /// <summary>
    /// Insufficient disk space
    /// </summary>
    InsufficientSpace = 3,

    /// <summary>
    /// Directory is locked by another process
    /// </summary>
    DirectoryLocked = 4,

    /// <summary>
    /// Unknown error occurred
    /// </summary>
    UnknownError = 5
}