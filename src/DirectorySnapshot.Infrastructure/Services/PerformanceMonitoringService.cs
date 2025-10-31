using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Services;

/// <summary>
/// Implementation of performance monitoring service
/// </summary>
public class PerformanceMonitoringService : IPerformanceMonitoringService, IDisposable
{
    private readonly ILogger<PerformanceMonitoringService> _logger;
    private readonly List<PerformanceMetrics> _metricsHistory;
    private readonly object _lock = new();
    private System.Threading.Timer? _monitoringTimer;
    private Process? _currentProcess;
    private PerformanceCounter? _cpuCounter;
    private bool _disposed;

    public event EventHandler<PerformanceMetricsEventArgs>? MetricsUpdated;

    public bool IsMonitoring => _monitoringTimer != null;
    public int SamplingInterval { get; set; } = 5000; // 5 seconds default

    private const int MaxHistorySize = 1000;

    public PerformanceMonitoringService(ILogger<PerformanceMonitoringService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _metricsHistory = new List<PerformanceMetrics>();

        InitializeCounters();
    }

    public Task StartMonitoringAsync()
    {
        if (IsMonitoring)
        {
            _logger.LogWarning("Performance monitoring is already active");
            return Task.CompletedTask;
        }

        try
        {
            _monitoringTimer = new System.Threading.Timer(CollectMetrics, null, TimeSpan.Zero, TimeSpan.FromMilliseconds(SamplingInterval));
            _logger.LogInformation("Performance monitoring started with {Interval}ms interval", SamplingInterval);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start performance monitoring");
            throw;
        }
    }

    public Task StopMonitoringAsync()
    {
        if (!IsMonitoring)
        {
            _logger.LogWarning("Performance monitoring is not active");
            return Task.CompletedTask;
        }

        try
        {
            _monitoringTimer?.Dispose();
            _monitoringTimer = null;
            _logger.LogInformation("Performance monitoring stopped");
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to stop performance monitoring");
            throw;
        }
    }

    public async Task<PerformanceMetrics> GetCurrentMetricsAsync()
    {
        try
        {
            await Task.CompletedTask;
            return CollectCurrentMetrics();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to get current performance metrics");
            throw;
        }
    }

    public Task<IEnumerable<PerformanceMetrics>> GetMetricsHistoryAsync(int count = 100)
    {
        lock (_lock)
        {
            var result = _metricsHistory
                .TakeLast(Math.Min(count, _metricsHistory.Count))
                .ToList();

            return Task.FromResult<IEnumerable<PerformanceMetrics>>(result);
        }
    }

    public Task ResetCountersAsync()
    {
        lock (_lock)
        {
            _metricsHistory.Clear();
            _logger.LogDebug("Performance counters reset");
        }

        return Task.CompletedTask;
    }

    private void InitializeCounters()
    {
        try
        {
            _currentProcess = Process.GetCurrentProcess();

            // Initialize CPU counter (Windows specific)
            if (OperatingSystem.IsWindows())
            {
                try
                {
                    _cpuCounter = new PerformanceCounter("Process", "% Processor Time", _currentProcess.ProcessName, true);
                    // Call it once to initialize
                    _cpuCounter.NextValue();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to initialize CPU performance counter");
                    _cpuCounter?.Dispose();
                    _cpuCounter = null;
                }
            }

            _logger.LogDebug("Performance counters initialized");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize performance counters");
        }
    }

    private void CollectMetrics(object? state)
    {
        try
        {
            var metrics = CollectCurrentMetrics();

            lock (_lock)
            {
                _metricsHistory.Add(metrics);

                // Maintain history size limit
                while (_metricsHistory.Count > MaxHistorySize)
                {
                    _metricsHistory.RemoveAt(0);
                }
            }

            MetricsUpdated?.Invoke(this, new PerformanceMetricsEventArgs(metrics));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error collecting performance metrics");
        }
    }

    private PerformanceMetrics CollectCurrentMetrics()
    {
        if (_currentProcess == null)
        {
            throw new InvalidOperationException("Process reference not available");
        }

        try
        {
            // Refresh process information
            _currentProcess.Refresh();

            var metrics = new PerformanceMetrics
            {
                Timestamp = DateTime.UtcNow,
                MemoryUsageBytes = _currentProcess.WorkingSet64,
                WorkingSetBytes = _currentProcess.WorkingSet64,
                PrivateMemoryBytes = _currentProcess.PrivateMemorySize64,
                ThreadCount = _currentProcess.Threads.Count,
                HandleCount = _currentProcess.HandleCount,
                ProcessorTime = _currentProcess.TotalProcessorTime,
                UserProcessorTime = _currentProcess.UserProcessorTime,
                PrivilegedProcessorTime = _currentProcess.PrivilegedProcessorTime,
                PagedMemorySize = _currentProcess.PagedMemorySize64,
                PagedSystemMemorySize = _currentProcess.PagedSystemMemorySize64,
                NonpagedSystemMemorySize = _currentProcess.NonpagedSystemMemorySize64,
                VirtualMemorySize = _currentProcess.VirtualMemorySize64,
                PeakWorkingSet = _currentProcess.PeakWorkingSet64,
                PeakPagedMemorySize = _currentProcess.PeakPagedMemorySize64,
                PeakVirtualMemorySize = _currentProcess.PeakVirtualMemorySize64
            };

            // Get CPU usage if available
            if (_cpuCounter != null)
            {
                try
                {
                    metrics.CpuUsagePercent = _cpuCounter.NextValue();
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Failed to get CPU usage");
                }
            }

            // Calculate memory usage percentage (rough estimate)
            var totalMemory = GC.GetTotalMemory(false);
            if (totalMemory > 0)
            {
                metrics.MemoryUsagePercent = (double)metrics.MemoryUsageBytes / totalMemory * 100;
            }

            return metrics;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to collect performance metrics");

            // Return empty metrics with timestamp
            return new PerformanceMetrics
            {
                Timestamp = DateTime.UtcNow
            };
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _monitoringTimer?.Dispose();
                _cpuCounter?.Dispose();
                _currentProcess?.Dispose();
            }
            _disposed = true;
        }
    }
}