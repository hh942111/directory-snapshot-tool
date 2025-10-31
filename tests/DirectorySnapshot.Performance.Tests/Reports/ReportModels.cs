using DirectorySnapshot.Performance.Tests.Infrastructure;
using DirectorySnapshot.Performance.Tests.LoadTests;
using DirectorySnapshot.Performance.Tests.MemoryTests;

namespace DirectorySnapshot.Performance.Tests.Reports;

/// <summary>
/// Comprehensive data structure for performance reports.
/// </summary>
public class PerformanceReportData
{
    /// <summary>
    /// Gets or sets the benchmark test results.
    /// </summary>
    public Dictionary<string, BenchmarkResult> BenchmarkResults { get; set; } = new();

    /// <summary>
    /// Gets or sets the load test results.
    /// </summary>
    public LoadTestSuiteResults? LoadTestResults { get; set; }

    /// <summary>
    /// Gets or sets the memory analysis results.
    /// </summary>
    public MemoryAnalysisResult? MemoryAnalysis { get; set; }

    /// <summary>
    /// Gets or sets the performance trend analysis results.
    /// </summary>
    public Dictionary<string, PerformanceTrendAnalysis> TrendAnalysis { get; set; } = new();

    /// <summary>
    /// Gets or sets the regression analysis results.
    /// </summary>
    public Dictionary<string, RegressionAnalysisResult> RegressionAnalysis { get; set; } = new();

    /// <summary>
    /// Gets or sets additional metadata about the test run.
    /// </summary>
    public TestRunMetadata Metadata { get; set; } = new();
}

/// <summary>
/// Represents a single benchmark result.
/// </summary>
public class BenchmarkResult
{
    /// <summary>
    /// Gets or sets the mean execution time in milliseconds.
    /// </summary>
    public double MeanExecutionTime { get; set; }

    /// <summary>
    /// Gets or sets the standard deviation of execution time.
    /// </summary>
    public double StandardDeviation { get; set; }

    /// <summary>
    /// Gets or sets the memory allocated in bytes.
    /// </summary>
    public long MemoryAllocated { get; set; }

    /// <summary>
    /// Gets or sets the number of allocations.
    /// </summary>
    public int AllocationsCount { get; set; }

    /// <summary>
    /// Gets or sets the median execution time in milliseconds.
    /// </summary>
    public double MedianExecutionTime { get; set; }

    /// <summary>
    /// Gets or sets the minimum execution time in milliseconds.
    /// </summary>
    public double MinExecutionTime { get; set; }

    /// <summary>
    /// Gets or sets the maximum execution time in milliseconds.
    /// </summary>
    public double MaxExecutionTime { get; set; }
}

/// <summary>
/// Metadata about a test run.
/// </summary>
public class TestRunMetadata
{
    /// <summary>
    /// Gets or sets the timestamp when the test run started.
    /// </summary>
    public DateTime StartTime { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets the timestamp when the test run ended.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the version of the application being tested.
    /// </summary>
    public string ApplicationVersion { get; set; } = "1.0.0";

    /// <summary>
    /// Gets or sets the test environment information.
    /// </summary>
    public TestEnvironment Environment { get; set; } = new();

    /// <summary>
    /// Gets or sets the test configuration used.
    /// </summary>
    public string TestConfiguration { get; set; } = "Release";

    /// <summary>
    /// Gets or sets any additional notes about the test run.
    /// </summary>
    public string Notes { get; set; } = string.Empty;

    /// <summary>
    /// Gets the total duration of the test run.
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;
}

/// <summary>
/// Information about the test environment.
/// </summary>
public class TestEnvironment
{
    /// <summary>
    /// Gets or sets the operating system information.
    /// </summary>
    public string OperatingSystem { get; set; } = Environment.OSVersion.ToString();

    /// <summary>
    /// Gets or sets the processor count.
    /// </summary>
    public int ProcessorCount { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Gets or sets the total physical memory in bytes.
    /// </summary>
    public long TotalPhysicalMemory { get; set; }

    /// <summary>
    /// Gets or sets the .NET runtime version.
    /// </summary>
    public string DotNetVersion { get; set; } = Environment.Version.ToString();

    /// <summary>
    /// Gets or sets the machine name.
    /// </summary>
    public string MachineName { get; set; } = Environment.MachineName;

    /// <summary>
    /// Gets or sets whether the test was run in a CI/CD environment.
    /// </summary>
    public bool IsContinuousIntegration { get; set; }
}

/// <summary>
/// Represents a performance optimization recommendation.
/// </summary>
public class PerformanceRecommendation
{
    /// <summary>
    /// Gets or sets the title of the recommendation.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the detailed description of the recommendation.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the priority level of the recommendation.
    /// </summary>
    public RecommendationPriority Priority { get; set; }

    /// <summary>
    /// Gets or sets the category of the recommendation.
    /// </summary>
    public RecommendationCategory Category { get; set; }

    /// <summary>
    /// Gets or sets the implementation steps for the recommendation.
    /// </summary>
    public List<string> ImplementationSteps { get; set; } = new();

    /// <summary>
    /// Gets or sets the expected impact of implementing the recommendation.
    /// </summary>
    public string ExpectedImpact { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the estimated effort required to implement the recommendation.
    /// </summary>
    public ImplementationEffort EstimatedEffort { get; set; }

    /// <summary>
    /// Gets or sets any relevant code examples or documentation links.
    /// </summary>
    public List<string> CodeExamples { get; set; } = new();
}

/// <summary>
/// Priority levels for performance recommendations.
/// </summary>
public enum RecommendationPriority
{
    /// <summary>
    /// Low priority - nice to have improvements.
    /// </summary>
    Low,

    /// <summary>
    /// Medium priority - should be addressed in the next release cycle.
    /// </summary>
    Medium,

