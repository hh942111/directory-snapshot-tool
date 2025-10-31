using System;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Desktop.Services;

/// <summary>
/// Example implementation showing how to integrate SystemTrayService into your application.
/// This class demonstrates proper initialization, event handling, and resource management.
///
/// NOTE: This is an example class and should be adapted to your specific application architecture.
/// Remove this file after implementing the integration in your actual application classes.
/// </summary>
public class SystemTrayServiceUsageExample : IDisposable
{
    private readonly ISystemTrayService _systemTrayService;
    private readonly ISnapshotService _snapshotService;
    private readonly ILogger<SystemTrayServiceUsageExample> _logger;
    private bool _disposed;

    public SystemTrayServiceUsageExample(
        ISystemTrayService systemTrayService,
        ISnapshotService snapshotService,
        ILogger<SystemTrayServiceUsageExample> logger)
    {
        _systemTrayService = systemTrayService ?? throw new ArgumentNullException(nameof(systemTrayService));
        _snapshotService = snapshotService ?? throw new ArgumentNullException(nameof(snapshotService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Initializes the system tray integration with proper event wiring.
    /// Call this method during application startup.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            _logger.LogInformation("Initializing system tray integration");

            // Subscribe to system tray events
            _systemTrayService.ShowMainWindowRequested += OnShowMainWindowRequested;
            _systemTrayService.HideMainWindowRequested += OnHideMainWindowRequested;
            _systemTrayService.CreateSnapshotRequested += OnCreateSnapshotRequested;
            _systemTrayService.RestoreSnapshotRequested += OnRestoreSnapshotRequested;
            _systemTrayService.SettingsRequested += OnSettingsRequested;
            _systemTrayService.ExitApplicationRequested += OnExitApplicationRequested;

            // Initialize the service
            await _systemTrayService.InitializeAsync();

            // Show the tray icon
            _systemTrayService.ShowTrayIcon();

            // Set initial state
            _systemTrayService.UpdateTooltip("Directory Snapshot - Ready");
            _systemTrayService.UpdateContextMenu(
                canCreateSnapshot: true,
                canRestoreSnapshot: true,
                isMainWindowVisible: true); // Adjust based on your actual window state

            _logger.LogInformation("System tray integration initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize system tray integration");
            throw;
        }
    }

    /// <summary>
    /// Example of how to handle theme changes in your application.
    /// </summary>
    public void OnThemeChanged(bool isDarkTheme)
    {
        try
        {
            _systemTrayService.SetThemeIcon(isDarkTheme);
            _logger.LogDebug("System tray theme updated to {Theme}", isDarkTheme ? "dark" : "light");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update system tray theme");
        }
    }

    /// <summary>
    /// Example of how to show progress during operations.
    /// </summary>
    public async Task PerformLongRunningOperationAsync()
    {
        try
        {
            _systemTrayService.ShowNotification(
                "Operation Started",
                "Long running operation has begun...",
                NotificationType.Info);

            for (int i = 0; i <= 100; i += 10)
            {
                await Task.Delay(100); // Simulate work

                _systemTrayService.ShowProgressNotification(
                    "Processing",
                    "Operation in progress",
                    i);
            }

            _systemTrayService.ShowNotification(
                "Operation Complete",
                "The operation has finished successfully!",
                NotificationType.Success);

            _systemTrayService.UpdateTrayIcon(isActive: false); // Reset to normal state
        }
        catch (Exception ex)
        {
            _systemTrayService.ShowNotification(
                "Operation Failed",
                "The operation encountered an error.",
                NotificationType.Error);

            _logger.LogError(ex, "Long running operation failed");
        }
    }

    #region Event Handlers

    /// <summary>
    /// Handles request to show the main window.
    /// Integrate with your window management logic.
    /// </summary>
    private void OnShowMainWindowRequested(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogDebug("Show main window requested from system tray");

            // TODO: Implement your window showing logic here
            // Example:
            // Application.Current.MainWindow?.Show();
            // Application.Current.MainWindow?.Activate();

            // Update context menu to reflect new state
            _systemTrayService.UpdateContextMenu(
                canCreateSnapshot: true,
                canRestoreSnapshot: true,
                isMainWindowVisible: true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to show main window");
        }
    }

    /// <summary>
    /// Handles request to hide the main window.
    /// </summary>
    private void OnHideMainWindowRequested(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogDebug("Hide main window requested from system tray");

            // TODO: Implement your window hiding logic here
            // Example:
            // Application.Current.MainWindow?.Hide();

            // Update context menu to reflect new state
            _systemTrayService.UpdateContextMenu(
                canCreateSnapshot: true,
                canRestoreSnapshot: true,
                isMainWindowVisible: false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to hide main window");
        }
    }

    /// <summary>
    /// Handles request to create a snapshot from the tray menu.
    /// </summary>
    private async void OnCreateSnapshotRequested(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogDebug("Create snapshot requested from system tray");

            _systemTrayService.ShowNotification(
                "Creating Snapshot",
                "Starting snapshot creation...",
                NotificationType.Info);

            // TODO: Implement your snapshot creation logic here
            // Example:
            // var directoryId = GetCurrentDirectoryId(); // Your logic to get directory ID
            // var result = await _snapshotService.CreateQuickSnapshotAsync(directoryId);
            //
            // if (result.Success)
            // {
            //     _systemTrayService.ShowNotification(
            //         "Snapshot Created",
            //         $"Snapshot '{result.Snapshot?.Title}' created successfully!",
            //         NotificationType.Success);
            // }
            // else
            // {
            //     _systemTrayService.ShowNotification(
            //         "Snapshot Failed",
            //         result.ErrorMessage ?? "Unknown error occurred",
            //         NotificationType.Error);
            // }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create snapshot from tray");
            _systemTrayService.ShowNotification(
                "Snapshot Failed",
                "An error occurred while creating the snapshot.",
                NotificationType.Error);
        }
    }

