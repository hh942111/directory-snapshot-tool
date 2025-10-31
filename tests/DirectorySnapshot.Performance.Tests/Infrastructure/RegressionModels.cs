namespace DirectorySnapshot.Performance.Tests.Infrastructure;

/// <summary>
/// Represents performance metrics collected during a test run.
/// </summary>
public class PerformanceMetrics
{
    /// <summary>
    /// Gets or sets the execution time in milliseconds.
    /// </summary>
    public double ExecutionTimeMs { get; set; }

    /// <summary>
    /// Gets or sets the memory usage in bytes.
    /// </summary>
    public long MemoryUsageBytes { get; set; }

    /// <summary>
    /// Gets or sets the CPU usage percentage.
    /// </summary>
    public double CpuUsagePercent { get; set; }

    /// <summary>
    /// Gets or sets the throughput in operations per second.
    /// </summary>
    public double? ThroughputOpsPerSecond { get; set; }

    /// <summary>
    /// Gets or sets additional custom metrics.
    /// </summary>
    public Dictionary<string, double> CustomMetrics { get; set; } = new();
}

/// <summary>
/// Represents a performance baseline recorded for regression analysis.
/// </summary>
public class PerformanceBaseline
{
    /// <summary>
    /// Gets or sets the test name.
    /// </summary>
    public string TestName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the version identifier.
    /// </summary>
    public string Version { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timestamp when the baseline was recorded.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the performance metrics.
    /// </summary>
    public PerformanceMetrics Metrics { get; set; } = new();

    /// <summary>
    /// Gets or sets the environment information.
    /// </summary>
    public EnvironmentInfo Environment { get; set; } = new();
}

/// <summary>
/// Represents environment information for a performance baseline.
/// </summary>
public class EnvironmentInfo
{
    /// <summary>
    /// Gets or sets the operating system information.
    /// </summary>
    public string OperatingSystem { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the architecture information.
    /// </summary>
    public string Architecture { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the processor count.
    /// </summary>
    public int ProcessorCount { get; set; }

    /// <summary>
    /// Gets or sets the .NET version.
    /// </summary>
    public string DotNetVersion { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the machine name.
    /// </summary>
    public string MachineName { get; set; } = string.Empty;
}

/// <summary>
/// Configuration for performance regression detection.
/// </summary>
public class PerformanceRegressionConfig
{
    /// <summary>
    /// Gets or sets the threshold for execution time regression (percentage).
    /// </summary>
    public double ExecutionTimeThreshold { get; set; } = 0.15; // 15% increase

    /// <summary>
    /// Gets or sets the threshold for memory usage regression (percentage).
    /// </summary>
    public double MemoryUsageThreshold { get; set; } = 0.20; // 20% increase

    /// <summary>
    /// Gets or sets the threshold for CPU usage regression (percentage).
    /// </summary>
    public double CpuUsageThreshold { get; set; } = 0.25; // 25% increase

    /// <summary>
    /// Gets or sets the threshold for throughput regression (percentage).
    /// </summary>
    public double ThroughputThreshold { get; set; } = 0.10; // 10% decrease

    /// <summary>
    /// Gets or sets the maximum number of baselines to keep per test.
    /// </summary>
    public int MaxBaselinesPerTest { get; set; } = 50;

    /// <summary>
    /// Gets or sets the number of days to retain baseline data.
    /// </summary>
    public int RetentionDays { get; set; } = 90;
}

/// <summary>
/// Results of regression analysis comparing current metrics to baselines.
/// </summary>
public class RegressionAnalysisResult
{
    /// <summary>
    /// Gets or sets the test name.
    /// </summary>
    public string TestName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether a regression was detected.
    /// </summary>
    public bool HasRegression { get; set; }

    /// <summary>
    /// Gets or sets the analysis message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current performance metrics.
    /// </summary>
    public PerformanceMetrics CurrentMetrics { get; set; } = new();

    /// <summary>
    /// Gets or sets the baseline metrics used for comparison.
    /// </summary>
    public PerformanceMetrics? BaselineMetrics { get; set; }

    /// <summary>
    /// Gets or sets the number of available baselines.
    /// </summary>
    public int AvailableBaselines { get; set; }

    /// <summary>
    /// Gets or sets the list of detected regressions.
    /// </summary>
    public List<MetricRegression> Regressions { get; set; } = new();
}

/// <summary>
/// Represents a regression detected in a specific performance metric.
/// </summary>
public class MetricRegression
{
    /// <summary>
    /// Gets or sets the name of the metric.
    /// </summary>
    public string MetricName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the current value of the metric.
    /// </summary>
    public double CurrentValue { get; set; }

    /// <summary>
    /// Gets or sets the baseline value of the metric.
    /// </summary>
    public double BaselineValue { get; set; }

    /// <summary>
    /// Gets or sets the percentage change from baseline.
    /// </summary>
    public double PercentageChange { get; set; }

    /// <summary>
    /// Gets or sets the severity of the regression.
    /// </summary>
    public RegressionSeverity Severity { get; set; }
}

/// <summary>
/// Severity levels for performance regressions.
/// </summary>
public enum RegressionSeverity
{
    /// <summary>
    /// No regression.
    /// </summary>
    None,

    /// <summary>
    /// Minor regression within acceptable bounds.
    /// </summary>
    Minor,

    /// <summary>
    /// Major regression requiring attention.
    /// </summary>
    Major,

    /// <summary>
    /// Critical regression requiring immediate action.
    /// </summary>
    Critical
}

/// <summary>
/// Results of performance trend analysis over time.
/// </summary>
public class PerformanceTrendAnalysis
{
    /// <summary>
    /// Gets or sets the test name.
    /// </summary>
    public string TestName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the analysis is valid.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Gets or sets the analysis message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of data points used in the analysis.
    /// </summary>
    public int DataPoints { get; set; }

    /// <summary>
    /// Gets or sets the time span covered by the analysis.
    /// </summary>
    public TimeSpan TimeSpan { get; set; }

    /// <summary>
    /// Gets or sets the execution time trend (slope of linear regression).
    /// </summary>
    public double ExecutionTimeTrend { get; set; }

    /// <summary>
    /// Gets or sets the memory usage trend.
    /// </summary>
    public double MemoryUsageTrend { get; set; }

    /// <summary>
    /// Gets or sets the CPU usage trend.
    /// </summary>
    public double CpuUsageTrend { get; set; }

    /// <summary>
    /// Gets or sets the throughput trend.
    /// </summary>
    public double? ThroughputTrend { get; set; }

    /// <summary>
    /// Gets or sets the first baseline in the trend.
    /// </summary>
    public PerformanceBaseline? FirstBaseline { get; set; }

    /// <summary>
    /// Gets or sets the latest baseline in the trend.
    /// </summary>
    public PerformanceBaseline? LatestBaseline { get; set; }
}