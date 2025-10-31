using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using DirectorySnapshot.Desktop.Configuration;
using DirectorySnapshot.Desktop.DependencyInjection;

namespace DirectorySnapshot.Desktop.Services;

/// <summary>
/// Service for monitoring application performance metrics and system resources.
/// </summary>
public interface IPerformanceMonitorService : IHostedService
{
    event EventHandler<PerformanceMetricsEventArgs>? MetricsUpdated;
    PerformanceMetrics GetCurrentMetrics();
    Task<PerformanceReport> GenerateReportAsync();
}

/// <summary>
/// Implementation of performance monitoring service.
/// </summary>
public class PerformanceMonitorService : BackgroundService, IPerformanceMonitorService
{
    private readonly ILogger<PerformanceMonitorService> _logger;
    private readonly PerformanceSettings _settings;
    private readonly Timer _metricsTimer;
    private readonly ConcurrentQueue<PerformanceSnapshot> _snapshots;
    private volatile PerformanceMetrics _currentMetrics;

    public event EventHandler<PerformanceMetricsEventArgs>? MetricsUpdated;

    public PerformanceMonitorService(
        ILogger<PerformanceMonitorService> logger,
        IOptions<PerformanceSettings> settings)
    {
        _logger = logger;
        _settings = settings.Value;
        _snapshots = new ConcurrentQueue<PerformanceSnapshot>();
        _currentMetrics = new PerformanceMetrics();

        _metricsTimer = new Timer(CollectMetrics, null, TimeSpan.Zero, TimeSpan.FromSeconds(30));
    }

    public PerformanceMetrics GetCurrentMetrics() => _currentMetrics;

    public async Task<PerformanceReport> GenerateReportAsync()
    {
        await Task.Yield();

        var allSnapshots = _snapshots.ToArray();
        if (!allSnapshots.Any())
        {
            return new PerformanceReport(DateTime.UtcNow, TimeSpan.Zero, new PerformanceMetrics());
        }

        var timeSpan = allSnapshots.Last().Timestamp - allSnapshots.First().Timestamp;
        var averageMetrics = CalculateAverageMetrics(allSnapshots);

        return new PerformanceReport(DateTime.UtcNow, timeSpan, averageMetrics);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Performance monitoring service started");

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

                // Clean up old snapshots (keep last 24 hours)
                CleanupOldSnapshots();
            }
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("Performance monitoring service stopping");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in performance monitoring service");
        }
    }

    private void CollectMetrics(object? state)
    {
        try
        {
            var process = Process.GetCurrentProcess();
            var snapshot = new PerformanceSnapshot
            {
                Timestamp = DateTime.UtcNow,
                CpuUsage = GetCpuUsage(),
                MemoryUsage = process.WorkingSet64,
                PrivateMemory = process.PrivateMemorySize64,
                VirtualMemory = process.VirtualMemorySize64,
                GcMemory = GC.GetTotalMemory(false),
                ThreadCount = process.Threads.Count,
                HandleCount = process.HandleCount,
                Gen0Collections = GC.CollectionCount(0),
                Gen1Collections = GC.CollectionCount(1),
                Gen2Collections = GC.CollectionCount(2)
            };

            _snapshots.Enqueue(snapshot);
            _currentMetrics = ConvertToMetrics(snapshot);

            MetricsUpdated?.Invoke(this, new PerformanceMetricsEventArgs(_currentMetrics));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to collect performance metrics");
        }
    }

    private double GetCpuUsage()
    {
        // This is a simplified CPU usage calculation
        // In a real implementation, you might use PerformanceCounter or similar
        try
        {
            var process = Process.GetCurrentProcess();
            return process.TotalProcessorTime.TotalMilliseconds / Environment.TickCount * 100;
        }
        catch
        {
            return 0;
        }
    }

    private PerformanceMetrics ConvertToMetrics(PerformanceSnapshot snapshot)
    {
        return new PerformanceMetrics
        {
            CpuUsagePercent = snapshot.CpuUsage,
            MemoryUsageMB = snapshot.MemoryUsage / (1024.0 * 1024.0),
            PrivateMemoryMB = snapshot.PrivateMemory / (1024.0 * 1024.0),
            VirtualMemoryMB = snapshot.VirtualMemory / (1024.0 * 1024.0),
            GcMemoryMB = snapshot.GcMemory / (1024.0 * 1024.0),
            ThreadCount = snapshot.ThreadCount,
            HandleCount = snapshot.HandleCount,
            TotalGcCollections = snapshot.Gen0Collections + snapshot.Gen1Collections + snapshot.Gen2Collections
        };
    }

    private PerformanceMetrics CalculateAverageMetrics(PerformanceSnapshot[] snapshots)
    {
        if (!snapshots.Any()) return new PerformanceMetrics();

        return new PerformanceMetrics
        {
            CpuUsagePercent = snapshots.Average(s => s.CpuUsage),
            MemoryUsageMB = snapshots.Average(s => s.MemoryUsage) / (1024.0 * 1024.0),
            PrivateMemoryMB = snapshots.Average(s => s.PrivateMemory) / (1024.0 * 1024.0),
            VirtualMemoryMB = snapshots.Average(s => s.VirtualMemory) / (1024.0 * 1024.0),
            GcMemoryMB = snapshots.Average(s => s.GcMemory) / (1024.0 * 1024.0),
            ThreadCount = (int)snapshots.Average(s => s.ThreadCount),
            HandleCount = (int)snapshots.Average(s => s.HandleCount),
            TotalGcCollections = (int)snapshots.Average(s => s.Gen0Collections + s.Gen1Collections + s.Gen2Collections)
        };
    }

    private void CleanupOldSnapshots()
    {
        var cutoff = DateTime.UtcNow.AddHours(-24);
        while (_snapshots.TryPeek(out var snapshot) && snapshot.Timestamp < cutoff)
        {
            _snapshots.TryDequeue(out _);
        }
    }

    public override void Dispose()
    {
        _metricsTimer?.Dispose();
        base.Dispose();
    }
}

