using System.Drawing;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Information about a display monitor
/// </summary>
public class MonitorInfo
{
    /// <summary>
    /// Gets or sets the zero-based index of the monitor
    /// </summary>
    public int MonitorIndex { get; set; }

    /// <summary>
    /// Gets or sets the bounds of the monitor in virtual screen coordinates
    /// </summary>
    public Rectangle Bounds { get; set; }

    /// <summary>
    /// Gets or sets the working area of the monitor (excluding taskbars, docked windows, etc.)
    /// </summary>
    public Rectangle WorkingArea { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this is the primary monitor
    /// </summary>
    public bool IsPrimary { get; set; }

    /// <summary>
    /// Gets or sets the device name of the monitor
    /// </summary>
    public string? DeviceName { get; set; }
}