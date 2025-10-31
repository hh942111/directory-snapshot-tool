using NBomber.Contracts;
using NBomber.CSharp;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Performance.Tests.LoadTests;

/// <summary>
/// Load testing scenarios for snapshot operations using NBomber.
/// </summary>
public class SnapshotLoadTests
{
    private readonly ILogger _logger;
    private string? _tempDirectory;
    private ISnapshotService? _snapshotService;
    private IDirectoryConfigService? _directoryConfigService;
    private List<TestDirectoryInfo>? _testDirectories;
    private List<DirectoryConfigInfo>? _directoryConfigs;

    /// <summary>
    /// Initializes a new instance of the <see cref="SnapshotLoadTests"/> class.
    /// </summary>
    public SnapshotLoadTests()
    {
        _logger = new LoggerFactory().CreateLogger<SnapshotLoadTests>();
    }

    /// <summary>
    /// Runs a comprehensive load test suite for snapshot operations.
    /// </summary>
    /// <param name="duration">Duration to run the load tests.</param>
    /// <param name="concurrentUsers">Number of concurrent users to simulate.</param>
    /// <returns>Task representing the load test execution.</returns>
    public async Task RunSnapshotLoadTestSuiteAsync(TimeSpan duration, int concurrentUsers = 10)
    {
        _logger.LogInformation("Starting snapshot load test suite: Duration={Duration}, Users={Users}", duration, concurrentUsers);

        try
        {
            await SetupLoadTestEnvironmentAsync();

            var scenarios = new[]
            {
                CreateSnapshotCreationScenario(concurrentUsers),
                CreateSnapshotRetrievalScenario(concurrentUsers),
                CreateSnapshotDeletionScenario(concurrentUsers / 2), // Lower deletion rate
                CreateMixedOperationsScenario(concurrentUsers)
            };

            var testStats = NBomberRunner
                .RegisterScenarios(scenarios)
                .WithTestSuite("SnapshotLoadTests")
                .WithTestName("ComprehensiveSnapshotLoadTest")
                .Run();

            await AnalyzeLoadTestResultsAsync(testStats);
        }
        finally
        {
            await CleanupLoadTestEnvironmentAsync();
        }
    }

    /// <summary>
    /// Runs a stress test to find the breaking point of the snapshot system.
    /// </summary>
    /// <param name="maxConcurrentUsers">Maximum number of concurrent users to test.</param>
    /// <returns>Stress test results.</returns>
    public async Task<StressTestResults> RunSnapshotStressTestAsync(int maxConcurrentUsers = 100)
    {
        _logger.LogInformation("Starting snapshot stress test: MaxUsers={MaxUsers}", maxConcurrentUsers);

        var results = new StressTestResults
        {
            StartTime = DateTime.UtcNow,
            MaxConcurrentUsers = maxConcurrentUsers
        };

        try
        {
            await SetupLoadTestEnvironmentAsync();

            // Progressive load increase
            var stepSize = Math.Max(1, maxConcurrentUsers / 10);
            var currentLoad = stepSize;

            while (currentLoad <= maxConcurrentUsers)
            {
                _logger.LogInformation("Testing with {CurrentLoad} concurrent users", currentLoad);

                var scenario = CreateStressTestScenario(currentLoad);
                var testStats = NBomberRunner
                    .RegisterScenarios(scenario)
                    .WithTestSuite("SnapshotStressTests")
                    .WithTestName($"StressTest_{currentLoad}_Users")
                    .Run();

                var stepResult = new StressTestStep
                {
                    ConcurrentUsers = currentLoad,
                    TestDuration = TimeSpan.FromMinutes(2), // Fixed duration per step
                    Statistics = ExtractKeyStatistics(testStats)
                };

                results.Steps.Add(stepResult);

                // Check if we've hit the breaking point
                if (HasReachedBreakingPoint(stepResult))
                {
                    results.BreakingPoint = currentLoad;
                    _logger.LogWarning("Breaking point reached at {Users} concurrent users", currentLoad);
                    break;
                }

                currentLoad += stepSize;
                await Task.Delay(TimeSpan.FromSeconds(30)); // Recovery time between steps
            }

            results.EndTime = DateTime.UtcNow;
            results.Success = true;
        }
        catch (Exception ex)
        {
            results.Exception = ex;
            results.Success = false;
            _logger.LogError(ex, "Stress test failed");
        }
        finally
        {
            await CleanupLoadTestEnvironmentAsync();
        }

        return results;
    }

