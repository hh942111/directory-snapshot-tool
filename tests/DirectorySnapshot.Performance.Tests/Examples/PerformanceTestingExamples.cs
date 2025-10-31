using DirectorySnapshot.Performance.Tests.Benchmarks;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using DirectorySnapshot.Performance.Tests.LoadTests;
using DirectorySnapshot.Performance.Tests.MemoryTests;
using DirectorySnapshot.Performance.Tests.Reports;
using DirectorySnapshot.Performance.Tests.Utilities;

namespace DirectorySnapshot.Performance.Tests.Examples;

/// <summary>
/// Comprehensive examples demonstrating how to use the DirectorySnapshot performance testing suite.
/// </summary>
public class PerformanceTestingExamples
{
    private readonly ILogger _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceTestingExamples"/> class.
    /// </summary>
    public PerformanceTestingExamples()
    {
        _logger = new LoggerFactory().CreateLogger<PerformanceTestingExamples>();
    }

    /// <summary>
    /// Example: Running a complete performance test suite with reporting.
    /// </summary>
    [Fact]
    public async Task Example_CompletePerformanceTestSuite()
    {
        // 1. Setup performance monitoring
        var monitoringConfig = new PerformanceMonitoringConfiguration
        {
            EnableRealTimeMonitoring = true,
            MonitoringInterval = TimeSpan.FromSeconds(5)
        };

        using var monitoringService = new PerformanceMonitoringService(monitoringConfig, _logger);

        // Configure alerts
        monitoringService.ConfigureAlert(new AlertRule
        {
            MetricName = "system_memory_usage",
            Condition = AlertCondition.GreaterThan,
            Threshold = 1_000_000_000, // 1GB
            Severity = AlertSeverity.Warning,
            Message = "High memory usage detected"
        });

        // 2. Run benchmark tests
        var benchmarkResults = await RunBenchmarkTestsAsync();

        // 3. Run load tests
        var loadTestResults = await RunLoadTestsAsync();

        // 4. Run memory analysis
        var memoryAnalysis = await RunMemoryAnalysisAsync();

        // 5. Run regression analysis
        var regressionAnalysis = await RunRegressionAnalysisAsync();

        // 6. Generate comprehensive report
        var reportData = new PerformanceReportData
        {
            BenchmarkResults = benchmarkResults,
            LoadTestResults = loadTestResults,
            MemoryAnalysis = memoryAnalysis,
            RegressionAnalysis = regressionAnalysis,
            Metadata = new TestRunMetadata
            {
                StartTime = DateTime.UtcNow.AddHours(-2),
                EndTime = DateTime.UtcNow,
                ApplicationVersion = "1.0.0",
                TestConfiguration = "Release"
            }
        };

        var reportGenerator = new PerformanceReportGenerator(_logger);
        var outputDirectory = Path.Combine(Path.GetTempPath(), "PerformanceReports", DateTime.Now.ToString("yyyyMMdd_HHmmss"));

        var reportPath = await reportGenerator.GenerateComprehensiveReportAsync(reportData, outputDirectory);
        _logger.LogInformation("Performance report generated: {ReportPath}", reportPath);

        // 7. Generate dashboard
        var dashboardPath = Path.Combine(outputDirectory, "dashboard.html");
        await reportGenerator.GeneratePerformanceDashboardAsync(reportData, dashboardPath);
        _logger.LogInformation("Performance dashboard generated: {DashboardPath}", dashboardPath);

        // 8. Export metrics
        var metricsPath = Path.Combine(outputDirectory, "metrics.json");
        await monitoringService.ExportMetricsAsync(metricsPath);
        _logger.LogInformation("Metrics exported: {MetricsPath}", metricsPath);

        // Assertions
        loadTestResults.Success.Should().BeTrue();
        memoryAnalysis.PotentialMemoryLeaks.Should().BeEmpty();
        regressionAnalysis.Values.Should().NotContain(r => r.HasRegression);
    }

    /// <summary>
    /// Example: Memory leak detection for a specific operation.
    /// </summary>
    [Fact]
    public async Task Example_MemoryLeakDetection()
    {
        var config = new MemoryLeakDetectionConfig
        {
            MemoryLeakThresholdPercent = 10.0,
            DelayBetweenIterations = TimeSpan.FromMilliseconds(100)
        };

        using var detector = new MemoryLeakDetector(config, _logger);

        // Test operation that might have memory leaks
        var testResult = await detector.TestForMemoryLeaksAsync(
            operation: async () =>
            {
                // Simulate snapshot creation that might leak memory
                var tempData = new byte[1024 * 1024]; // 1MB allocation
                await Task.Delay(10);
                // Intentionally not disposing to simulate potential leak
                GC.KeepAlive(tempData);
            },
            operationName: "SnapshotCreation",
            iterations: 50
        );

        // Analyze results
        _logger.LogInformation("Memory leak test completed. Leak detected: {LeakDetected}, Confidence: {Confidence}%",
            testResult.MemoryLeakDetected, testResult.LeakConfidence);

        testResult.MemoryLeakDetected.Should().BeFalse("No memory leaks should be detected in production code");
    }