/// <summary>
/// Service for collecting and managing application metrics.
/// </summary>
public interface IMetricsCollectorService
{
    void RecordOperationStart(string operationName);
    void RecordOperationEnd(string operationName, bool success);
    void RecordCustomMetric(string metricName, double value);
    MetricsSnapshot GetCurrentSnapshot();
}

/// <summary>
/// Implementation of metrics collection service.
/// </summary>
public class MetricsCollectorService : IMetricsCollectorService
{
    private readonly ILogger<MetricsCollectorService> _logger;
    private readonly ConcurrentDictionary<string, OperationMetrics> _operationMetrics;
    private readonly ConcurrentDictionary<string, double> _customMetrics;

    public MetricsCollectorService(ILogger<MetricsCollectorService> logger)
    {
        _logger = logger;
        _operationMetrics = new ConcurrentDictionary<string, OperationMetrics>();
        _customMetrics = new ConcurrentDictionary<string, double>();
    }

    public void RecordOperationStart(string operationName)
    {
        var metrics = _operationMetrics.GetOrAdd(operationName, _ => new OperationMetrics());
        Interlocked.Increment(ref metrics.StartCount);
    }

    public void RecordOperationEnd(string operationName, bool success)
    {
        var metrics = _operationMetrics.GetOrAdd(operationName, _ => new OperationMetrics());

        if (success)
        {
            Interlocked.Increment(ref metrics.SuccessCount);
        }
        else
        {
            Interlocked.Increment(ref metrics.FailureCount);
        }
    }

    public void RecordCustomMetric(string metricName, double value)
    {
        _customMetrics.AddOrUpdate(metricName, value, (_, _) => value);
    }

    public MetricsSnapshot GetCurrentSnapshot()
    {
        var operationSummary = _operationMetrics.ToDictionary(
            kvp => kvp.Key,
            kvp => new OperationSummary
            {
                StartCount = kvp.Value.StartCount,
                SuccessCount = kvp.Value.SuccessCount,
                FailureCount = kvp.Value.FailureCount,
                SuccessRate = kvp.Value.StartCount > 0 ? (double)kvp.Value.SuccessCount / kvp.Value.StartCount : 0
            });

        return new MetricsSnapshot(DateTime.UtcNow, operationSummary, _customMetrics.ToDictionary(kvp => kvp.Key, kvp => kvp.Value));
    }
}

/// <summary>
/// Service for monitoring memory usage and garbage collection.
/// </summary>
public interface IMemoryMonitorService : IHostedService
{
    event EventHandler<MemoryStatusEventArgs>? MemoryStatusChanged;
    MemoryStatus GetCurrentStatus();
    Task ForceGarbageCollectionAsync();
}