    /// <summary>
    /// Runs a sustained load test to check for memory leaks and performance degradation over time.
    /// </summary>
    /// <param name="duration">Duration of the sustained test.</param>
    /// <param name="concurrentUsers">Number of concurrent users.</param>
    /// <returns>Sustained load test results.</returns>
    public async Task<SustainedLoadTestResults> RunSustainedLoadTestAsync(TimeSpan duration, int concurrentUsers = 20)
    {
        _logger.LogInformation("Starting sustained load test: Duration={Duration}, Users={Users}", duration, concurrentUsers);

        var results = new SustainedLoadTestResults
        {
            StartTime = DateTime.UtcNow,
            PlannedDuration = duration,
            ConcurrentUsers = concurrentUsers
        };

        try
        {
            await SetupLoadTestEnvironmentAsync();

            // Create memory monitoring
            using var memoryAnalyzer = new MemoryUsageAnalyzer(logger: _logger);

            var scenario = CreateSustainedLoadScenario(concurrentUsers);
            var testStats = NBomberRunner
                .RegisterScenarios(scenario)
                .WithTestSuite("SustainedLoadTests")
                .WithTestName("SustainedSnapshotLoadTest")
                .Run();

            results.EndTime = DateTime.UtcNow;
            results.ActualDuration = results.EndTime - results.StartTime;
            results.Statistics = ExtractKeyStatistics(testStats);

            // Analyze memory usage
            var memoryAnalysis = memoryAnalyzer.AnalyzeMemoryUsage();
            results.MemoryAnalysis = memoryAnalysis;

            results.Success = true;
        }
        catch (Exception ex)
        {
            results.Exception = ex;
            results.Success = false;
            _logger.LogError(ex, "Sustained load test failed");
        }
        finally
        {
            await CleanupLoadTestEnvironmentAsync();
        }

        return results;
    }

    private async Task SetupLoadTestEnvironmentAsync()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"LoadTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);

        // Setup services
        var services = new ServiceCollection();
        services.AddSingleton(_logger);
        services.AddTransient<IDirectoryConfigService, DirectoryConfigService>();
        services.AddTransient<IScreenshotService>(provider =>
        {
            var mock = new Mock<IScreenshotService>();
            mock.Setup(x => x.CaptureScreenshotAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ScreenshotResult { Success = true, FilePath = string.Empty });
            return mock.Object;
        });

        var serviceProvider = services.BuildServiceProvider();
        _directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
        var screenshotService = serviceProvider.GetRequiredService<IScreenshotService>();

        var snapshotRootPath = Path.Combine(_tempDirectory, "Snapshots");
        _snapshotService = new SnapshotService(_directoryConfigService, screenshotService, _logger, snapshotRootPath);

        // Create test directories
        _testDirectories = new List<TestDirectoryInfo>();
        _directoryConfigs = new List<DirectoryConfigInfo>();

