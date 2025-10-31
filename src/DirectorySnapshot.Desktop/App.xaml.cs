using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using DirectorySnapshot.Desktop.ViewModels;
using DirectorySnapshot.Desktop.Views;
using DirectorySnapshot.Infrastructure.Services;
using DirectorySnapshot.Infrastructure.Hotkeys;
using DirectorySnapshot.Core.Interfaces;
using AutoUpdaterDotNET;

namespace DirectorySnapshot.Desktop;

/// <summary>
/// Application startup class with complete lifecycle management
/// </summary>
public partial class App : Application
{
    #region Fields and Properties

    private IHost? _host;
    private ILogger<App>? _logger;
    private Mutex? _singleInstanceMutex;
    private ITrayService? _trayService;
    private IHotkeyService? _hotkeyService;
    private IApplicationConfigService? _configService;
    private bool _isExiting;
    private readonly string _mutexName = "DirectorySnapshot_SingleInstance_Mutex";
    private readonly string _appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DirectorySnapshot");
    private readonly Stopwatch _startupStopwatch = new();

    /// <summary>
    /// Gets the startup arguments
    /// </summary>
    public static string[] StartupArgs { get; private set; } = Array.Empty<string>();

    /// <summary>
    /// Gets whether the application is running in debug mode
    /// </summary>
    public static bool IsDebugMode { get; private set; }

    /// <summary>
    /// Gets the service provider for dependency injection
    /// </summary>
    public IServiceProvider? ServiceProvider => _host?.Services;

    #endregion

    #region Application Lifecycle

    /// <summary>
    /// Application startup event handler
    /// </summary>
    private async void Application_Startup(object sender, StartupEventArgs e)
    {
        _startupStopwatch.Start();
        StartupArgs = e.Args;

        try
        {
            // Check for single instance
            if (!CheckSingleInstance())
            {
                Current.Shutdown(1);
                return;
            }

            // Setup early logging
            SetupEarlyLogging();

            // Process startup arguments
            ProcessStartupArguments(e.Args);

            // Create and start host
            _host = CreateHostBuilder(e.Args).Build();
            await _host.StartAsync();

            _logger = _host.Services.GetRequiredService<ILogger<App>>();
            _logger.LogInformation("Application started in {ElapsedMs}ms", _startupStopwatch.ElapsedMilliseconds);

            // Initialize services
            await InitializeServicesAsync();

            // Show main window or start minimized based on settings
            await ShowMainWindowAsync();

            _startupStopwatch.Stop();
            _logger.LogInformation("Application startup completed in {ElapsedMs}ms", _startupStopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            HandleStartupError(ex);
        }
    }

    /// <summary>
    /// Application exit event handler
    /// </summary>
    private async void Application_Exit(object sender, ExitEventArgs e)
    {
        if (_isExiting) return;
        _isExiting = true;

        try
        {
            _logger?.LogInformation("Application shutting down...");

            // Cleanup services
            await CleanupServicesAsync();

            // Stop and dispose host
            if (_host != null)
            {
                await _host.StopAsync(TimeSpan.FromSeconds(5));
                _host.Dispose();
            }

            // Release mutex
            _singleInstanceMutex?.ReleaseMutex();
            _singleInstanceMutex?.Dispose();

            _logger?.LogInformation("Application shutdown completed");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during application shutdown");
        }
    }

    #endregion

    #region Exception Handling

    /// <summary>
    /// Global exception handler for unhandled exceptions
    /// </summary>
    private void Application_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        try
        {
            _logger?.LogError(e.Exception, "Unhandled exception occurred");

            var result = MessageBox.Show(
                $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nWould you like to continue running the application?",
                "Unexpected Error",
                MessageBoxButton.YesNo,
                MessageBoxImage.Error);

            if (result == MessageBoxResult.Yes)
            {
                e.Handled = true;
            }
            else
            {
                Current.Shutdown(1);
            }
        }
        catch
        {
            // Last resort - prevent infinite loop
            Current.Shutdown(1);
        }
    }

    #endregion

    #region Host Configuration

