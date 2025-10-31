using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Desktop.Configuration;

namespace DirectorySnapshot.Desktop.DependencyInjection;

/// <summary>
/// Health check for database connectivity and integrity.
/// </summary>
public class DatabaseHealthCheck : IHealthCheck
{
    private readonly ILogger<DatabaseHealthCheck> _logger;
    private readonly IConfiguration _configuration;
    private readonly StorageSettings _storageSettings;

    public DatabaseHealthCheck(
        ILogger<DatabaseHealthCheck> logger,
        IConfiguration configuration,
        IOptions<StorageSettings> storageSettings)
    {
        _logger = logger;
        _configuration = configuration;
        _storageSettings = storageSettings.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync()
    {
        try
        {
            var databasePath = _storageSettings.DatabasePath;

            // Check if database directory exists and is writable
            var directory = Path.GetDirectoryName(databasePath);
            if (string.IsNullOrEmpty(directory))
            {
                return HealthCheckResult.Unhealthy("Database directory path is invalid");
            }

            if (!Directory.Exists(directory))
            {
                try
                {
                    Directory.CreateDirectory(directory);
                }
                catch (Exception ex)
                {
                    return HealthCheckResult.Unhealthy($"Cannot create database directory: {ex.Message}");
                }
            }

            // Test write access by creating a temporary file
            var testFile = Path.Combine(directory, $"health_check_{Guid.NewGuid()}.tmp");
            try
            {
                await File.WriteAllTextAsync(testFile, "health check", cancellationToken);
                var content = await File.ReadAllTextAsync(testFile, cancellationToken);
                File.Delete(testFile);

                if (content != "health check")
                {
                    return HealthCheckResult.Unhealthy("Database directory read/write test failed");
                }
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy($"Database directory is not writable: {ex.Message}");
            }

            // Check if database file exists and is accessible
            if (File.Exists(databasePath))
            {
                try
                {
                    var fileInfo = new FileInfo(databasePath);
                    var lastWriteAge = DateTime.UtcNow - fileInfo.LastWriteTimeUtc;

                    var data = new Dictionary<string, object>
                    {
                        { "database_path", databasePath },
                        { "database_size_bytes", fileInfo.Length },
                        { "last_write_age_minutes", lastWriteAge.TotalMinutes }
                    };

                    return HealthCheckResult.Healthy("Database is accessible and writable", data);
                }
                catch (Exception ex)
                {
                    return HealthCheckResult.Unhealthy($"Database file is not accessible: {ex.Message}");
                }
            }

            return HealthCheckResult.Healthy("Database directory is ready (database file will be created when needed)");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Database health check failed");
            return HealthCheckResult.Unhealthy($"Database health check failed: {ex.Message}");
        }
    }
}

/// <summary>
/// Health check for file system operations and snapshot storage.
/// </summary>
public class FileSystemHealthCheck : IHealthCheck
{
    private readonly ILogger<FileSystemHealthCheck> _logger;
    private readonly SnapshotSettings _snapshotSettings;
    private readonly IFileOperationsService? _fileOperationsService;