        for (var i = 0; i < 5; i++) // Create 5 different test directories
        {
            var testDir = TestDataGenerator.CreateTestDirectory(
                _tempDirectory,
                fileCount: 100 + (i * 50),
                directoryDepth: 3,
                avgFileSize: 1024);

            var config = new DirectoryConfigInfo
            {
                Id = Guid.NewGuid(),
                Name = $"Load Test Directory {i + 1}",
                Path = testDir.RootPath,
                IgnorePatterns = Array.Empty<string>(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _directoryConfigService.AddDirectoryConfigAsync(config);

            _testDirectories.Add(testDir);
            _directoryConfigs.Add(config);
        }

        _logger.LogInformation("Load test environment setup completed with {DirectoryCount} test directories", _testDirectories.Count);
    }

    private Scenario CreateSnapshotCreationScenario(int concurrentUsers)
    {
        return Scenario.Create("snapshot_creation", async context =>
        {
            try
            {
                if (_snapshotService == null || _directoryConfigs == null)
                    return Response.Fail("Services not initialized");

                var config = _directoryConfigs[context.InvocationNumber % _directoryConfigs.Count];
                var result = await _snapshotService.CreateSnapshotAsync(
                    config.Id,
                    $"Load Test Snapshot {context.InvocationNumber}",
                    "Load test generated snapshot");

                return result.Success ? Response.Ok() : Response.Fail(result.ErrorMessage ?? "Unknown error");
            }
            catch (Exception ex)
            {
                return Response.Fail(ex.Message);
            }
        })
        .WithLoadSimulations(
            Simulation.InjectPerSec(rate: 2, during: TimeSpan.FromMinutes(5)),
            Simulation.KeepConstant(copies: concurrentUsers, during: TimeSpan.FromMinutes(10)),
            Simulation.RampingInject(rate: concurrentUsers * 2, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromMinutes(2))
        );
    }

    private Scenario CreateSnapshotRetrievalScenario(int concurrentUsers)
    {
        return Scenario.Create("snapshot_retrieval", async context =>
        {
            try
            {
                if (_snapshotService == null || _directoryConfigs == null)
                    return Response.Fail("Services not initialized");

                var config = _directoryConfigs[context.InvocationNumber % _directoryConfigs.Count];
                var snapshots = await _snapshotService.GetSnapshotsAsync(config.Id);

                return Response.Ok(statusCode: snapshots.Count().ToString());
            }
            catch (Exception ex)
            {
                return Response.Fail(ex.Message);
            }
        })
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: concurrentUsers * 2, during: TimeSpan.FromMinutes(15))
        );
    }

    private Scenario CreateSnapshotDeletionScenario(int concurrentUsers)
    {
        return Scenario.Create("snapshot_deletion", async context =>
        {
            try
            {
                if (_snapshotService == null || _directoryConfigs == null)
                    return Response.Fail("Services not initialized");

                var config = _directoryConfigs[context.InvocationNumber % _directoryConfigs.Count];
                var snapshots = await _snapshotService.GetSnapshotsAsync(config.Id);

                if (snapshots.Any())
                {
                    var snapshotToDelete = snapshots.First();
                    var success = await _snapshotService.DeleteSnapshotAsync(snapshotToDelete.Id);
                    return success ? Response.Ok() : Response.Fail("Deletion failed");
                }

                return Response.Ok(statusCode: "NoSnapshots");
            }
            catch (Exception ex)
            {
                return Response.Fail(ex.Message);
            }
        })
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: concurrentUsers, during: TimeSpan.FromMinutes(10))
        );
    }

    private Scenario CreateMixedOperationsScenario(int concurrentUsers)
    {
        return Scenario.Create("mixed_operations", async context =>
        {
            try
            {
                if (_snapshotService == null || _directoryConfigs == null)
                    return Response.Fail("Services not initialized");

                var config = _directoryConfigs[context.InvocationNumber % _directoryConfigs.Count];
                var operation = context.InvocationNumber % 4;

                return operation switch
                {
                    0 => await CreateSnapshot(config),
                    1 => await GetSnapshots(config),
                    2 => await SearchSnapshots(config),
                    _ => await CheckUnsavedChanges(config)
                };
            }
            catch (Exception ex)
            {
                return Response.Fail(ex.Message);
            }
        })
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: concurrentUsers, during: TimeSpan.FromMinutes(20))
        );

        async Task<Response> CreateSnapshot(DirectoryConfigInfo config)
        {
            var result = await _snapshotService!.CreateQuickSnapshotAsync(config.Id);
            return result.Success ? Response.Ok("Created") : Response.Fail(result.ErrorMessage ?? "Creation failed");
        }

        async Task<Response> GetSnapshots(DirectoryConfigInfo config)
        {
            var snapshots = await _snapshotService!.GetSnapshotsAsync(config.Id);
            return Response.Ok($"Retrieved_{snapshots.Count()}");
        }

        async Task<Response> SearchSnapshots(DirectoryConfigInfo config)
        {
            var snapshots = await _snapshotService!.SearchSnapshotsAsync(config.Id, "test");
            return Response.Ok($"Searched_{snapshots.Count()}");
        }

        async Task<Response> CheckUnsavedChanges(DirectoryConfigInfo config)
        {
            var hasChanges = await _snapshotService!.HasUnsavedChangesAsync(config.Id);
            return Response.Ok($"Changes_{hasChanges}");
        }
    }

    private Scenario CreateStressTestScenario(int concurrentUsers)
    {
        return Scenario.Create("stress_test", async context =>
        {
            try
            {
                if (_snapshotService == null || _directoryConfigs == null)
                    return Response.Fail("Services not initialized");

                var config = _directoryConfigs[context.InvocationNumber % _directoryConfigs.Count];
                var result = await _snapshotService.CreateSnapshotAsync(
                    config.Id,
                    $"Stress Test {context.InvocationNumber}",
                    "Stress test snapshot");

                return result.Success ? Response.Ok() : Response.Fail(result.ErrorMessage ?? "Unknown error");
            }
            catch (Exception ex)
            {
                return Response.Fail(ex.Message);
            }
        })
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: concurrentUsers, during: TimeSpan.FromMinutes(2))
        );
    }

    private Scenario CreateSustainedLoadScenario(int concurrentUsers)
    {
        return Scenario.Create("sustained_load", async context =>
        {
            try
            {
                if (_snapshotService == null || _directoryConfigs == null)
                    return Response.Fail("Services not initialized");

                var config = _directoryConfigs[context.InvocationNumber % _directoryConfigs.Count];
                var operation = context.InvocationNumber % 3;

                switch (operation)
                {
                    case 0:
                        var createResult = await _snapshotService.CreateQuickSnapshotAsync(config.Id);
                        return createResult.Success ? Response.Ok("Created") : Response.Fail("Create failed");

                    case 1:
                        var snapshots = await _snapshotService.GetSnapshotsAsync(config.Id);
                        return Response.Ok($"Retrieved_{snapshots.Count()}");

                    default:
                        var hasChanges = await _snapshotService.HasUnsavedChangesAsync(config.Id);
                        return Response.Ok($"Checked_{hasChanges}");
                }
            }
            catch (Exception ex)
            {
                return Response.Fail(ex.Message);
            }
        })
        .WithLoadSimulations(
            Simulation.KeepConstant(copies: concurrentUsers, during: TimeSpan.FromHours(1))
        );
    }

    private async Task AnalyzeLoadTestResultsAsync(NBomberStats stats)
    {
        _logger.LogInformation("Analyzing load test results...");

        foreach (var scenarioStats in stats.AllScenarioStats)
        {
            _logger.LogInformation("Scenario: {Scenario}", scenarioStats.ScenarioName);
            _logger.LogInformation("  Total Requests: {TotalRequests}", scenarioStats.AllRequestCount);
            _logger.LogInformation("  Success Rate: {SuccessRate:P2}", scenarioStats.AllOkCount / (double)scenarioStats.AllRequestCount);
            _logger.LogInformation("  Mean Response Time: {MeanResponseTime}ms", scenarioStats.AllRequestStats.Mean);
            _logger.LogInformation("  95th Percentile: {P95}ms", scenarioStats.AllRequestStats.Percentile95);
            _logger.LogInformation("  Max Response Time: {MaxResponseTime}ms", scenarioStats.AllRequestStats.Max);
        }

        // Save detailed results
        var reportPath = Path.Combine(_tempDirectory!, "load_test_results.json");
        await File.WriteAllTextAsync(reportPath, System.Text.Json.JsonSerializer.Serialize(stats, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

        _logger.LogInformation("Load test results saved to: {ReportPath}", reportPath);
    }

    private static bool HasReachedBreakingPoint(StressTestStep step)
    {
        return step.Statistics.ErrorRate > 0.1 || // More than 10% errors
               step.Statistics.AverageResponseTime > 30000 || // Average response > 30 seconds
               step.Statistics.P95ResponseTime > 60000; // 95th percentile > 60 seconds
    }

    private static LoadTestStatistics ExtractKeyStatistics(NBomberStats stats)
    {
        var overallStats = stats.AllScenarioStats.FirstOrDefault();
        if (overallStats == null)
        {
            return new LoadTestStatistics();
        }

        return new LoadTestStatistics
        {
            TotalRequests = overallStats.AllRequestCount,
            SuccessfulRequests = overallStats.AllOkCount,
            FailedRequests = overallStats.AllFailCount,
            ErrorRate = overallStats.AllFailCount / (double)overallStats.AllRequestCount,
            AverageResponseTime = overallStats.AllRequestStats.Mean,
            P95ResponseTime = overallStats.AllRequestStats.Percentile95,
            MaxResponseTime = overallStats.AllRequestStats.Max,
            ThroughputRPS = overallStats.AllOkCount / stats.TestDuration.TotalSeconds
        };
    }

    private async Task CleanupLoadTestEnvironmentAsync()
    {
        if (_testDirectories != null)
        {
            foreach (var testDir in _testDirectories)
            {
                TestDataGenerator.CleanupTestDirectory(testDir);
            }
        }

        if (_tempDirectory != null && Directory.Exists(_tempDirectory))
        {
            try
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to cleanup load test directory: {Directory}", _tempDirectory);
            }
        }

        if (_snapshotService is IDisposable disposableService)
        {
            disposableService.Dispose();
        }

        _logger.LogInformation("Load test environment cleanup completed");
    }
}