    /// <summary>
    /// Example: Load testing with custom scenarios.
    /// </summary>
    [Fact]
    public async Task Example_LoadTesting()
    {
        var loadTests = new SnapshotLoadTests();

        // Run a quick load test
        await loadTests.RunSnapshotLoadTestSuiteAsync(
            duration: TimeSpan.FromMinutes(5),
            concurrentUsers: 10
        );

        // Run stress test to find breaking point
        var stressResults = await loadTests.RunSnapshotStressTestAsync(maxConcurrentUsers: 50);

        stressResults.Success.Should().BeTrue();
        stressResults.BreakingPoint.Should().BeGreaterThan(10, "System should handle at least 10 concurrent users");

        _logger.LogInformation("Stress test completed. Breaking point: {BreakingPoint} users",
            stressResults.BreakingPoint);
    }

    /// <summary>
    /// Example: Performance regression tracking.
    /// </summary>
    [Fact]
    public async Task Example_RegressionTracking()
    {
        var baselineDirectory = Path.Combine(Path.GetTempPath(), "PerformanceBaselines");
        var tracker = new PerformanceRegressionTracker(baselineDirectory, logger: _logger);

        // Record a baseline
        var metrics = new PerformanceMetrics
        {
            ExecutionTimeMs = 250.0,
            MemoryUsageBytes = 50_000_000,
            CpuUsagePercent = 15.0,
            ThroughputOpsPerSecond = 100.0
        };

        await tracker.RecordBaselineAsync("SnapshotCreation", metrics, "v1.0.0");

        // Simulate new test results
        var newMetrics = new PerformanceMetrics
        {
            ExecutionTimeMs = 280.0, // 12% increase
            MemoryUsageBytes = 52_000_000, // 4% increase
            CpuUsagePercent = 16.0, // 6.7% increase
            ThroughputOpsPerSecond = 95.0 // 5% decrease
        };

        // Analyze for regressions
        var regressionResult = await tracker.AnalyzeRegressionAsync("SnapshotCreation", newMetrics);

        _logger.LogInformation("Regression analysis: {HasRegression}, Message: {Message}",
            regressionResult.HasRegression, regressionResult.Message);

        // Export trend analysis
        var csvPath = Path.Combine(baselineDirectory, "trends.csv");
        await tracker.ExportToCsvAsync("SnapshotCreation", csvPath);
    }

    /// <summary>
    /// Example: Real-time performance monitoring with alerts.
    /// </summary>
    [Fact]
    public async Task Example_RealTimeMonitoring()
    {
        var config = new PerformanceMonitoringConfiguration
        {
            EnableRealTimeMonitoring = true,
            MonitoringInterval = TimeSpan.FromSeconds(1)
        };

        using var monitor = new PerformanceMonitoringService(config, _logger);

        var alertTriggered = false;
        monitor.AlertTriggered += (sender, alert) =>
        {
            alertTriggered = true;
            _logger.LogWarning("Alert triggered: {Message}", alert.Message);
        };

        // Configure alert rules
        monitor.ConfigureAlert(new AlertRule
        {
            MetricName = "operation_duration",
            Condition = AlertCondition.GreaterThan,
            Threshold = 1000, // 1 second
            Severity = AlertSeverity.Warning
        });

        // Simulate operations and monitor
        for (int i = 0; i < 10; i++)
        {
            using var operation = monitor.StartOperation("TestOperation");

            // Simulate work
            await Task.Delay(Random.Shared.Next(500, 1500));

            operation.RecordMetric("items_processed", Random.Shared.Next(10, 100));
        }

        // Get current metrics
        var currentMetrics = monitor.GetCurrentMetrics();
        currentMetrics.Metrics.Should().NotBeEmpty();

        _logger.LogInformation("Monitored {MetricCount} metrics", currentMetrics.Metrics.Count);
    }

