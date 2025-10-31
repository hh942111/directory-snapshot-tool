using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces;

/// <summary>
/// Interface for performance monitoring service
/// </summary>
public interface IPerformanceMonitoringService
{
    /// <summary>
    /// Event raised when performance metrics are updated
    /// </summary>
    event EventHandler<PerformanceMetricsEventArgs>? MetricsUpdated;

    /// <summary>
    /// Start performance monitoring
    /// </summary>
    Task StartMonitoringAsync();

    /// <summary>
    /// Stop performance monitoring
    /// </summary>
    Task StopMonitoringAsync();

    /// <summary>
    /// Get current performance metrics
    /// </summary>
    Task<PerformanceMetrics> GetCurrentMetricsAsync();

    /// <summary>
    /// Get performance history
    /// </summary>
    Task<IEnumerable<PerformanceMetrics>> GetMetricsHistoryAsync(int count = 100);

    /// <summary>
    /// Reset performance counters
    /// </summary>
    Task ResetCountersAsync();

    /// <summary>
    /// Check if monitoring is active
    /// </summary>
    bool IsMonitoring { get; }

    /// <summary>
    /// Get or set the sampling interval in milliseconds
    /// </summary>
    int SamplingInterval { get; set; }
}

/// <summary>
/// Performance metrics data
/// </summary>
public class PerformanceMetrics
{
    public DateTime Timestamp { get; set; }
    public double CpuUsagePercent { get; set; }
    public long MemoryUsageBytes { get; set; }
    public long WorkingSetBytes { get; set; }
    public long PrivateMemoryBytes { get; set; }
    public double MemoryUsagePercent { get; set; }
    public int ThreadCount { get; set; }
    public int HandleCount { get; set; }
    public TimeSpan ProcessorTime { get; set; }
    public TimeSpan UserProcessorTime { get; set; }
    public TimeSpan PrivilegedProcessorTime { get; set; }
    public long PagedMemorySize { get; set; }
    public long PagedSystemMemorySize { get; set; }
    public long NonpagedSystemMemorySize { get; set; }
    public long VirtualMemorySize { get; set; }
    public long PeakWorkingSet { get; set; }
    public long PeakPagedMemorySize { get; set; }
    public long PeakVirtualMemorySize { get; set; }
}

/// <summary>
/// Event arguments for performance metrics updates
/// </summary>
public class PerformanceMetricsEventArgs : EventArgs
{
    public PerformanceMetrics Metrics { get; }

    public PerformanceMetricsEventArgs(PerformanceMetrics metrics)
    {
        Metrics = metrics ?? throw new ArgumentNullException(nameof(metrics));
    }
}