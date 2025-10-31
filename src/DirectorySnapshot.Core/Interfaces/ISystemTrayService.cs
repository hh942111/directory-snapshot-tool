using System;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces;

/// <summary>
/// Defines the contract for system tray service functionality.
/// Provides comprehensive system tray management including icon display,
/// context menus, notifications, and window state management.
/// </summary>
public interface ISystemTrayService : IDisposable
{
    /// <summary>
    /// Event fired when the user requests to show the main window.
    /// </summary>
    event EventHandler? ShowMainWindowRequested;

    /// <summary>
    /// Event fired when the user requests to hide the main window.
    /// </summary>
    event EventHandler? HideMainWindowRequested;

    /// <summary>
    /// Event fired when the user requests to create a snapshot via tray menu.
    /// </summary>
    event EventHandler? CreateSnapshotRequested;

    /// <summary>
    /// Event fired when the user requests to restore a snapshot via tray menu.
    /// </summary>
    event EventHandler? RestoreSnapshotRequested;

    /// <summary>
    /// Event fired when the user requests to open settings via tray menu.
    /// </summary>
    event EventHandler? SettingsRequested;

    /// <summary>
    /// Event fired when the user requests to exit the application via tray menu.
    /// </summary>
    event EventHandler? ExitApplicationRequested;

    /// <summary>
    /// Gets a value indicating whether the system tray icon is currently visible.
    /// </summary>
    bool IsVisible { get; }

    /// <summary>
    /// Gets a value indicating whether notifications are currently enabled.
    /// </summary>
    bool NotificationsEnabled { get; set; }

    /// <summary>
    /// Initializes the system tray service and displays the tray icon.
    /// </summary>
    /// <returns>A task that represents the asynchronous initialization operation.</returns>
    Task InitializeAsync();

    /// <summary>
    /// Shows the system tray icon if it's not already visible.
    /// </summary>
    void ShowTrayIcon();

    /// <summary>
    /// Hides the system tray icon.
    /// </summary>
    void HideTrayIcon();

    /// <summary>
    /// Updates the tray icon to reflect the current application state.
    /// </summary>
    /// <param name="isActive">Indicates whether the application is in an active state.</param>
    /// <param name="progress">Optional progress value between 0 and 100 for progress indication.</param>
    void UpdateTrayIcon(bool isActive, int? progress = null);

    /// <summary>
    /// Shows a balloon notification with the specified title and message.
    /// </summary>
    /// <param name="title">The notification title.</param>
    /// <param name="message">The notification message.</param>
    /// <param name="notificationType">The type of notification (Info, Warning, Error).</param>
    /// <param name="timeoutMs">The notification display timeout in milliseconds.</param>
    void ShowNotification(string title, string message, NotificationType notificationType = NotificationType.Info, int timeoutMs = 3000);

    /// <summary>
    /// Shows a progress notification with a progress bar.
    /// </summary>
    /// <param name="title">The notification title.</param>
    /// <param name="message">The notification message.</param>
    /// <param name="progress">The progress value between 0 and 100.</param>
    void ShowProgressNotification(string title, string message, int progress);

    /// <summary>
    /// Hides any currently displayed notification.
    /// </summary>
    void HideNotification();

    /// <summary>
    /// Updates the tray icon tooltip text.
    /// </summary>
    /// <param name="tooltipText">The new tooltip text.</param>
    void UpdateTooltip(string tooltipText);

    /// <summary>
    /// Sets the tray icon based on the current theme.
    /// </summary>
    /// <param name="isDarkTheme">Indicates whether the dark theme is active.</param>
    void SetThemeIcon(bool isDarkTheme);

    /// <summary>
    /// Updates the context menu items based on the current application state.
    /// </summary>
    /// <param name="canCreateSnapshot">Indicates whether snapshot creation is available.</param>
    /// <param name="canRestoreSnapshot">Indicates whether snapshot restoration is available.</param>
    /// <param name="isMainWindowVisible">Indicates whether the main window is currently visible.</param>
    void UpdateContextMenu(bool canCreateSnapshot, bool canRestoreSnapshot, bool isMainWindowVisible);

    /// <summary>
    /// Enables or disables the entire system tray functionality.
    /// </summary>
    /// <param name="enabled">True to enable, false to disable.</param>
    void SetEnabled(bool enabled);
}

/// <summary>
/// Defines the types of notifications that can be displayed.
/// </summary>
public enum NotificationType
{
    /// <summary>
    /// Informational notification.
    /// </summary>
    Info,

    /// <summary>
    /// Warning notification.
    /// </summary>
    Warning,

    /// <summary>
    /// Error notification.
    /// </summary>
    Error,

    /// <summary>
    /// Success notification.
    /// </summary>
    Success
}