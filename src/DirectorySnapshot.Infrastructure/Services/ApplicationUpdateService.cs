using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using DirectorySnapshot.Core.Interfaces;
using AutoUpdaterDotNET;

namespace DirectorySnapshot.Infrastructure.Services;

/// <summary>
/// Background service for handling application updates
/// </summary>
public class ApplicationUpdateService : BackgroundService
{
    private readonly ILogger<ApplicationUpdateService> _logger;
    private readonly IApplicationConfigService _configService;
    private System.Threading.Timer? _updateCheckTimer;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(4); // Check every 4 hours

    public ApplicationUpdateService(
        ILogger<ApplicationUpdateService> logger,
        IApplicationConfigService configService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configService = configService ?? throw new ArgumentNullException(nameof(configService));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Wait for configuration to be loaded
            while (!_configService.IsValid && !stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }

            if (stoppingToken.IsCancellationRequested)
                return;

            // Check if auto-update is enabled
            if (!_configService.GetValue("CheckForUpdates", true))
            {
                _logger.LogInformation("Auto-update is disabled");
                return;
            }

            // Configure AutoUpdater
            ConfigureAutoUpdater();

            // Start periodic update checks
            _updateCheckTimer = new System.Threading.Timer(
                CheckForUpdatesCallback,
                null,
                TimeSpan.FromMinutes(5), // First check after 5 minutes
                _checkInterval
            );

            _logger.LogInformation("Application update service started");

            // Keep the service running
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal when cancellation is requested
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in application update service");
        }
        finally
        {
            _updateCheckTimer?.Dispose();
        }
    }

    private void ConfigureAutoUpdater()
    {
        try
        {
            // Get update server URL from configuration
            var updateUrl = _configService.GetValue("UpdateServerUrl", "");
            if (string.IsNullOrEmpty(updateUrl))
            {
                _logger.LogWarning("Update server URL not configured");
                return;
            }

            // Configure AutoUpdater settings
            AutoUpdater.ApplicationExitEvent += AutoUpdater_ApplicationExitEvent;
            AutoUpdater.CheckForUpdateEvent += AutoUpdater_CheckForUpdateEvent;

            // Set update mode based on configuration
            var silentUpdate = _configService.GetValue("SilentUpdate", false);
            AutoUpdater.ShowSkipButton = !silentUpdate;
            AutoUpdater.ShowRemindLaterButton = !silentUpdate;

            // Set mandatory update if configured
            var mandatoryUpdate = _configService.GetValue("MandatoryUpdate", false);
            AutoUpdater.Mandatory = mandatoryUpdate;

            // Set update mode
            var updateMode = _configService.GetValue("UpdateMode", "Normal");
            switch (updateMode.ToLowerInvariant())
            {
                case "silent":
                    AutoUpdater.ShowSkipButton = false;
                    AutoUpdater.ShowRemindLaterButton = false;
                    break;
                case "forced":
                    AutoUpdater.Mandatory = true;
                    AutoUpdater.ShowSkipButton = false;
                    AutoUpdater.ShowRemindLaterButton = false;
                    break;
            }

            _logger.LogDebug("AutoUpdater configured with URL: {UpdateUrl}", updateUrl);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to configure AutoUpdater");
        }
    }

    private async void CheckForUpdatesCallback(object? state)
    {
        try
        {
            await CheckForUpdatesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during scheduled update check");
        }
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            var updateUrl = _configService.GetValue("UpdateServerUrl", "");
            if (string.IsNullOrEmpty(updateUrl))
            {
                return;
            }

            _logger.LogDebug("Checking for updates from: {UpdateUrl}", updateUrl);

            await Task.Run(() =>
            {
                AutoUpdater.Start(updateUrl);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to check for updates");
        }
    }

    private void AutoUpdater_CheckForUpdateEvent(UpdateInfoEventArgs args)
    {
        try
        {
            if (args.Error != null)
            {
                _logger.LogError(args.Error, "Error checking for updates");
                return;
            }

            if (args.IsUpdateAvailable)
            {
                _logger.LogInformation("Update available: Version {CurrentVersion} -> {InstalledVersion}",
                    args.CurrentVersion, args.InstalledVersion);

                // Log update details
                if (!string.IsNullOrEmpty(args.ChangelogURL))
                {
                    _logger.LogDebug("Changelog URL: {ChangelogUrl}", args.ChangelogURL);
                }

                // Handle auto-install if configured
                var autoInstall = _configService.GetValue("AutoInstallUpdates", false);
                if (autoInstall)
                {
                    _logger.LogInformation("Auto-installing update");
                    // AutoUpdater will handle the installation
                }
            }
            else
            {
                _logger.LogDebug("No updates available. Current version: {CurrentVersion}", args.CurrentVersion);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling update check result");
        }
    }

    private void AutoUpdater_ApplicationExitEvent()
    {
        try
        {
            _logger.LogInformation("Application exit requested by updater");

            // Save any pending configuration
            _configService.SaveConfigurationAsync().Wait(TimeSpan.FromSeconds(5));

            // Signal application to close
            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                System.Windows.Application.Current.Shutdown();
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during application exit for update");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping application update service");

        _updateCheckTimer?.Dispose();

        // Unsubscribe from events
        AutoUpdater.ApplicationExitEvent -= AutoUpdater_ApplicationExitEvent;
        AutoUpdater.CheckForUpdateEvent -= AutoUpdater_CheckForUpdateEvent;

        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _updateCheckTimer?.Dispose();
        base.Dispose();
    }
}