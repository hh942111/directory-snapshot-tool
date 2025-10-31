using DirectorySnapshot.Performance.Tests.MemoryTests;

namespace DirectorySnapshot.Performance.Tests.LoadTests;

/// <summary>
/// Results from a stress test execution.
/// </summary>
public class StressTestResults
{
    /// <summary>
    /// Gets or sets the start time of the stress test.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the stress test.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of concurrent users tested.
    /// </summary>
    public int MaxConcurrentUsers { get; set; }

    /// <summary>
    /// Gets or sets the breaking point (concurrent users where system failed).
    /// </summary>
    public int? BreakingPoint { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the stress test completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets any exception that occurred during the test.
    /// </summary>
    public Exception? Exception { get; set; }

    /// <summary>
    /// Gets or sets the individual test steps performed.
    /// </summary>
    public List<StressTestStep> Steps { get; set; } = new();

    /// <summary>
    /// Gets the total duration of the stress test.
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// Gets the recommended maximum concurrent users based on the test.
    /// </summary>
    public int RecommendedMaxUsers => BreakingPoint.HasValue ? (int)(BreakingPoint.Value * 0.8) : MaxConcurrentUsers;
}

/// <summary>
/// Represents a single step in a stress test.
/// </summary>
public class StressTestStep
{
    /// <summary>
    /// Gets or sets the number of concurrent users for this step.
    /// </summary>
    public int ConcurrentUsers { get; set; }

    /// <summary>
    /// Gets or sets the duration of this test step.
    /// </summary>
    public TimeSpan TestDuration { get; set; }

    /// <summary>
    /// Gets or sets the load test statistics for this step.
    /// </summary>
    public LoadTestStatistics Statistics { get; set; } = new();
}

/// <summary>
/// Results from a sustained load test.
/// </summary>
public class SustainedLoadTestResults
{
    /// <summary>
    /// Gets or sets the start time of the sustained test.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the sustained test.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the planned duration of the test.
    /// </summary>
    public TimeSpan PlannedDuration { get; set; }

    /// <summary>
    /// Gets or sets the actual duration of the test.
    /// </summary>
    public TimeSpan ActualDuration { get; set; }

    /// <summary>
    /// Gets or sets the number of concurrent users maintained during the test.
    /// </summary>
    public int ConcurrentUsers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the sustained test completed successfully.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Gets or sets any exception that occurred during the test.
    /// </summary>
    public Exception? Exception { get; set; }

    /// <summary>
    /// Gets or sets the overall load test statistics.
    /// </summary>
    public LoadTestStatistics Statistics { get; set; } = new();

    /// <summary>
    /// Gets or sets the memory analysis results from the sustained test.
    /// </summary>
    public MemoryAnalysisResult? MemoryAnalysis { get; set; }

    /// <summary>
    /// Gets a value indicating whether the test completed within the planned duration.
    /// </summary>
    public bool CompletedWithinPlan => ActualDuration <= PlannedDuration.Add(TimeSpan.FromMinutes(1));

    /// <summary>
    /// Gets a value indicating whether performance degraded significantly during the test.
    /// </summary>
    public bool PerformanceDegraded => MemoryAnalysis?.MemoryGrowthTrend > 0.1 || Statistics.ErrorRate > 0.05;
}

/// <summary>
/// Key statistics extracted from load test results.
/// </summary>
public class LoadTestStatistics
{
    /// <summary>
    /// Gets or sets the total number of requests made.
    /// </summary>
    public int TotalRequests { get; set; }

    /// <summary>
    /// Gets or sets the number of successful requests.
    /// </summary>
    public int SuccessfulRequests { get; set; }

    /// <summary>
    /// Gets or sets the number of failed requests.
    /// </summary>
    public int FailedRequests { get; set; }

    /// <summary>
    /// Gets or sets the error rate (0.0 to 1.0).
    /// </summary>
    public double ErrorRate { get; set; }

    /// <summary>
    /// Gets or sets the average response time in milliseconds.
    /// </summary>
    public double AverageResponseTime { get; set; }

    /// <summary>
    /// Gets or sets the 95th percentile response time in milliseconds.
    /// </summary>
    public double P95ResponseTime { get; set; }

    /// <summary>
    /// Gets or sets the maximum response time in milliseconds.
    /// </summary>
    public double MaxResponseTime { get; set; }

    /// <summary>
    /// Gets or sets the throughput in requests per second.
    /// </summary>
    public double ThroughputRPS { get; set; }

