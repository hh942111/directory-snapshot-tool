using System.Text.Json;
using CsvHelper;
using System.Globalization;

namespace DirectorySnapshot.Performance.Tests.Infrastructure;

/// <summary>
/// Tracks performance metrics over time to detect regressions.
/// </summary>
public class PerformanceRegressionTracker
{
    private readonly string _baselineDirectory;
    private readonly ILogger _logger;
    private readonly PerformanceRegressionConfig _config;

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceRegressionTracker"/> class.
    /// </summary>
    /// <param name="baselineDirectory">Directory to store baseline performance data.</param>
    /// <param name="config">Configuration for regression detection.</param>
    /// <param name="logger">Logger for tracking operations.</param>
    public PerformanceRegressionTracker(string baselineDirectory, PerformanceRegressionConfig? config = null, ILogger? logger = null)
    {
        _baselineDirectory = baselineDirectory;
        _config = config ?? new PerformanceRegressionConfig();
        _logger = logger ?? new LoggerFactory().CreateLogger<PerformanceRegressionTracker>();

        Directory.CreateDirectory(_baselineDirectory);
    }

    /// <summary>
    /// Records a performance baseline for future comparisons.
    /// </summary>
    /// <param name="testName">Name of the performance test.</param>
    /// <param name="metrics">Performance metrics to record.</param>
    /// <param name="version">Version identifier for the baseline.</param>
    /// <returns>Task representing the recording operation.</returns>
    public async Task RecordBaselineAsync(string testName, PerformanceMetrics metrics, string? version = null)
    {
        version ??= DateTime.UtcNow.ToString("yyyy-MM-dd_HH-mm-ss");

        var baseline = new PerformanceBaseline
        {
            TestName = testName,
            Version = version,
            Timestamp = DateTime.UtcNow,
            Metrics = metrics,
            Environment = GetEnvironmentInfo()
        };

        var baselineFile = GetBaselineFilePath(testName);
        var baselines = await LoadBaselinesAsync(baselineFile);
        baselines.Add(baseline);

        // Keep only the latest N baselines to avoid excessive storage
        if (baselines.Count > _config.MaxBaselinesPerTest)
        {
            baselines = baselines.OrderByDescending(b => b.Timestamp)
                               .Take(_config.MaxBaselinesPerTest)
                               .ToList();
        }

        await SaveBaselinesAsync(baselineFile, baselines);

        _logger.LogInformation("Recorded performance baseline for {TestName} version {Version}", testName, version);
    }