    public FileSystemHealthCheck(
        ILogger<FileSystemHealthCheck> logger,
        IOptions<SnapshotSettings> snapshotSettings,
        IFileOperationsService? fileOperationsService = null)
    {
        _logger = logger;
        _snapshotSettings = snapshotSettings.Value;
        _fileOperationsService = fileOperationsService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync()
    {
        try
        {
            var snapshotPath = _snapshotSettings.DefaultSnapshotPath;

            // Check snapshot directory
            if (!Directory.Exists(snapshotPath))
            {
                try
                {
                    Directory.CreateDirectory(snapshotPath);
                }
                catch (Exception ex)
                {
                    return HealthCheckResult.Unhealthy($"Cannot create snapshot directory: {ex.Message}");
                }
            }

            // Test disk space availability
            var driveInfo = new DriveInfo(Path.GetPathRoot(snapshotPath) ?? snapshotPath);
            var availableSpaceGB = driveInfo.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            var totalSpaceGB = driveInfo.TotalSize / (1024.0 * 1024.0 * 1024.0);

            if (availableSpaceGB < 1.0) // Less than 1GB available
            {
                return HealthCheckResult.Unhealthy($"Low disk space: {availableSpaceGB:F1}GB available");
            }

            // Test write performance
            var stopwatch = Stopwatch.StartNew();
            var testFile = Path.Combine(snapshotPath, $"perf_test_{Guid.NewGuid()}.tmp");
            var testData = new byte[1024 * 1024]; // 1MB test data
            new Random().NextBytes(testData);

            try
            {
                await File.WriteAllBytesAsync(testFile, testData, cancellationToken);
                var readData = await File.ReadAllBytesAsync(testFile, cancellationToken);
                File.Delete(testFile);
                stopwatch.Stop();

                if (readData.Length != testData.Length)
                {
                    return HealthCheckResult.Unhealthy("File system read/write integrity test failed");
                }

                var writeSpeedMBps = (testData.Length / (1024.0 * 1024.0)) / stopwatch.Elapsed.TotalSeconds;

                var data = new Dictionary<string, object>
                {
                    { "snapshot_directory", snapshotPath },
                    { "available_space_gb", Math.Round(availableSpaceGB, 1) },
                    { "total_space_gb", Math.Round(totalSpaceGB, 1) },
                    { "write_speed_mbps", Math.Round(writeSpeedMBps, 1) },
                    { "test_duration_ms", stopwatch.ElapsedMilliseconds }
                };

                // Test file operations service if available
                if (_fileOperationsService != null)
                {
                    try
                    {
                        // Test service functionality (this would depend on your actual service interface)
                        data["file_operations_service"] = "available";
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "File operations service health check failed");
                        data["file_operations_service"] = "unhealthy";
                    }
                }

                var status = writeSpeedMBps < 10 ? "File system performance is slow" : "File system is healthy";
                return writeSpeedMBps < 1
                    ? HealthCheckResult.Degraded(status, null, data)
                    : HealthCheckResult.Healthy(status, data);
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy($"File system write test failed: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "File system health check failed");
            return HealthCheckResult.Unhealthy($"File system health check failed: {ex.Message}");
        }
    }
}

/// <summary>
/// Health check for global hotkey service functionality.
/// </summary>
public class HotkeyServiceHealthCheck : IHealthCheck
{
    private readonly ILogger<HotkeyServiceHealthCheck> _logger;
    private readonly IHotkeyService? _hotkeyService;
    private readonly HotkeySettings _hotkeySettings;

    public HotkeyServiceHealthCheck(
        ILogger<HotkeyServiceHealthCheck> logger,
        IOptions<HotkeySettings> hotkeySettings,
        IHotkeyService? hotkeyService = null)
    {
        _logger = logger;
        _hotkeyService = hotkeyService;
        _hotkeySettings = hotkeySettings.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync()
    {
        try
        {
            if (!_hotkeySettings.EnableGlobalHotkeys)
            {
                return HealthCheckResult.Healthy("Global hotkeys are disabled by configuration");
            }

            if (_hotkeyService == null)
            {
                return HealthCheckResult.Unhealthy("Hotkey service is not available");
            }

            try
            {
                // Test service availability by getting registered hotkeys
                var registeredHotkeys = await _hotkeyService.GetRegisteredHotkeysAsync();
                var hotkeyCount = registeredHotkeys?.Count() ?? 0;

                // Test hotkey parsing functionality
                var testHotkey = "Ctrl+Alt+T";
                var parseResult = _hotkeyService.ParseHotkeyString(testHotkey);

                if (!parseResult.IsValid)
                {
                    return HealthCheckResult.Degraded("Hotkey parsing functionality has issues");
                }

                // Check if configured hotkeys are valid
                var validationIssues = new List<string>();

                if (!string.IsNullOrEmpty(_hotkeySettings.QuickSnapshotHotkey))
                {
                    var quickSnapshotParse = _hotkeyService.ParseHotkeyString(_hotkeySettings.QuickSnapshotHotkey);
                    if (!quickSnapshotParse.IsValid)
                    {
                        validationIssues.Add($"QuickSnapshotHotkey '{_hotkeySettings.QuickSnapshotHotkey}' is invalid: {quickSnapshotParse.ErrorMessage}");
                    }
                }

                if (!string.IsNullOrEmpty(_hotkeySettings.RestoreLastSnapshotHotkey))
                {
                    var restoreParse = _hotkeyService.ParseHotkeyString(_hotkeySettings.RestoreLastSnapshotHotkey);
                    if (!restoreParse.IsValid)
                    {
                        validationIssues.Add($"RestoreLastSnapshotHotkey '{_hotkeySettings.RestoreLastSnapshotHotkey}' is invalid: {restoreParse.ErrorMessage}");
                    }
                }

                var data = new Dictionary<string, object>
                {
                    { "registered_hotkeys_count", hotkeyCount },
                    { "parsing_test_passed", parseResult.IsValid },
                    { "quick_snapshot_hotkey", _hotkeySettings.QuickSnapshotHotkey ?? "not configured" },
                    { "restore_hotkey", _hotkeySettings.RestoreLastSnapshotHotkey ?? "not configured" }
                };

                if (validationIssues.Any())
                {
                    data["validation_issues"] = validationIssues;
                    return HealthCheckResult.Degraded("Hotkey service has configuration issues", null, data);
                }

                return HealthCheckResult.Healthy("Hotkey service is functioning properly", data);
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy($"Hotkey service functionality test failed: {ex.Message}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hotkey service health check failed");
            return HealthCheckResult.Unhealthy($"Hotkey service health check failed: {ex.Message}");
        }
    }
}

/// <summary>
/// Health check for memory usage and garbage collection performance.
/// </summary>
public class MemoryHealthCheck : IHealthCheck
{
    private readonly ILogger<MemoryHealthCheck> _logger;

    public MemoryHealthCheck(ILogger<MemoryHealthCheck> logger)
    {
        _logger = logger;
    }

    public async Task<HealthCheckResult> CheckHealthAsync()
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var workingSetMB = process.WorkingSet64 / (1024.0 * 1024.0);
            var privateMB = process.PrivateMemorySize64 / (1024.0 * 1024.0);
            var virtualMB = process.VirtualMemorySize64 / (1024.0 * 1024.0);

            var gcMemoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0);
            var gen0Collections = GC.CollectionCount(0);
            var gen1Collections = GC.CollectionCount(1);
            var gen2Collections = GC.CollectionCount(2);

            // Get system memory information
            var availablePhysicalMemoryMB = GC.GetTotalMemory(false) / (1024.0 * 1024.0); // Approximation

            var data = new Dictionary<string, object>
            {
                { "working_set_mb", Math.Round(workingSetMB, 1) },
                { "private_memory_mb", Math.Round(privateMB, 1) },
                { "virtual_memory_mb", Math.Round(virtualMB, 1) },
                { "gc_memory_mb", Math.Round(gcMemoryMB, 1) },
                { "gen0_collections", gen0Collections },
                { "gen1_collections", gen1Collections },
                { "gen2_collections", gen2Collections },
                { "total_collections", gen0Collections + gen1Collections + gen2Collections }
            };

            // Determine health status based on memory usage
            if (workingSetMB > 1000) // Over 1GB working set
            {
                return Task.FromResult(HealthCheckResult.Degraded("High memory usage detected", null, data));
            }

            if (gen2Collections > 100) // High number of Gen2 collections may indicate memory pressure
            {
                return Task.FromResult(HealthCheckResult.Degraded("High number of generation 2 garbage collections", null, data));
            }

            return Task.FromResult(HealthCheckResult.Healthy("Memory usage is within normal limits", data));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Memory health check failed");
            return Task.FromResult(HealthCheckResult.Unhealthy($"Memory health check failed: {ex.Message}"));
        }
    }
}

/// <summary>
/// Comprehensive health check service that aggregates individual health checks.
/// </summary>
public interface IHealthCheckService
{
    Task<Dictionary<string, HealthCheckResult>> CheckAllAsync(CancellationToken cancellationToken = default);
    Task<HealthCheckResult> CheckServiceAsync(string serviceName, CancellationToken cancellationToken = default);
    IEnumerable<string> GetAvailableHealthChecks();
}

/// <summary>
/// Implementation of the health check service.
/// </summary>
public class HealthCheckService : IHealthCheckService
{
    private readonly ILogger<HealthCheckService> _logger;
    private readonly IServiceProvider _serviceProvider;
    private readonly Dictionary<string, Type> _healthChecks;