    /// <summary>
    /// High priority - should be addressed soon.
    /// </summary>
    High,

    /// <summary>
    /// Critical priority - requires immediate attention.
    /// </summary>
    Critical
}

/// <summary>
/// Categories for performance recommendations.
/// </summary>
public enum RecommendationCategory
{
    /// <summary>
    /// General performance improvements.
    /// </summary>
    Performance,

    /// <summary>
    /// Memory usage and management improvements.
    /// </summary>
    Memory,

    /// <summary>
    /// Scalability improvements.
    /// </summary>
    Scalability,

    /// <summary>
    /// Reliability and error handling improvements.
    /// </summary>
    Reliability,

    /// <summary>
    /// Monitoring and observability improvements.
    /// </summary>
    Monitoring,

    /// <summary>
    /// Testing and quality assurance improvements.
    /// </summary>
    Testing,

    /// <summary>
    /// Architecture and design improvements.
    /// </summary>
    Architecture
}

/// <summary>
/// Estimated effort levels for implementing recommendations.
/// </summary>
public enum ImplementationEffort
{
    /// <summary>
    /// Low effort - can be implemented quickly.
    /// </summary>
    Low,

    /// <summary>
    /// Medium effort - requires moderate time and resources.
    /// </summary>
    Medium,

    /// <summary>
    /// High effort - requires significant time and resources.
    /// </summary>
    High,

    /// <summary>
    /// Very high effort - major undertaking requiring planning.
    /// </summary>
    VeryHigh
}

/// <summary>
/// Represents a quick optimization suggestion for immediate implementation.
/// </summary>
public class QuickOptimizationSuggestion
{
    /// <summary>
    /// Gets or sets the title of the suggestion.
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the description of the suggestion.
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the expected impact level.
    /// </summary>
    public ImpactLevel ImpactLevel { get; set; }

    /// <summary>
    /// Gets or sets the implementation effort required.
    /// </summary>
    public ImplementationEffort ImplementationEffort { get; set; }

    /// <summary>
    /// Gets or sets a code example demonstrating the optimization.
    /// </summary>
    public string CodeExample { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets additional resources or links for more information.
    /// </summary>
    public List<string> AdditionalResources { get; set; } = new();
}

/// <summary>
/// Impact levels for optimization suggestions.
/// </summary>
public enum ImpactLevel
{
    /// <summary>
    /// Low impact - minor improvement.
    /// </summary>
    Low,

    /// <summary>
    /// Medium impact - noticeable improvement.
    /// </summary>
    Medium,

    /// <summary>
    /// High impact - significant improvement.
    /// </summary>
    High,

    /// <summary>
    /// Very high impact - major improvement.
    /// </summary>
    VeryHigh
}

/// <summary>
/// Configuration for performance report generation.
/// </summary>
public class PerformanceReportConfiguration
{
    /// <summary>
    /// Gets or sets a value indicating whether to include detailed benchmark data.
    /// </summary>
    public bool IncludeDetailedBenchmarks { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include load test details.
    /// </summary>
    public bool IncludeLoadTestDetails { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include memory analysis.
    /// </summary>
    public bool IncludeMemoryAnalysis { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include performance trends.
    /// </summary>
    public bool IncludePerformanceTrends { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include regression analysis.
    /// </summary>
    public bool IncludeRegressionAnalysis { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to include optimization recommendations.
    /// </summary>
    public bool IncludeRecommendations { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to generate charts and visualizations.
    /// </summary>
    public bool GenerateCharts { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to export raw data.
    /// </summary>
    public bool ExportRawData { get; set; } = true;

    /// <summary>
    /// Gets or sets the output formats to generate.
    /// </summary>
    public List<ReportFormat> OutputFormats { get; set; } = new() { ReportFormat.Html, ReportFormat.Json };

    /// <summary>
    /// Gets or sets custom thresholds for performance metrics.
    /// </summary>
    public PerformanceThresholds Thresholds { get; set; } = new();
}

/// <summary>
/// Available report output formats.
/// </summary>
public enum ReportFormat
{
    /// <summary>
    /// HTML format with charts and styling.
    /// </summary>
    Html,

    /// <summary>
    /// JSON format for programmatic consumption.
    /// </summary>
    Json,

    /// <summary>
    /// CSV format for data analysis.
    /// </summary>
    Csv,

    /// <summary>
    /// PDF format for sharing and archiving.
    /// </summary>
    Pdf,

    /// <summary>
    /// Dashboard format for real-time monitoring.
    /// </summary>
    Dashboard
}

/// <summary>
/// Performance thresholds for determining recommendation priorities.
/// </summary>
public class PerformanceThresholds
{
    /// <summary>
    /// Gets or sets the maximum acceptable response time in milliseconds.
    /// </summary>
    public double MaxResponseTimeMs { get; set; } = 2000;

    /// <summary>
    /// Gets or sets the maximum acceptable error rate (0.0 to 1.0).
    /// </summary>
    public double MaxErrorRate { get; set; } = 0.01;

    /// <summary>
    /// Gets or sets the minimum acceptable throughput in requests per second.
    /// </summary>
    public double MinThroughputRps { get; set; } = 10;

    /// <summary>
    /// Gets or sets the maximum acceptable memory usage in bytes.
    /// </summary>
    public long MaxMemoryUsageBytes { get; set; } = 1_000_000_000; // 1GB

    /// <summary>
    /// Gets or sets the maximum acceptable memory growth trend.
    /// </summary>
    public double MaxMemoryGrowthTrend { get; set; } = 0.1;

    /// <summary>
    /// Gets or sets the maximum acceptable GC frequency per minute.
    /// </summary>
    public double MaxGcFrequencyPerMinute { get; set; } = 60;
}