/// <summary>
/// Implementation of memory monitoring service.
/// </summary>
public class MemoryMonitorService : BackgroundService, IMemoryMonitorService
{
    private readonly ILogger<MemoryMonitorService> _logger;
    private volatile MemoryStatus _currentStatus;

    public event EventHandler<MemoryStatusEventArgs>? MemoryStatusChanged;

    public MemoryMonitorService(ILogger<MemoryMonitorService> logger)
    {
        _logger = logger;
        _currentStatus = new MemoryStatus();
    }

    public MemoryStatus GetCurrentStatus() => _currentStatus;

    public async Task ForceGarbageCollectionAsync()
    {
        await Task.Run(() =>
        {
            _logger.LogInformation("Forcing garbage collection");
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        });
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Memory monitoring service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var previousStatus = _currentStatus;
                _currentStatus = CollectMemoryStatus();

                if (ShouldNotifyStatusChange(previousStatus, _currentStatus))
                {
                    MemoryStatusChanged?.Invoke(this, new MemoryStatusEventArgs(_currentStatus));
                }

                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in memory monitoring service");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private MemoryStatus CollectMemoryStatus()
    {
        var process = Process.GetCurrentProcess();
        return new MemoryStatus
        {
            Timestamp = DateTime.UtcNow,
            WorkingSetBytes = process.WorkingSet64,
            PrivateMemoryBytes = process.PrivateMemorySize64,
            VirtualMemoryBytes = process.VirtualMemorySize64,
            GcMemoryBytes = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2)
        };
    }

    private static bool ShouldNotifyStatusChange(MemoryStatus previous, MemoryStatus current)
    {
        const double threshold = 0.1; // 10% change threshold

        var workingSetChange = Math.Abs(current.WorkingSetBytes - previous.WorkingSetBytes) / (double)previous.WorkingSetBytes;
        var gcMemoryChange = Math.Abs(current.GcMemoryBytes - previous.GcMemoryBytes) / (double)previous.GcMemoryBytes;

        return workingSetChange > threshold || gcMemoryChange > threshold;
    }
}

/// <summary>
/// Service for managing garbage collection optimization.
/// </summary>
public interface IGarbageCollectionService
{
    void OptimizeMemory();
    GcStatistics GetStatistics();
}

/// <summary>
/// Implementation of garbage collection service.
/// </summary>
public class GarbageCollectionService : IGarbageCollectionService
{
    private readonly ILogger<GarbageCollectionService> _logger;
    private readonly object _gcLock = new();
    private DateTime _lastOptimization = DateTime.MinValue;

    public GarbageCollectionService(ILogger<GarbageCollectionService> logger)
    {
        _logger = logger;
    }

    public void OptimizeMemory()
    {
        lock (_gcLock)
        {
            // Prevent too frequent optimizations
            if (DateTime.UtcNow - _lastOptimization < TimeSpan.FromMinutes(5))
            {
                return;
            }

            _logger.LogInformation("Optimizing memory usage");

            var beforeMemory = GC.GetTotalMemory(false);

            // Force full garbage collection
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var afterMemory = GC.GetTotalMemory(false);
            var freedBytes = beforeMemory - afterMemory;

            _logger.LogInformation("Memory optimization completed. Freed {FreedMB:F1} MB",
                freedBytes / (1024.0 * 1024.0));

            _lastOptimization = DateTime.UtcNow;
        }
    }

    public GcStatistics GetStatistics()
    {
        return new GcStatistics
        {
            TotalMemoryBytes = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            MaxGeneration = GC.MaxGeneration
        };
    }
}

/// <summary>
/// Service for managing application lifetime events.
/// </summary>
public interface IApplicationLifetimeService : IHostedService
{
    event EventHandler<ApplicationLifetimeEventArgs>? LifetimeEvent;
    void RequestShutdown(string reason);
}

/// <summary>
/// Implementation of application lifetime service.
/// </summary>
public class ApplicationLifetimeService : IApplicationLifetimeService
{
    private readonly ILogger<ApplicationLifetimeService> _logger;
    private readonly IHostApplicationLifetime _lifetime;

    public event EventHandler<ApplicationLifetimeEventArgs>? LifetimeEvent;

