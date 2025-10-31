using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using DirectorySnapshot.Core.Interfaces;

namespace DirectorySnapshot.Infrastructure.Services;

/// <summary>
/// Background service for watching configuration file changes
/// </summary>
public class ConfigurationWatcherService : BackgroundService
{
    private readonly ILogger<ConfigurationWatcherService> _logger;
    private readonly IApplicationConfigService _configService;
    private FileSystemWatcher? _fileWatcher;
    private System.Threading.Timer? _debounceTimer;
    private readonly object _lock = new();
    private const int DebounceDelayMs = 1000; // 1 second debounce

    public ConfigurationWatcherService(
        ILogger<ConfigurationWatcherService> logger,
        IApplicationConfigService configService)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configService = configService ?? throw new ArgumentNullException(nameof(configService));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Wait for configuration service to be ready
            while (!_configService.IsValid && !stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }

            if (stoppingToken.IsCancellationRequested)
                return;

            await StartWatchingConfigurationAsync();

            _logger.LogInformation("Configuration watcher service started");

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
            _logger.LogError(ex, "Error in configuration watcher service");
        }
        finally
        {
            await StopWatchingConfigurationAsync();
        }
    }

    private async Task StartWatchingConfigurationAsync()
    {
        try
        {
            var configPath = _configService.ConfigurationFilePath;
            var configDirectory = Path.GetDirectoryName(configPath);
            var configFileName = Path.GetFileName(configPath);

            if (string.IsNullOrEmpty(configDirectory) || string.IsNullOrEmpty(configFileName))
            {
                _logger.LogWarning("Invalid configuration path: {ConfigPath}", configPath);
                return;
            }

            if (!Directory.Exists(configDirectory))
            {
                _logger.LogWarning("Configuration directory does not exist: {ConfigDirectory}", configDirectory);
                return;
            }

            _fileWatcher = new FileSystemWatcher(configDirectory, configFileName)
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.CreationTime,
                EnableRaisingEvents = true
            };

            _fileWatcher.Changed += OnConfigFileChanged;
            _fileWatcher.Created += OnConfigFileChanged;
            _fileWatcher.Error += OnWatcherError;

            _logger.LogDebug("Started watching configuration file: {ConfigPath}", configPath);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start configuration file watcher");
            throw;
        }
    }

    private async Task StopWatchingConfigurationAsync()
    {
        try
        {
            if (_fileWatcher != null)
            {
                _fileWatcher.EnableRaisingEvents = false;
                _fileWatcher.Changed -= OnConfigFileChanged;
                _fileWatcher.Created -= OnConfigFileChanged;
                _fileWatcher.Error -= OnWatcherError;
                _fileWatcher.Dispose();
                _fileWatcher = null;
            }

            _debounceTimer?.Dispose();
            _debounceTimer = null;

            _logger.LogDebug("Stopped watching configuration file");
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error stopping configuration file watcher");
        }
    }

    private void OnConfigFileChanged(object sender, FileSystemEventArgs e)
    {
        try
        {
            lock (_lock)
            {
                // Dispose previous timer if exists
                _debounceTimer?.Dispose();

                // Create new debounce timer
                _debounceTimer = new System.Threading.Timer(
                    async _ => await ReloadConfigurationAsync(),
                    null,
                    DebounceDelayMs,
                    Timeout.Infinite);
            }

            _logger.LogDebug("Configuration file change detected: {ChangeType} - {FullPath}",
                e.ChangeType, e.FullPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling configuration file change");
        }
    }

    private void OnWatcherError(object sender, ErrorEventArgs e)
    {
        _logger.LogError(e.GetException(), "File system watcher error");

        // Try to restart the watcher
        Task.Run(async () =>
        {
            try
            {
                await Task.Delay(5000); // Wait 5 seconds before retry
                await StopWatchingConfigurationAsync();
                await StartWatchingConfigurationAsync();
                _logger.LogInformation("Configuration watcher restarted after error");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to restart configuration watcher");
            }
        });
    }

    private async Task ReloadConfigurationAsync()
    {
        try
        {
            _logger.LogDebug("Reloading configuration due to file change");

            // Wait a bit to ensure file is completely written
            await Task.Delay(500);

            // Reload configuration
            var success = await _configService.LoadConfigurationAsync();
            if (success)
            {
                // Validate the new configuration
                var validationResult = await _configService.ValidateConfigurationAsync();
                if (validationResult.IsValid)
                {
                    _logger.LogInformation("Configuration reloaded successfully");

                    // Log warnings if any
                    if (validationResult.Warnings.Length > 0)
                    {
                        _logger.LogWarning("Configuration validation warnings: {Warnings}",
                            string.Join(", ", validationResult.Warnings));
                    }
                }
                else
                {
                    _logger.LogError("Configuration validation failed after reload: {Errors}",
                        string.Join(", ", validationResult.Errors));
                }
            }
            else
            {
                _logger.LogError("Failed to reload configuration");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reloading configuration");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Stopping configuration watcher service");

        await StopWatchingConfigurationAsync();
        await base.StopAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _fileWatcher?.Dispose();
        _debounceTimer?.Dispose();
        base.Dispose();
    }
}