    /// <summary>
    /// Creates the application host builder with all services configured
    /// </summary>
    private static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .UseSerilog()
            .ConfigureAppConfiguration((context, config) =>
            {
                var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DirectorySnapshot");
                Directory.CreateDirectory(appDataPath);

                config.SetBasePath(appDataPath);
                config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
                config.AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true);
                config.AddEnvironmentVariables("DIRSNAPSHOT_");
                config.AddCommandLine(args);
            })
            .ConfigureServices((context, services) =>
            {
                ConfigureServices(services, context.Configuration);
            });

    /// <summary>
    /// Configure all application services
    /// </summary>
    private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // ViewModels
        services.AddTransient<MainWindowViewModel>();

        // Views
        services.AddTransient<MainWindow>();

        // Application Services
        services.AddScoped<ISnapshotService, SnapshotService>();
        services.AddScoped<IDirectoryService, DirectoryService>();
        services.AddScoped<ICompressionService, CompressionService>();
        services.AddScoped<IHashService, HashService>();

        // Infrastructure Services
        services.AddSingleton<IFileSystemService, FileSystemService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ITrayService, TrayService>();
        services.AddSingleton<IHotkeyService, GlobalHotkeyService>();
        services.AddSingleton<IApplicationConfigService, ApplicationConfigService>();

        // Performance Monitoring
        services.AddSingleton<IPerformanceMonitoringService, PerformanceMonitoringService>();

        // Background Services
        services.AddHostedService<ApplicationUpdateService>();
        services.AddHostedService<ConfigurationWatcherService>();
    }

    #endregion

    #region Initialization

    /// <summary>
    /// Check if another instance is already running
    /// </summary>
    private bool CheckSingleInstance()
    {
        bool createdNew;
        _singleInstanceMutex = new Mutex(true, _mutexName, out createdNew);

        if (!createdNew)
        {
            // Another instance is running, try to activate it
            MessageBox.Show("Directory Snapshot is already running.", "Already Running", MessageBoxButton.OK, MessageBoxImage.Information);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Setup early logging before host is created
    /// </summary>
    private void SetupEarlyLogging()
    {
        Directory.CreateDirectory(_appDataPath);
        var logPath = Path.Combine(_appDataPath, "logs", "app-.log");

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console()
            .WriteTo.Debug()
            .WriteTo.File(logPath,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                shared: true)
            .CreateLogger();
    }

    /// <summary>
    /// Process startup arguments
    /// </summary>
    private void ProcessStartupArguments(string[] args)
    {
        IsDebugMode = args.Contains("--debug") || Debugger.IsAttached;

        var argDict = new Dictionary<string, string>();
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i].StartsWith("--") && i + 1 < args.Length)
            {
                argDict[args[i][2..]] = args[i + 1];
            }
        }

        // Set logging level based on arguments
        if (argDict.ContainsKey("loglevel"))
        {
            Enum.TryParse<Serilog.Events.LogEventLevel>(argDict["loglevel"], true, out var level);
            Log.Logger = Log.Logger.ForContext("MinimumLevel", level);
        }
    }

    /// <summary>
    /// Initialize all application services
    /// </summary>
    private async Task InitializeServicesAsync()
    {
        _configService = _host!.Services.GetRequiredService<IApplicationConfigService>();
        _trayService = _host.Services.GetRequiredService<ITrayService>();
        _hotkeyService = _host.Services.GetRequiredService<IHotkeyService>();

        // Load configuration
        await _configService.LoadConfigurationAsync();
        var validationResult = await _configService.ValidateConfigurationAsync();
        if (!validationResult.IsValid)
        {
            _logger?.LogWarning("Configuration validation failed: {Errors}", string.Join(", ", validationResult.Errors));
        }

        // Initialize tray service
        await _trayService.InitializeAsync();
        _trayService.TrayIconClicked += OnTrayIconClicked;
        _trayService.TrayIconDoubleClicked += OnTrayIconDoubleClicked;
        _trayService.ContextMenuItemClicked += OnTrayContextMenuItemClicked;

        if (_configService.GetValue("ShowTrayIcon", true))
        {
            await _trayService.ShowTrayIconAsync();
        }

        // Register global hotkeys
        await RegisterGlobalHotkeysAsync();

        // Check for updates if enabled
        if (_configService.GetValue("CheckForUpdates", true))
        {
            CheckForUpdates();
        }
    }

    /// <summary>
    /// Register global hotkeys from configuration
    /// </summary>
    private async Task RegisterGlobalHotkeysAsync()
    {
        try
        {
            var hotkeyConfig = _configService!.GetValue("GlobalHotkeys", new Dictionary<string, object>());

            // Register default hotkeys if none configured
            if (!hotkeyConfig.Any())
            {
                await _hotkeyService!.RegisterHotkeyAsync(
                    "ShowHide",
                    ModifierKeys.Control | ModifierKeys.Alt,
                    VirtualKey.S,
                    () => Dispatcher.BeginInvoke(ToggleMainWindow));
            }

            _logger?.LogInformation("Global hotkeys registered successfully");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to register global hotkeys");
        }
    }

    /// <summary>
    /// Show main window or start minimized
    /// </summary>
    private async Task ShowMainWindowAsync()
    {
        var mainWindow = _host!.Services.GetRequiredService<MainWindow>();
        var startMinimized = _configService!.GetValue("StartMinimized", false) || StartupArgs.Contains("--minimized");

        if (!startMinimized)
        {
            mainWindow.Show();
            mainWindow.Activate();
        }
        else
        {
            mainWindow.WindowState = WindowState.Minimized;
            mainWindow.ShowInTaskbar = false;
        }

        await Task.CompletedTask;
    }

    #endregion

    #region Event Handlers

    /// <summary>
    /// Handle tray icon click
    /// </summary>
    private void OnTrayIconClicked(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(ToggleMainWindow);
    }

    /// <summary>
    /// Handle tray icon double click
    /// </summary>
    private void OnTrayIconDoubleClicked(object? sender, EventArgs e)
    {
        Dispatcher.BeginInvoke(ShowMainWindow);
    }

    /// <summary>
    /// Handle tray context menu item click
    /// </summary>
    private void OnTrayContextMenuItemClicked(object? sender, string item)
    {
        Dispatcher.BeginInvoke(() =>
        {
            switch (item)
            {
                case "Show":
                    ShowMainWindow();
                    break;
                case "Settings":
                    // TODO: Show settings window
                    break;
                case "Exit":
                    Current.Shutdown();
                    break;
            }
        });
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Toggle main window visibility
    /// </summary>
    private void ToggleMainWindow()
    {
        var mainWindow = _host?.Services.GetService<MainWindow>();
        if (mainWindow != null)
        {
            if (mainWindow.IsVisible && mainWindow.WindowState != WindowState.Minimized)
            {
                mainWindow.Hide();
            }
            else
            {
                ShowMainWindow();
            }
        }
    }

    /// <summary>
    /// Show main window
    /// </summary>
    private void ShowMainWindow()
    {
        var mainWindow = _host?.Services.GetService<MainWindow>();
        if (mainWindow != null)
        {
            mainWindow.Show();
            mainWindow.WindowState = WindowState.Normal;
            mainWindow.Activate();
        }
    }

    /// <summary>
    /// Handle startup errors
    /// </summary>
    private void HandleStartupError(Exception ex)
    {
        var message = $"Failed to start application: {ex.Message}";

        if (_logger != null)
        {
            _logger.LogCritical(ex, "Application startup failed");
        }
        else
        {
            // Fallback logging
            File.WriteAllText(Path.Combine(_appDataPath, "startup_error.log"),
                $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}\n{ex}");
        }

        MessageBox.Show(message, "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
        Current.Shutdown(1);
    }

    /// <summary>
    /// Check for application updates
    /// </summary>
    private void CheckForUpdates()
    {
        try
        {
            // Configure AutoUpdater
            AutoUpdater.Start("https://your-update-server.com/version.xml");
            AutoUpdater.CheckForUpdateEvent += AutoUpdaterOnCheckForUpdateEvent;
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Failed to check for updates");
        }
    }

    /// <summary>
    /// Handle update check result
    /// </summary>
    private void AutoUpdaterOnCheckForUpdateEvent(UpdateInfoEventArgs args)
    {
        if (args != null)
        {
            if (args.IsUpdateAvailable)
            {
                _logger?.LogInformation("Update available: {Version}", args.CurrentVersion);
                // Handle update notification
            }
            else
            {
                _logger?.LogDebug("No updates available");
            }
        }
    }

    /// <summary>
    /// Cleanup services during shutdown
    /// </summary>
    private async Task CleanupServicesAsync()
    {
        try
        {
            // Unregister hotkeys
            if (_hotkeyService != null)
            {
                await _hotkeyService.UnregisterAllHotkeysAsync();
            }

            // Hide tray icon
            if (_trayService != null)
            {
                await _trayService.HideTrayIconAsync();
                _trayService.Dispose();
            }

            // Save configuration
            if (_configService != null)
            {
                await _configService.SaveConfigurationAsync();
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error during service cleanup");
        }
    }

    #endregion
}