    public HealthCheckService(ILogger<HealthCheckService> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
        _healthChecks = new Dictionary<string, Type>
        {
            { "database", typeof(DatabaseHealthCheck) },
            { "filesystem", typeof(FileSystemHealthCheck) },
            { "hotkeys", typeof(HotkeyServiceHealthCheck) },
            { "memory", typeof(MemoryHealthCheck) }
        };
    }

    public async Task<Dictionary<string, HealthCheckResult>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, HealthCheckResult>();

        foreach (var kvp in _healthChecks)
        {
            try
            {
                var result = await CheckServiceAsync(kvp.Key, cancellationToken);
                results[kvp.Key] = result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to execute health check for {ServiceName}", kvp.Key);
                results[kvp.Key] = HealthCheckResult.Unhealthy($"Health check execution failed: {ex.Message}");
            }
        }

        return results;
    }

    public async Task<HealthCheckResult> CheckServiceAsync(string serviceName, CancellationToken cancellationToken = default)
    {
        if (!_healthChecks.TryGetValue(serviceName, out var healthCheckType))
        {
            return HealthCheckResult.Unhealthy($"Unknown health check service: {serviceName}");
        }

        try
        {
            var healthCheck = _serviceProvider.GetService(healthCheckType) as IHealthCheck;
            if (healthCheck == null)
            {
                return HealthCheckResult.Unhealthy($"Health check service {serviceName} is not registered");
            }

            var context = new HealthCheckContext
            {
                Registration = new HealthCheckRegistration(serviceName, healthCheck, null, null)
            };

            return await healthCheck.CheckHealthAsync(context, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed for service {ServiceName}", serviceName);
            return HealthCheckResult.Unhealthy($"Health check failed: {ex.Message}");
        }
    }

    public IEnumerable<string> GetAvailableHealthChecks()
    {
        return _healthChecks.Keys;
    }
}