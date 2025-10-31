using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using DirectorySnapshot.Performance.Tests.Reports;

namespace DirectorySnapshot.Performance.Tests.Utilities;

/// <summary>
/// Provides real-time performance monitoring and alerting capabilities.
/// </summary>
public class PerformanceMonitoringService : IDisposable
{
    private readonly ILogger _logger;
    private readonly PerformanceMonitoringConfiguration _config;
    private readonly Dictionary<string, PerformanceMetric> _metrics = new();
    private readonly Dictionary<string, PerformanceAlert> _activeAlerts = new();
    private readonly Timer? _monitoringTimer;
    private readonly Meter _meter;
    private readonly Counter<long> _operationCounter;
    private readonly Histogram<double> _responseTimeHistogram;
    private readonly Gauge<double> _memoryUsageGauge;
    private readonly Gauge<double> _cpuUsageGauge;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceMonitoringService"/> class.
    /// </summary>
    /// <param name="config">Configuration for performance monitoring.</param>
    /// <param name="logger">Logger for monitoring operations.</param>
    public PerformanceMonitoringService(PerformanceMonitoringConfiguration? config = null, ILogger? logger = null)
    {
        _config = config ?? new PerformanceMonitoringConfiguration();
        _logger = logger ?? new LoggerFactory().CreateLogger<PerformanceMonitoringService>();

        // Initialize metrics
        _meter = new Meter("DirectorySnapshot.Performance", "1.0.0");
        _operationCounter = _meter.CreateCounter<long>("operations_total", "count", "Total number of operations performed");
        _responseTimeHistogram = _meter.CreateHistogram<double>("response_time", "ms", "Response time distribution");
        _memoryUsageGauge = _meter.CreateGauge<double>("memory_usage", "bytes", "Current memory usage");
        _cpuUsageGauge = _meter.CreateGauge<double>("cpu_usage", "percent", "Current CPU usage");

        // Start monitoring timer if enabled
        if (_config.EnableRealTimeMonitoring)
        {
            _monitoringTimer = new Timer(CollectMetrics, null, TimeSpan.Zero, _config.MonitoringInterval);
        }

        _logger.LogInformation("Performance monitoring service initialized with interval: {Interval}", _config.MonitoringInterval);
    }

    /// <summary>
    /// Event raised when a performance alert is triggered.
    /// </summary>
    public event EventHandler<PerformanceAlert>? AlertTriggered;

    /// <summary>
    /// Event raised when a performance alert is resolved.
    /// </summary>
    public event EventHandler<PerformanceAlert>? AlertResolved;

    /// <summary>
    /// Records a performance metric measurement.
    /// </summary>
    /// <param name="metricName">Name of the metric.</param>
    /// <param name="value">Value to record.</param>
    /// <param name="tags">Optional tags for the metric.</param>
    public void RecordMetric(string metricName, double value, Dictionary<string, string>? tags = null)
    {
        var timestamp = DateTime.UtcNow;

        if (!_metrics.ContainsKey(metricName))
        {
            _metrics[metricName] = new PerformanceMetric
            {
                Name = metricName,
                Values = new List<MetricValue>()
            };
        }

        var metric = _metrics[metricName];
        metric.Values.Add(new MetricValue
        {
            Timestamp = timestamp,
            Value = value,
            Tags = tags ?? new Dictionary<string, string>()
        });

        // Keep only recent values to prevent memory bloat
        if (metric.Values.Count > _config.MaxMetricValues)
        {
            metric.Values.RemoveRange(0, metric.Values.Count - _config.MaxMetricValues);
        }

        // Check for alerts
        CheckMetricAlerts(metricName, value, timestamp);

        _logger.LogDebug("Recorded metric {MetricName}: {Value}", metricName, value);
    }

    /// <summary>
    /// Records the duration of an operation.
    /// </summary>
    /// <param name="operationName">Name of the operation.</param>
    /// <param name="duration">Duration of the operation.</param>
    /// <param name="success">Whether the operation was successful.</param>
    public void RecordOperation(string operationName, TimeSpan duration, bool success = true)
    {
        var tags = new Dictionary<string, string>
        {
            ["operation"] = operationName,
            ["status"] = success ? "success" : "failure"
        };

        _operationCounter.Add(1, tags.ToArray().Select(kvp => new KeyValuePair<string, object?>(kvp.Key, kvp.Value)));
        _responseTimeHistogram.Record(duration.TotalMilliseconds, tags.ToArray().Select(kvp => new KeyValuePair<string, object?>(kvp.Key, kvp.Value)));

        RecordMetric($"operation_{operationName}_duration_ms", duration.TotalMilliseconds, tags);
        RecordMetric($"operation_{operationName}_count", 1, tags);

        if (!success)
        {
            RecordMetric($"operation_{operationName}_errors", 1, tags);
        }
    }