    /// <summary>
    /// Compares current performance metrics against baselines to detect regressions.
    /// </summary>
    /// <param name="testName">Name of the performance test.</param>
    /// <param name="currentMetrics">Current performance metrics.</param>
    /// <returns>Regression analysis results.</returns>
    public async Task<RegressionAnalysisResult> AnalyzeRegressionAsync(string testName, PerformanceMetrics currentMetrics)
    {
        var baselineFile = GetBaselineFilePath(testName);
        var baselines = await LoadBaselinesAsync(baselineFile);

        if (baselines.Count == 0)
        {
            return new RegressionAnalysisResult
            {
                TestName = testName,
                HasRegression = false,
                Message = "No baselines available for comparison",
                CurrentMetrics = currentMetrics
            };
        }

        var result = new RegressionAnalysisResult
        {
            TestName = testName,
            CurrentMetrics = currentMetrics,
            AvailableBaselines = baselines.Count
        };

        // Compare against the most recent baseline
        var latestBaseline = baselines.OrderByDescending(b => b.Timestamp).First();
        result.BaselineMetrics = latestBaseline.Metrics;

        // Analyze each metric for regressions
        var regressions = new List<MetricRegression>();

        // Execution time regression
        if (IsRegression(currentMetrics.ExecutionTimeMs, latestBaseline.Metrics.ExecutionTimeMs, _config.ExecutionTimeThreshold))
        {
            regressions.Add(new MetricRegression
            {
                MetricName = "ExecutionTime",
                CurrentValue = currentMetrics.ExecutionTimeMs,
                BaselineValue = latestBaseline.Metrics.ExecutionTimeMs,
                PercentageChange = CalculatePercentageChange(currentMetrics.ExecutionTimeMs, latestBaseline.Metrics.ExecutionTimeMs),
                Severity = GetRegressionSeverity(currentMetrics.ExecutionTimeMs, latestBaseline.Metrics.ExecutionTimeMs, _config.ExecutionTimeThreshold)
            });
        }

        // Memory usage regression
        if (IsRegression(currentMetrics.MemoryUsageBytes, latestBaseline.Metrics.MemoryUsageBytes, _config.MemoryUsageThreshold))
        {
            regressions.Add(new MetricRegression
            {
                MetricName = "MemoryUsage",
                CurrentValue = currentMetrics.MemoryUsageBytes,
                BaselineValue = latestBaseline.Metrics.MemoryUsageBytes,
                PercentageChange = CalculatePercentageChange(currentMetrics.MemoryUsageBytes, latestBaseline.Metrics.MemoryUsageBytes),
                Severity = GetRegressionSeverity(currentMetrics.MemoryUsageBytes, latestBaseline.Metrics.MemoryUsageBytes, _config.MemoryUsageThreshold)
            });
        }

        // CPU usage regression
        if (IsRegression(currentMetrics.CpuUsagePercent, latestBaseline.Metrics.CpuUsagePercent, _config.CpuUsageThreshold))
        {
            regressions.Add(new MetricRegression
            {
                MetricName = "CpuUsage",
                CurrentValue = currentMetrics.CpuUsagePercent,
                BaselineValue = latestBaseline.Metrics.CpuUsagePercent,
                PercentageChange = CalculatePercentageChange(currentMetrics.CpuUsagePercent, latestBaseline.Metrics.CpuUsagePercent),
                Severity = GetRegressionSeverity(currentMetrics.CpuUsagePercent, latestBaseline.Metrics.CpuUsagePercent, _config.CpuUsageThreshold)
            });
        }

        // Throughput regression (lower is worse)
        if (currentMetrics.ThroughputOpsPerSecond.HasValue && latestBaseline.Metrics.ThroughputOpsPerSecond.HasValue)
        {
            var throughputRegression = (latestBaseline.Metrics.ThroughputOpsPerSecond.Value - currentMetrics.ThroughputOpsPerSecond.Value)
                                     / latestBaseline.Metrics.ThroughputOpsPerSecond.Value;

            if (throughputRegression > _config.ThroughputThreshold)
            {
                regressions.Add(new MetricRegression
                {
                    MetricName = "Throughput",
                    CurrentValue = currentMetrics.ThroughputOpsPerSecond.Value,
                    BaselineValue = latestBaseline.Metrics.ThroughputOpsPerSecond.Value,
                    PercentageChange = -throughputRegression * 100, // Negative because lower throughput is worse
                    Severity = GetRegressionSeverity(throughputRegression, 0, _config.ThroughputThreshold)
                });
            }
        }

        result.Regressions = regressions;
        result.HasRegression = regressions.Count > 0;

        if (result.HasRegression)
        {
            result.Message = $"Performance regression detected in {regressions.Count} metric(s)";
            _logger.LogWarning("Performance regression detected for {TestName}: {Message}", testName, result.Message);
        }
        else
        {
            result.Message = "No performance regression detected";
            _logger.LogInformation("No performance regression detected for {TestName}", testName);
        }

        return result;
    }

    /// <summary>
    /// Generates a performance trend analysis over time.
    /// </summary>
    /// <param name="testName">Name of the performance test.</param>
    /// <returns>Trend analysis results.</returns>
    public async Task<PerformanceTrendAnalysis> AnalyzeTrendAsync(string testName)
    {
        var baselineFile = GetBaselineFilePath(testName);
        var baselines = await LoadBaselinesAsync(baselineFile);

        if (baselines.Count < 3) // Need at least 3 data points for trend analysis
        {
            return new PerformanceTrendAnalysis
            {
                TestName = testName,
                IsValid = false,
                Message = "Insufficient data points for trend analysis (minimum 3 required)"
            };
        }

        var orderedBaselines = baselines.OrderBy(b => b.Timestamp).ToList();

        return new PerformanceTrendAnalysis
        {
            TestName = testName,
            IsValid = true,
            DataPoints = orderedBaselines.Count,
            TimeSpan = orderedBaselines.Last().Timestamp - orderedBaselines.First().Timestamp,
            ExecutionTimeTrend = CalculateTrend(orderedBaselines.Select(b => (double)b.Metrics.ExecutionTimeMs).ToArray()),
            MemoryUsageTrend = CalculateTrend(orderedBaselines.Select(b => (double)b.Metrics.MemoryUsageBytes).ToArray()),
            CpuUsageTrend = CalculateTrend(orderedBaselines.Select(b => (double)b.Metrics.CpuUsagePercent).ToArray()),
            ThroughputTrend = orderedBaselines.All(b => b.Metrics.ThroughputOpsPerSecond.HasValue)
                ? CalculateTrend(orderedBaselines.Select(b => (double)b.Metrics.ThroughputOpsPerSecond!.Value).ToArray())
                : null,
            FirstBaseline = orderedBaselines.First(),
            LatestBaseline = orderedBaselines.Last()
        };
    }