    /// <summary>
    /// Gets the success rate as a percentage.
    /// </summary>
    public double SuccessRate => TotalRequests > 0 ? (double)SuccessfulRequests / TotalRequests : 0;
}

/// <summary>
/// Configuration for load testing scenarios.
/// </summary>
public class LoadTestConfiguration
{
    /// <summary>
    /// Gets or sets the number of concurrent users to simulate.
    /// </summary>
    public int ConcurrentUsers { get; set; } = 10;

    /// <summary>
    /// Gets or sets the duration of the load test.
    /// </summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Gets or sets the ramp-up time to reach full load.
    /// </summary>
    public TimeSpan RampUpTime { get; set; } = TimeSpan.FromMinutes(2);

    /// <summary>
    /// Gets or sets the ramp-down time to reduce load.
    /// </summary>
    public TimeSpan RampDownTime { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets the think time between user actions.
    /// </summary>
    public TimeSpan ThinkTime { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets or sets the maximum acceptable error rate.
    /// </summary>
    public double MaxErrorRate { get; set; } = 0.05; // 5%

    /// <summary>
    /// Gets or sets the maximum acceptable average response time in milliseconds.
    /// </summary>
    public double MaxAverageResponseTime { get; set; } = 5000; // 5 seconds

    /// <summary>
    /// Gets or sets the maximum acceptable 95th percentile response time in milliseconds.
    /// </summary>
    public double MaxP95ResponseTime { get; set; } = 10000; // 10 seconds

    /// <summary>
    /// Gets or sets a value indicating whether to enable memory monitoring during the test.
    /// </summary>
    public bool EnableMemoryMonitoring { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to enable performance monitoring during the test.
    /// </summary>
    public bool EnablePerformanceMonitoring { get; set; } = true;
}

/// <summary>
/// Load test scenarios that can be executed.
/// </summary>
public enum LoadTestScenario
{
    /// <summary>
    /// Basic snapshot creation under load.
    /// </summary>
    SnapshotCreation,

    /// <summary>
    /// Snapshot retrieval and listing operations.
    /// </summary>
    SnapshotRetrieval,

    /// <summary>
    /// Snapshot deletion operations.
    /// </summary>
    SnapshotDeletion,

    /// <summary>
    /// Search operations across snapshots.
    /// </summary>
    SnapshotSearch,

    /// <summary>
    /// Mixed operations simulating real-world usage.
    /// </summary>
    MixedOperations,

    /// <summary>
    /// Concurrent snapshot operations.
    /// </summary>
    ConcurrentOperations,

    /// <summary>
    /// Long-running operations testing.
    /// </summary>
    SustainedLoad,

    /// <summary>
    /// Peak load stress testing.
    /// </summary>
    StressTest
}

/// <summary>
/// Results from a comprehensive load test suite.
/// </summary>
public class LoadTestSuiteResults
{
    /// <summary>
    /// Gets or sets the start time of the test suite.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the test suite.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the configuration used for the test suite.
    /// </summary>
    public LoadTestConfiguration Configuration { get; set; } = new();

    /// <summary>
    /// Gets or sets the results for each scenario tested.
    /// </summary>
    public Dictionary<LoadTestScenario, LoadTestStatistics> ScenarioResults { get; set; } = new();

    /// <summary>
    /// Gets or sets the overall test suite statistics.
    /// </summary>
    public LoadTestStatistics OverallStatistics { get; set; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether all scenarios passed their acceptance criteria.
    /// </summary>
    public bool AllScenariosPassed { get; set; }

    /// <summary>
    /// Gets or sets the list of scenarios that failed their acceptance criteria.
    /// </summary>
    public List<LoadTestScenario> FailedScenarios { get; set; } = new();

    /// <summary>
    /// Gets or sets any exceptions that occurred during the test suite.
    /// </summary>
    public List<Exception> Exceptions { get; set; } = new();

    /// <summary>
    /// Gets or sets performance recommendations based on the test results.
    /// </summary>
    public List<string> Recommendations { get; set; } = new();

    /// <summary>
    /// Gets the total duration of the test suite.
    /// </summary>
    public TimeSpan Duration => EndTime - StartTime;

    /// <summary>
    /// Gets a value indicating whether the test suite was successful overall.
    /// </summary>
    public bool Success => AllScenariosPassed && Exceptions.Count == 0;
}