    /// <summary>
    /// Starts monitoring a long-running operation.
    /// </summary>
    /// <param name="operationName">Name of the operation to monitor.</param>
    /// <returns>A monitoring context that tracks the operation.</returns>
    public OperationMonitoringContext StartOperation(string operationName)
    {
        return new OperationMonitoringContext(this, operationName);
    }

    /// <summary>
    /// Gets current performance metrics summary.
    /// </summary>
    /// <returns>Summary of current performance metrics.</returns>
    public PerformanceMetricsSummary GetCurrentMetrics()
    {
        var summary = new PerformanceMetricsSummary
        {
            Timestamp = DateTime.UtcNow,
            ActiveAlerts = _activeAlerts.Count
        };

        foreach (var (name, metric) in _metrics)
        {
            if (metric.Values.Count == 0) continue;

            var recentValues = metric.Values
                .Where(v => v.Timestamp > DateTime.UtcNow.AddMinutes(-5))
                .Select(v => v.Value)
                .ToArray();

            if (recentValues.Length == 0) continue;

            summary.Metrics[name] = new MetricSummary
            {
                Current = recentValues.Last(),
                Average = recentValues.Average(),
                Min = recentValues.Min(),
                Max = recentValues.Max(),
                Count = recentValues.Length
            };
        }

        return summary;
    }

    /// <summary>
    /// Gets all active performance alerts.
    /// </summary>
    /// <returns>List of active alerts.</returns>
    public List<PerformanceAlert> GetActiveAlerts()
    {
        return _activeAlerts.Values.ToList();
    }

    /// <summary>
    /// Configures an alert rule for a specific metric.
    /// </summary>
    /// <param name="rule">Alert rule configuration.</param>
    public void ConfigureAlert(AlertRule rule)
    {
        _config.AlertRules[rule.MetricName] = rule;
        _logger.LogInformation("Configured alert rule for metric {MetricName}: {Condition} {Threshold}",
            rule.MetricName, rule.Condition, rule.Threshold);
    }

    /// <summary>
    /// Exports performance metrics to a file.
    /// </summary>
    /// <param name="filePath">Path where to save the metrics.</param>
    /// <param name="format">Export format.</param>
    /// <returns>Task representing the export operation.</returns>
    public async Task ExportMetricsAsync(string filePath, MetricsExportFormat format = MetricsExportFormat.Json)
    {
        var exportData = new
        {
            Timestamp = DateTime.UtcNow,
            Metrics = _metrics,
            ActiveAlerts = _activeAlerts.Values,
            Configuration = _config
        };

        switch (format)
        {
            case MetricsExportFormat.Json:
                var json = JsonSerializer.Serialize(exportData, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);
                break;

            case MetricsExportFormat.Csv:
                await ExportMetricsToCsvAsync(filePath);
                break;

            default:
                throw new ArgumentException($"Unsupported export format: {format}");
        }

        _logger.LogInformation("Exported performance metrics to {FilePath} in {Format} format", filePath, format);
    }

    /// <summary>
    /// Generates a real-time performance dashboard.
    /// </summary>
    /// <param name="outputPath">Path where to save the dashboard.</param>
    /// <returns>Task representing the dashboard generation.</returns>
    public async Task GenerateRealTimeDashboardAsync(string outputPath)
    {
        var reportGenerator = new PerformanceReportGenerator(_logger);
        var reportData = new PerformanceReportData
        {
            Metadata = new TestRunMetadata
            {
                StartTime = DateTime.UtcNow.AddHours(-1),
                EndTime = DateTime.UtcNow,
                ApplicationVersion = "1.0.0",
                TestConfiguration = "RealTime"
            }
        };

        // Convert current metrics to report format
        var currentMetrics = GetCurrentMetrics();
        // This would populate the report data with current metrics

        await reportGenerator.GeneratePerformanceDashboardAsync(reportData, outputPath);
    }

    private void CollectMetrics(object? state)
    {
        try
        {
            var process = Process.GetCurrentProcess();

            // System metrics
            RecordMetric("system_memory_usage", process.WorkingSet64);
            RecordMetric("system_cpu_usage", GetCpuUsage());
            RecordMetric("system_thread_count", process.Threads.Count);
            RecordMetric("system_handle_count", process.HandleCount);

            // .NET metrics
            RecordMetric("dotnet_managed_memory", GC.GetTotalMemory(false));
            RecordMetric("dotnet_gen0_collections", GC.CollectionCount(0));
            RecordMetric("dotnet_gen1_collections", GC.CollectionCount(1));
            RecordMetric("dotnet_gen2_collections", GC.CollectionCount(2));

            // Update gauges
            _memoryUsageGauge.Record(process.WorkingSet64);
            _cpuUsageGauge.Record(GetCpuUsage());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error collecting performance metrics");
        }
    }