    /// <summary>
    /// Exports performance data to CSV format for external analysis.
    /// </summary>
    /// <param name="testName">Name of the performance test.</param>
    /// <param name="outputPath">Path where to save the CSV file.</param>
    /// <returns>Task representing the export operation.</returns>
    public async Task ExportToCsvAsync(string testName, string outputPath)
    {
        var baselineFile = GetBaselineFilePath(testName);
        var baselines = await LoadBaselinesAsync(baselineFile);

        using var writer = new StringWriter();
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        // Write CSV headers
        csv.WriteField("Timestamp");
        csv.WriteField("Version");
        csv.WriteField("ExecutionTimeMs");
        csv.WriteField("MemoryUsageBytes");
        csv.WriteField("CpuUsagePercent");
        csv.WriteField("ThroughputOpsPerSecond");
        csv.WriteField("OS");
        csv.WriteField("Architecture");
        csv.WriteField("ProcessorCount");
        csv.NextRecord();

        // Write data rows
        foreach (var baseline in baselines.OrderBy(b => b.Timestamp))
        {
            csv.WriteField(baseline.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"));
            csv.WriteField(baseline.Version);
            csv.WriteField(baseline.Metrics.ExecutionTimeMs);
            csv.WriteField(baseline.Metrics.MemoryUsageBytes);
            csv.WriteField(baseline.Metrics.CpuUsagePercent);
            csv.WriteField(baseline.Metrics.ThroughputOpsPerSecond?.ToString() ?? "");
            csv.WriteField(baseline.Environment.OperatingSystem);
            csv.WriteField(baseline.Environment.Architecture);
            csv.WriteField(baseline.Environment.ProcessorCount);
            csv.NextRecord();
        }

        await File.WriteAllTextAsync(outputPath, writer.ToString());
        _logger.LogInformation("Exported performance data for {TestName} to {OutputPath}", testName, outputPath);
    }

    /// <summary>
    /// Cleans up old baseline data based on configuration.
    /// </summary>
    /// <returns>Task representing the cleanup operation.</returns>
    public async Task CleanupOldBaselinesAsync()
    {
        var files = Directory.GetFiles(_baselineDirectory, "*.json");
        var cleanedCount = 0;

        foreach (var file in files)
        {
            var baselines = await LoadBaselinesAsync(file);
            var cutoffDate = DateTime.UtcNow.AddDays(-_config.RetentionDays);
            var filteredBaselines = baselines.Where(b => b.Timestamp > cutoffDate).ToList();

            if (filteredBaselines.Count < baselines.Count)
            {
                await SaveBaselinesAsync(file, filteredBaselines);
                cleanedCount += baselines.Count - filteredBaselines.Count;
            }
        }

        if (cleanedCount > 0)
        {
            _logger.LogInformation("Cleaned up {CleanedCount} old baseline records", cleanedCount);
        }
    }

    private string GetBaselineFilePath(string testName)
    {
        var safeTestName = string.Join("_", testName.Split(Path.GetInvalidFileNameChars()));
        return Path.Combine(_baselineDirectory, $"{safeTestName}_baselines.json");
    }

    private async Task<List<PerformanceBaseline>> LoadBaselinesAsync(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return new List<PerformanceBaseline>();
        }

        try
        {
            var json = await File.ReadAllTextAsync(filePath);
            return JsonSerializer.Deserialize<List<PerformanceBaseline>>(json) ?? new List<PerformanceBaseline>();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load baselines from {FilePath}", filePath);
            return new List<PerformanceBaseline>();
        }
    }

    private async Task SaveBaselinesAsync(string filePath, List<PerformanceBaseline> baselines)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(baselines, options);
        await File.WriteAllTextAsync(filePath, json);
    }

    private static bool IsRegression(double currentValue, double baselineValue, double threshold)
    {
        if (baselineValue == 0) return false;

        var percentageChange = (currentValue - baselineValue) / baselineValue;
        return percentageChange > threshold;
    }

    private static double CalculatePercentageChange(double currentValue, double baselineValue)
    {
        if (baselineValue == 0) return 0;
        return ((currentValue - baselineValue) / baselineValue) * 100;
    }

    private static RegressionSeverity GetRegressionSeverity(double currentValue, double baselineValue, double threshold)
    {
        var percentageChange = Math.Abs((currentValue - baselineValue) / baselineValue);

        if (percentageChange > threshold * 3) return RegressionSeverity.Critical;
        if (percentageChange > threshold * 2) return RegressionSeverity.Major;
        if (percentageChange > threshold) return RegressionSeverity.Minor;

        return RegressionSeverity.None;
    }

    private static double CalculateTrend(double[] values)
    {
        if (values.Length < 2) return 0;

        var n = values.Length;
        var xValues = Enumerable.Range(0, n).Select(i => (double)i).ToArray();

        var sumX = xValues.Sum();
        var sumY = values.Sum();
        var sumXY = xValues.Zip(values, (x, y) => x * y).Sum();
        var sumXX = xValues.Sum(x => x * x);

        // Linear regression: y = mx + b, return slope (m)
        var slope = (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
        return slope;
    }

    private static EnvironmentInfo GetEnvironmentInfo()
    {
        return new EnvironmentInfo
        {
            OperatingSystem = Environment.OSVersion.ToString(),
            Architecture = Environment.OSVersion.Platform.ToString(),
            ProcessorCount = Environment.ProcessorCount,
            DotNetVersion = Environment.Version.ToString(),
            MachineName = Environment.MachineName
        };
    }
}