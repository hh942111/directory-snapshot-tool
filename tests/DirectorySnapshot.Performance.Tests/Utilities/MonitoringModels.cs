namespace DirectorySnapshot.Performance.Tests.Utilities;

/// <summary>
/// Configuration for performance monitoring.
/// </summary>
public class PerformanceMonitoringConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether real-time monitoring is enabled.
    /// </summary>
    public bool EnableRealTimeMonitoring { get; set; } = true;

    /// <summary>
    /// Gets or sets the interval for collecting metrics.
    /// </summary>
    public TimeSpan MonitoringInterval { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets the maximum number of metric values to retain in memory.
    /// </summary>
    public int MaxMetricValues { get; set; } = 1000;

    /// <summary>
    /// Gets or sets the alert rules for automatic alerting.
    /// </summary>
    public Dictionary<string, AlertRule> AlertRules { get; set; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether to enable metric export.
    /// </summary>
    public bool EnableMetricExport { get; set; } = true;

    /// <summary>
    /// Gets or sets the directory for metric exports.
    /// </summary>
    public string ExportDirectory { get; set; } = Path.Combine(Path.GetTempPath(), "PerformanceMetrics");

    /// <summary>
    /// Gets or sets the retention period for exported metrics.
    /// </summary>
    public TimeSpan MetricRetentionPeriod { get; set; } = TimeSpan.FromDays(30);
}

/// <summary>
/// Represents a performance metric with historical values.
/// </summary>
public class PerformanceMetric
{
    /// <summary>
    /// Gets or sets the name of the metric.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the list of metric values over time.
    /// </summary>
    public List<MetricValue> Values { get; set; } = new();

    /// <summary>
    /// Gets or sets the unit of measurement for the metric.
    /// </summary>
    public string Unit { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the metric.
    /// </summary>
    public string Description { get; set; } = string.Empty;
}

/// <summary>
/// Represents a single metric value at a point in time.
/// </summary>
public class MetricValue
{
    /// <summary>
    /// Gets or sets the timestamp when the value was recorded.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the numeric value of the metric.
    /// </summary>
    public double Value { get; set; }

    /// <summary>
    /// Gets or sets additional tags/labels for the metric.
    /// </summary>
    public Dictionary<string, string> Tags { get; set; } = new();
}

/// <summary>
/// Rule for triggering performance alerts.
/// </summary>
public class AlertRule
{
    /// <summary>
    /// Gets or sets the name of the metric to monitor.
    /// </summary>
    public string MetricName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the condition for triggering the alert.
    /// </summary>
    public AlertCondition Condition { get; set; }

    /// <summary>
    /// Gets or sets the threshold value for the alert.
    /// </summary>
    public double Threshold { get; set; }

    /// <summary>
    /// Gets or sets the severity level of the alert.
    /// </summary>
    public AlertSeverity Severity { get; set; }

    /// <summary>
    /// Gets or sets the message to display when the alert is triggered.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Gets or sets the cooldown period between alerts.
    /// </summary>
    public TimeSpan CooldownPeriod { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>
    /// Gets or sets a value indicating whether the alert is enabled.
    /// </summary>
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// Conditions for triggering alerts.
/// </summary>
public enum AlertCondition
{
    /// <summary>
    /// Alert when metric value is greater than threshold.
    /// </summary>
    GreaterThan,

    /// <summary>
    /// Alert when metric value is less than threshold.
    /// </summary>
    LessThan,

    /// <summary>
    /// Alert when metric value equals threshold.
    /// </summary>
    Equals,

    /// <summary>
    /// Alert when metric value is greater than or equal to threshold.
    /// </summary>
    GreaterThanOrEqual,

    /// <summary>
    /// Alert when metric value is less than or equal to threshold.
    /// </summary>
    LessThanOrEqual
}

/// <summary>
/// Severity levels for alerts.
/// </summary>
public enum AlertSeverity
{
    /// <summary>
    /// Informational alert.
    /// </summary>
    Info,

    /// <summary>
    /// Warning alert.
    /// </summary>
    Warning,

    /// <summary>
    /// Error alert.
    /// </summary>
    Error,

    /// <summary>
    /// Critical alert requiring immediate attention.
    /// </summary>
    Critical
}

/// <summary>
/// Represents a triggered performance alert.
/// </summary>
public class PerformanceAlert
{
    /// <summary>
    /// Gets or sets the unique identifier for the alert.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the metric that triggered the alert.
    /// </summary>
    public string MetricName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the condition that triggered the alert.
    /// </summary>
    public AlertCondition Condition { get; set; }

    /// <summary>
    /// Gets or sets the threshold value that was exceeded.
    /// </summary>
    public double Threshold { get; set; }

    /// <summary>
    /// Gets or sets the current value of the metric.
    /// </summary>
    public double CurrentValue { get; set; }

    /// <summary>
    /// Gets or sets the severity of the alert.
    /// </summary>
    public AlertSeverity Severity { get; set; }

    /// <summary>
    /// Gets or sets the alert message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timestamp when the alert was triggered.
    /// </summary>
    public DateTime TriggeredAt { get; set; }

    /// <summary>
    /// Gets or sets the timestamp when the alert was resolved (if applicable).
    /// </summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>
    /// Gets a value indicating whether the alert is currently active.
    /// </summary>
    public bool IsActive => !ResolvedAt.HasValue;

    /// <summary>
    /// Gets the duration the alert has been active.
    /// </summary>
    public TimeSpan Duration => (ResolvedAt ?? DateTime.UtcNow) - TriggeredAt;
}

/// <summary>
/// Summary of current performance metrics.
/// </summary>
public class PerformanceMetricsSummary
{
    /// <summary>
    /// Gets or sets the timestamp of the summary.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the summary of individual metrics.
    /// </summary>
    public Dictionary<string, MetricSummary> Metrics { get; set; } = new();

    /// <summary>
    /// Gets or sets the number of active alerts.
    /// </summary>
    public int ActiveAlerts { get; set; }

    /// <summary>
    /// Gets or sets the overall system health status.
    /// </summary>
    public SystemHealthStatus HealthStatus { get; set; }
}

/// <summary>
/// Summary statistics for a single metric.
/// </summary>
public class MetricSummary
{
    /// <summary>
    /// Gets or sets the current value of the metric.
    /// </summary>
    public double Current { get; set; }

    /// <summary>
    /// Gets or sets the average value over the recent period.
    /// </summary>
    public double Average { get; set; }

    /// <summary>
    /// Gets or sets the minimum value over the recent period.
    /// </summary>
    public double Min { get; set; }

    /// <summary>
    /// Gets or sets the maximum value over the recent period.
    /// </summary>
    public double Max { get; set; }

    /// <summary>
    /// Gets or sets the number of data points used in the summary.
    /// </summary>
    public int Count { get; set; }

    /// <summary>
    /// Gets or sets the trend direction of the metric.
    /// </summary>
    public TrendDirection Trend { get; set; }
}

/// <summary>
/// Overall system health status.
/// </summary>
public enum SystemHealthStatus
{
    /// <summary>
    /// System is operating normally.
    /// </summary>
    Healthy,

    /// <summary>
    /// System has minor issues but is functional.
    /// </summary>
    Warning,

    /// <summary>
    /// System has significant issues that may impact performance.
    /// </summary>
    Degraded,

    /// <summary>
    /// System is experiencing critical issues.
    /// </summary>
    Critical,

    /// <summary>
    /// System health status is unknown.
    /// </summary>
    Unknown
}

/// <summary>
/// Direction of metric trends.
/// </summary>
public enum TrendDirection
{
    /// <summary>
    /// Metric values are decreasing.
    /// </summary>
    Decreasing,

    /// <summary>
    /// Metric values are stable.
    /// </summary>
    Stable,

    /// <summary>
    /// Metric values are increasing.
    /// </summary>
    Increasing,

    /// <summary>
    /// Trend direction is unknown or insufficient data.
    /// </summary>
    Unknown
}

/// <summary>
/// Formats for exporting metrics data.
/// </summary>
public enum MetricsExportFormat
{
    /// <summary>
    /// JSON format.
    /// </summary>
    Json,

    /// <summary>
    /// CSV format.
    /// </summary>
    Csv,

    /// <summary>
    /// XML format.
    /// </summary>
    Xml,

    /// <summary>
    /// Prometheus format.
    /// </summary>
    Prometheus
}

/// <summary>
/// Configuration for metric export operations.
/// </summary>
public class MetricExportConfiguration
{
    /// <summary>
    /// Gets or sets the export format.
    /// </summary>
    public MetricsExportFormat Format { get; set; } = MetricsExportFormat.Json;

    /// <summary>
    /// Gets or sets the export frequency.
    /// </summary>
    public TimeSpan ExportInterval { get; set; } = TimeSpan.FromMinutes(15);

    /// <summary>
    /// Gets or sets a value indicating whether to include historical data.
    /// </summary>
    public bool IncludeHistoricalData { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum age of data to include in exports.
    /// </summary>
    public TimeSpan MaxDataAge { get; set; } = TimeSpan.FromHours(24);

    /// <summary>
    /// Gets or sets the compression level for exports.
    /// </summary>
    public CompressionLevel CompressionLevel { get; set; } = CompressionLevel.Optimal;

    /// <summary>
    /// Gets or sets a value indicating whether to encrypt exported data.
    /// </summary>
    public bool EncryptExports { get; set; } = false;
}

/// <summary>
/// Compression levels for metric exports.
/// </summary>
public enum CompressionLevel
{
    /// <summary>
    /// No compression.
    /// </summary>
    None,

    /// <summary>
    /// Fast compression with lower compression ratio.
    /// </summary>
    Fast,

    /// <summary>
    /// Optimal balance between speed and compression ratio.
    /// </summary>
    Optimal,

    /// <summary>
    /// Maximum compression with slower speed.
    /// </summary>
    Maximum
}