    /// <summary>
    /// Handles request to restore a snapshot from the tray menu.
    /// </summary>
    private async void OnRestoreSnapshotRequested(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogDebug("Restore snapshot requested from system tray");

            // TODO: Implement your snapshot restoration logic here
            // Example: Show a dialog to select which snapshot to restore
            // or restore the most recent snapshot automatically

            _systemTrayService.ShowNotification(
                "Restore Snapshot",
                "Please select a snapshot to restore from the main window.",
                NotificationType.Info);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to handle restore snapshot request");
        }
    }

    /// <summary>
    /// Handles request to open settings from the tray menu.
    /// </summary>
    private void OnSettingsRequested(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogDebug("Settings requested from system tray");

            // TODO: Implement your settings dialog opening logic here
            // Example:
            // var settingsWindow = new SettingsWindow();
            // settingsWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to open settings from tray");
        }
    }

    /// <summary>
    /// Handles request to exit the application from the tray menu.
    /// </summary>
    private void OnExitApplicationRequested(object? sender, EventArgs e)
    {
        try
        {
            _logger.LogDebug("Exit application requested from system tray");

            // TODO: Implement your application shutdown logic here
            // Example:
            // Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to exit application from tray");
        }
    }

    #endregion

    #region IDisposable Implementation

    /// <summary>
    /// Releases all resources used by this example class.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
            return;

        try
        {
            // Unsubscribe from events to prevent memory leaks
            if (_systemTrayService != null)
            {
                _systemTrayService.ShowMainWindowRequested -= OnShowMainWindowRequested;
                _systemTrayService.HideMainWindowRequested -= OnHideMainWindowRequested;
                _systemTrayService.CreateSnapshotRequested -= OnCreateSnapshotRequested;
                _systemTrayService.RestoreSnapshotRequested -= OnRestoreSnapshotRequested;
                _systemTrayService.SettingsRequested -= OnSettingsRequested;
                _systemTrayService.ExitApplicationRequested -= OnExitApplicationRequested;
            }

            _disposed = true;
            _logger.LogDebug("SystemTrayServiceUsageExample disposed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during SystemTrayServiceUsageExample disposal");
        }
    }

    #endregion
}