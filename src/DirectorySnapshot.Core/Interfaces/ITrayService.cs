using System;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces;

/// <summary>
/// Interface for system tray management
/// </summary>
public interface ITrayService
{
    /// <summary>
    /// Event raised when tray icon is clicked
    /// </summary>
    event EventHandler? TrayIconClicked;

    /// <summary>
    /// Event raised when tray icon is double-clicked
    /// </summary>
    event EventHandler? TrayIconDoubleClicked;

    /// <summary>
    /// Event raised when context menu item is clicked
    /// </summary>
    event EventHandler<string>? ContextMenuItemClicked;

    /// <summary>
    /// Initialize the tray service
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Show the tray icon
    /// </summary>
    Task ShowTrayIconAsync();

    /// <summary>
    /// Hide the tray icon
    /// </summary>
    Task HideTrayIconAsync();

    /// <summary>
    /// Update tray icon
    /// </summary>
    /// <param name="iconPath">Path to the icon file</param>
    Task UpdateTrayIconAsync(string iconPath);

    /// <summary>
    /// Update tray tooltip
    /// </summary>
    /// <param name="tooltip">Tooltip text</param>
    Task UpdateTooltipAsync(string tooltip);

    /// <summary>
    /// Show balloon notification
    /// </summary>
    /// <param name="title">Notification title</param>
    /// <param name="message">Notification message</param>
    /// <param name="timeout">Timeout in milliseconds</param>
    Task ShowBalloonNotificationAsync(string title, string message, int timeout = 3000);

    /// <summary>
    /// Check if tray icon is visible
    /// </summary>
    bool IsTrayIconVisible { get; }

    /// <summary>
    /// Dispose resources
    /// </summary>
    void Dispose();
}