    public ApplicationLifetimeService(
        ILogger<ApplicationLifetimeService> logger,
        IHostApplicationLifetime lifetime)
    {
        _logger = logger;
        _lifetime = lifetime;

        lifetime.ApplicationStarted.Register(OnApplicationStarted);
        lifetime.ApplicationStopping.Register(OnApplicationStopping);
        lifetime.ApplicationStopped.Register(OnApplicationStopped);
    }

    public void RequestShutdown(string reason)
    {
        _logger.LogInformation("Shutdown requested: {Reason}", reason);
        LifetimeEvent?.Invoke(this, new ApplicationLifetimeEventArgs("ShutdownRequested", reason));
        _lifetime.StopApplication();
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Application lifetime service started");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Application lifetime service stopped");
        return Task.CompletedTask;
    }

    private void OnApplicationStarted()
    {
        _logger.LogInformation("Application started");
        LifetimeEvent?.Invoke(this, new ApplicationLifetimeEventArgs("Started", "Application has started successfully"));
    }

    private void OnApplicationStopping()
    {
        _logger.LogInformation("Application is stopping");
        LifetimeEvent?.Invoke(this, new ApplicationLifetimeEventArgs("Stopping", "Application is shutting down"));
    }

    private void OnApplicationStopped()
    {
        _logger.LogInformation("Application stopped");
        LifetimeEvent?.Invoke(this, new ApplicationLifetimeEventArgs("Stopped", "Application has been stopped"));
    }
}

// Data models and event arguments

public record PerformanceSnapshot
{
    public DateTime Timestamp { get; init; }
    public double CpuUsage { get; init; }
    public long MemoryUsage { get; init; }
    public long PrivateMemory { get; init; }
    public long VirtualMemory { get; init; }
    public long GcMemory { get; init; }
    public int ThreadCount { get; init; }
    public int HandleCount { get; init; }
    public int Gen0Collections { get; init; }
    public int Gen1Collections { get; init; }
    public int Gen2Collections { get; init; }
}

public record PerformanceMetrics
{
    public double CpuUsagePercent { get; init; }
    public double MemoryUsageMB { get; init; }
    public double PrivateMemoryMB { get; init; }
    public double VirtualMemoryMB { get; init; }
    public double GcMemoryMB { get; init; }
    public int ThreadCount { get; init; }
    public int HandleCount { get; init; }
    public int TotalGcCollections { get; init; }
}

public record PerformanceReport(DateTime GeneratedAt, TimeSpan TimeSpan, PerformanceMetrics AverageMetrics);

public class PerformanceMetricsEventArgs : EventArgs
{
    public PerformanceMetrics Metrics { get; }

    public PerformanceMetricsEventArgs(PerformanceMetrics metrics)
    {
        Metrics = metrics;
    }
}

internal class OperationMetrics
{
    public volatile int StartCount;
    public volatile int SuccessCount;
    public volatile int FailureCount;
}

public record OperationSummary
{
    public int StartCount { get; init; }
    public int SuccessCount { get; init; }
    public int FailureCount { get; init; }
    public double SuccessRate { get; init; }
}

public record MetricsSnapshot(DateTime Timestamp, Dictionary<string, OperationSummary> Operations, Dictionary<string, double> CustomMetrics);

public record MemoryStatus
{
    public DateTime Timestamp { get; init; }
    public long WorkingSetBytes { get; init; }
    public long PrivateMemoryBytes { get; init; }
    public long VirtualMemoryBytes { get; init; }
    public long GcMemoryBytes { get; init; }
    public int Gen0Collections { get; init; }
    public int Gen1Collections { get; init; }
    public int Gen2Collections { get; init; }
}

public class MemoryStatusEventArgs : EventArgs
{
    public MemoryStatus Status { get; }

    public MemoryStatusEventArgs(MemoryStatus status)
    {
        Status = status;
    }
}

public record GcStatistics
{
    public long TotalMemoryBytes { get; init; }
    public int Gen0Collections { get; init; }
    public int Gen1Collections { get; init; }
    public int Gen2Collections { get; init; }
    public int MaxGeneration { get; init; }
}

public class ApplicationLifetimeEventArgs : EventArgs
{
    public string EventType { get; }
    public string Description { get; }

    public ApplicationLifetimeEventArgs(string eventType, string description)
    {
        EventType = eventType;
        Description = description;
    }
}