    private double GetCpuUsage()
    {
        // Simplified CPU usage calculation
        // In a real implementation, you'd use PerformanceCounter or similar
        var process = Process.GetCurrentProcess();
        return process.TotalProcessorTime.TotalMilliseconds / Environment.ProcessorCount;
    }

    private void CheckMetricAlerts(string metricName, double value, DateTime timestamp)
    {
        if (!_config.AlertRules.TryGetValue(metricName, out var rule))
            return;

        var alertKey = $"{metricName}_{rule.Condition}";
        var isTriggered = rule.Condition switch
        {
            AlertCondition.GreaterThan => value > rule.Threshold,
            AlertCondition.LessThan => value < rule.Threshold,
            AlertCondition.Equals => Math.Abs(value - rule.Threshold) < 0.001,
            _ => false
        };

        if (isTriggered && !_activeAlerts.ContainsKey(alertKey))
        {
            // Trigger new alert
            var alert = new PerformanceAlert
            {
                Id = Guid.NewGuid(),
                MetricName = metricName,
                Condition = rule.Condition,
                Threshold = rule.Threshold,
                CurrentValue = value,
                Severity = rule.Severity,
                Message = rule.Message ?? $"Metric {metricName} {rule.Condition} {rule.Threshold}",
                TriggeredAt = timestamp
            };

            _activeAlerts[alertKey] = alert;
            AlertTriggered?.Invoke(this, alert);
            _logger.LogWarning("Performance alert triggered: {Message} (Current: {CurrentValue}, Threshold: {Threshold})",
                alert.Message, value, rule.Threshold);
        }
        else if (!isTriggered && _activeAlerts.TryGetValue(alertKey, out var existingAlert))
        {
            // Resolve existing alert
            existingAlert.ResolvedAt = timestamp;
            _activeAlerts.Remove(alertKey);
            AlertResolved?.Invoke(this, existingAlert);
            _logger.LogInformation("Performance alert resolved: {Message}", existingAlert.Message);
        }
    }

    private async Task ExportMetricsToCsvAsync(string filePath)
    {
        using var writer = new StringWriter();

        // Write header
        writer.WriteLine("Timestamp,MetricName,Value,Tags");

        // Write data
        foreach (var (name, metric) in _metrics)
        {
            foreach (var value in metric.Values)
            {
                var tags = string.Join(";", value.Tags.Select(kvp => $"{kvp.Key}={kvp.Value}"));
                writer.WriteLine($"{value.Timestamp:yyyy-MM-dd HH:mm:ss},{name},{value.Value},\"{tags}\"");
            }
        }

        await File.WriteAllTextAsync(filePath, writer.ToString());
    }

    /// <summary>
    /// Disposes of resources used by the performance monitoring service.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _monitoringTimer?.Dispose();
            _meter?.Dispose();
            _disposed = true;
            _logger.LogInformation("Performance monitoring service disposed");
        }
    }
}

/// <summary>
/// Context for monitoring a specific operation.
/// </summary>
public class OperationMonitoringContext : IDisposable
{
    private readonly PerformanceMonitoringService _monitoringService;
    private readonly string _operationName;
    private readonly Stopwatch _stopwatch;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="OperationMonitoringContext"/> class.
    /// </summary>
    /// <param name="monitoringService">The monitoring service.</param>
    /// <param name="operationName">Name of the operation being monitored.</param>
    public OperationMonitoringContext(PerformanceMonitoringService monitoringService, string operationName)
    {
        _monitoringService = monitoringService;
        _operationName = operationName;
        _stopwatch = Stopwatch.StartNew();
    }

    /// <summary>
    /// Records an intermediate metric for the operation.
    /// </summary>
    /// <param name="metricName">Name of the metric.</param>
    /// <param name="value">Value to record.</param>
    public void RecordMetric(string metricName, double value)
    {
        _monitoringService.RecordMetric($"{_operationName}_{metricName}", value);
    }

    /// <summary>
    /// Completes the operation monitoring and records the final metrics.
    /// </summary>
    /// <param name="success">Whether the operation was successful.</param>
    public void Complete(bool success = true)
    {
        if (!_disposed)
        {
            _stopwatch.Stop();
            _monitoringService.RecordOperation(_operationName, _stopwatch.Elapsed, success);
            _disposed = true;
        }
    }

    /// <summary>
    /// Disposes of the monitoring context and records the operation completion.
    /// </summary>
    public void Dispose()
    {
        Complete();
    }
}