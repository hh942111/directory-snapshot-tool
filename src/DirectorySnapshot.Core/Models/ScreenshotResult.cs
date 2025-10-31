using System;
using System.Drawing;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Result of a screenshot capture operation
/// </summary>
public class ScreenshotResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the screenshot capture was successful
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets the captured screenshot bitmap
    /// </summary>
    public Bitmap? Screenshot { get; set; }

    /// <summary>
    /// Gets or sets the file path where the screenshot was saved
    /// </summary>
    public string? FilePath { get; set; }

    /// <summary>
    /// Gets or sets the area that was captured
    /// </summary>
    public Rectangle CaptureArea { get; set; }

    /// <summary>
    /// Gets or sets the error message if the operation failed
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets the exception that occurred during the operation
    /// </summary>
    public Exception? Exception { get; set; }
}