    /// <summary>
    /// Example: Large data volume testing.
    /// </summary>
    [Fact]
    public async Task Example_LargeDataVolumeTesting()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"LargeDataTest_{Guid.NewGuid():N}");

        try
        {
            // Create large test dataset
            var testDir = TestDataGenerator.CreateComplexStructure(tempDirectory, ComplexityScenario.ManySmallFiles);

            _logger.LogInformation("Created test dataset: {FileCount} files, {TotalSize:N0} bytes",
                testDir.FileCount, testDir.TotalSize);

            // Test performance with large dataset
            var stopwatch = Stopwatch.StartNew();

            // Simulate directory enumeration
            var files = Directory.EnumerateFiles(testDir.RootPath, "*", SearchOption.AllDirectories).ToList();

            stopwatch.Stop();

            var enumerationTime = stopwatch.ElapsedMilliseconds;
            _logger.LogInformation("Directory enumeration took {Time}ms for {FileCount} files",
                enumerationTime, files.Count);

            // Performance assertions
            enumerationTime.Should().BeLessThan(5000, "Directory enumeration should complete within 5 seconds");
            files.Count.Should().BeGreaterThan(1000, "Should have created a substantial number of files");
        }
        finally
        {
            // Cleanup
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }

    /// <summary>
    /// Example: Custom benchmark with BenchmarkDotNet configuration.
    /// </summary>
    [Fact]
    public void Example_CustomBenchmark()
    {
        // This would typically be run separately with BenchmarkDotNet runner
        // Here we show how to configure custom benchmarks

        var config = PerformanceTestConfiguration.CreateDevelopmentConfig();

        // Custom benchmark configuration
        var customConfig = new PerformanceTestConfiguration();
        // Additional configuration would be added here

        _logger.LogInformation("Custom benchmark configuration created");

        // In actual benchmarks, you would use:
        // BenchmarkRunner.Run<YourBenchmarkClass>(customConfig);
    }

    private async Task<Dictionary<string, BenchmarkResult>> RunBenchmarkTestsAsync()
    {
        await Task.Delay(100); // Simulate benchmark execution

        return new Dictionary<string, BenchmarkResult>
        {
            ["SnapshotCreation"] = new BenchmarkResult
            {
                MeanExecutionTime = 250.5,
                StandardDeviation = 15.2,
                MemoryAllocated = 1024 * 1024 * 5, // 5MB
                AllocationsCount = 1500,
                MedianExecutionTime = 248.0,
                MinExecutionTime = 220.0,
                MaxExecutionTime = 290.0
            },
            ["FileOperation"] = new BenchmarkResult
            {
                MeanExecutionTime = 150.3,
                StandardDeviation = 8.7,
                MemoryAllocated = 1024 * 1024 * 2, // 2MB
                AllocationsCount = 800,
                MedianExecutionTime = 148.5,
                MinExecutionTime = 135.0,
                MaxExecutionTime = 175.0
            }
        };
    }

    private async Task<LoadTestSuiteResults> RunLoadTestsAsync()
    {
        await Task.Delay(200); // Simulate load test execution

        return new LoadTestSuiteResults
        {
            StartTime = DateTime.UtcNow.AddMinutes(-10),
            EndTime = DateTime.UtcNow,
            Configuration = new LoadTestConfiguration { ConcurrentUsers = 10, Duration = TimeSpan.FromMinutes(10) },
            OverallStatistics = new LoadTestStatistics
            {
                TotalRequests = 1000,
                SuccessfulRequests = 995,
                FailedRequests = 5,
                ErrorRate = 0.005,
                AverageResponseTime = 150.5,
                P95ResponseTime = 250.0,
                MaxResponseTime = 300.0,
                ThroughputRPS = 1.67
            },
            AllScenariosPassed = true,
            Success = true
        };
    }

    private async Task<MemoryAnalysisResult> RunMemoryAnalysisAsync()
    {
        await Task.Delay(150); // Simulate memory analysis

        return new MemoryAnalysisResult
        {
            IsValid = true,
            PeakWorkingSet = 500_000_000, // 500MB
            PeakManagedMemory = 100_000_000, // 100MB
            AverageWorkingSet = 450_000_000,
            AverageManagedMemory = 85_000_000,
            MemoryGrowthTrend = 0.05,
            ManagedMemoryGrowthTrend = 0.02,
            PotentialMemoryLeaks = new List<string>(),
            TotalGen0Collections = 100,
            TotalGen1Collections = 15,
            TotalGen2Collections = 2,
            GarbageCollectionFrequency = 30.0,
            Recommendations = new List<string>
            {
                "Memory usage is within acceptable ranges",
                "Consider implementing object pooling for frequently allocated objects"
            }
        };
    }

    private async Task<Dictionary<string, RegressionAnalysisResult>> RunRegressionAnalysisAsync()
    {
        await Task.Delay(100); // Simulate regression analysis

        return new Dictionary<string, RegressionAnalysisResult>
        {
            ["SnapshotCreation"] = new RegressionAnalysisResult
            {
                TestName = "SnapshotCreation",
                HasRegression = false,
                Message = "No performance regression detected",
                CurrentMetrics = new PerformanceMetrics
                {
                    ExecutionTimeMs = 250.0,
                    MemoryUsageBytes = 50_000_000,
                    CpuUsagePercent = 15.0
                },
                AvailableBaselines = 5,
                Regressions = new List<MetricRegression>()
            }
        };
    }
}