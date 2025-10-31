using System.Diagnostics;
using System.Runtime;
using JetBrains.dotMemoryUnit;

namespace DirectorySnapshot.Performance.Tests.MemoryTests;

/// <summary>
/// Detects potential memory leaks through automated testing and analysis.
/// </summary>
public class MemoryLeakDetector : IDisposable
{
    private readonly ILogger _logger;
    private readonly MemoryLeakDetectionConfig _config;
    private readonly List<MemoryCheckpoint> _checkpoints = new();
    private readonly Timer? _monitoringTimer;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryLeakDetector"/> class.
    /// </summary>
    /// <param name="config">Configuration for memory leak detection.</param>
    /// <param name="logger">Logger for detection results.</param>
    public MemoryLeakDetector(MemoryLeakDetectionConfig? config = null, ILogger? logger = null)
    {
        _config = config ?? new MemoryLeakDetectionConfig();
        _logger = logger ?? new LoggerFactory().CreateLogger<MemoryLeakDetector>();

        if (_config.EnableContinuousMonitoring)
        {
            _monitoringTimer = new Timer(TakeCheckpoint, null, TimeSpan.Zero, _config.MonitoringInterval);
        }

        _logger.LogInformation("Memory leak detector initialized with continuous monitoring: {Enabled}", _config.EnableContinuousMonitoring);
    }

    /// <summary>
    /// Performs a comprehensive memory leak test for a specific operation.
    /// </summary>
    /// <param name="operation">The operation to test for memory leaks.</param>
    /// <param name="operationName">Name of the operation for reporting.</param>
    /// <param name="iterations">Number of iterations to perform.</param>
    /// <returns>Memory leak test results.</returns>
    public async Task<MemoryLeakTestResult> TestForMemoryLeaksAsync(
        Func<Task> operation,
        string operationName,
        int iterations = 100)
    {
        _logger.LogInformation("Starting memory leak test for {OperationName} with {Iterations} iterations", operationName, iterations);

        var testResult = new MemoryLeakTestResult
        {
            OperationName = operationName,
            Iterations = iterations,
            StartTime = DateTime.UtcNow
        };

        // Initial cleanup and baseline measurement
        await PerformGarbageCollectionAsync();
        var initialCheckpoint = TakeDetailedCheckpoint($"{operationName}_Initial");
        testResult.InitialMemory = initialCheckpoint;

        var iterationResults = new List<MemoryIterationResult>();

        try
        {
            // Perform iterations with memory monitoring
            for (var i = 0; i < iterations; i++)
            {
                var iterationStart = DateTime.UtcNow;
                var beforeMemory = GC.GetTotalMemory(false);

                await operation();

                var afterMemory = GC.GetTotalMemory(false);
                var iterationEnd = DateTime.UtcNow;

                var iterationResult = new MemoryIterationResult
                {
                    Iteration = i + 1,
                    StartTime = iterationStart,
                    EndTime = iterationEnd,
                    Duration = iterationEnd - iterationStart,
                    MemoryBefore = beforeMemory,
                    MemoryAfter = afterMemory,
                    MemoryIncrease = afterMemory - beforeMemory
                };

                iterationResults.Add(iterationResult);

                // Take detailed checkpoint at specific intervals
                if ((i + 1) % _config.CheckpointInterval == 0)
                {
                    var checkpoint = TakeDetailedCheckpoint($"{operationName}_Iteration_{i + 1}");
                    testResult.Checkpoints.Add(checkpoint);

                    _logger.LogDebug("Checkpoint taken at iteration {Iteration}: Working Set = {WorkingSet:N0} bytes",
                        i + 1, checkpoint.WorkingSet);
                }

                // Optional delay between iterations
                if (_config.DelayBetweenIterations > TimeSpan.Zero)
                {
                    await Task.Delay(_config.DelayBetweenIterations);
                }
            }

            testResult.IterationResults = iterationResults;

            // Cleanup and final measurement
            await PerformGarbageCollectionAsync();
            await Task.Delay(1000); // Allow time for finalization

            var finalCheckpoint = TakeDetailedCheckpoint($"{operationName}_Final");
            testResult.FinalMemory = finalCheckpoint;
            testResult.EndTime = DateTime.UtcNow;

            // Analyze results for memory leaks
            AnalyzeMemoryLeaks(testResult);
        }
        catch (Exception ex)
        {
            testResult.Exception = ex;
            _logger.LogError(ex, "Exception during memory leak test for {OperationName}", operationName);
        }

        _logger.LogInformation("Memory leak test completed for {OperationName}. Leak detected: {LeakDetected}",
            operationName, testResult.MemoryLeakDetected);

        return testResult;
    }

    /// <summary>
    /// Performs a stress test to detect memory leaks under load.
    /// </summary>
    /// <param name="operation">The operation to stress test.</param>
    /// <param name="operationName">Name of the operation for reporting.</param>
    /// <param name="duration">Duration of the stress test.</param>
    /// <returns>Memory stress test results.</returns>
    public async Task<MemoryStressTestResult> StressTestForMemoryLeaksAsync(
        Func<Task> operation,
        string operationName,
        TimeSpan duration)
    {
        _logger.LogInformation("Starting memory stress test for {OperationName} for {Duration}", operationName, duration);

        var testResult = new MemoryStressTestResult
        {
            OperationName = operationName,
            Duration = duration,
            StartTime = DateTime.UtcNow
        };

        var endTime = DateTime.UtcNow + duration;
        var iterationCount = 0;
        var exceptions = new List<Exception>();

        // Initial state
        await PerformGarbageCollectionAsync();
        testResult.InitialMemory = TakeDetailedCheckpoint($"{operationName}_StressTest_Initial");

        try
        {
            while (DateTime.UtcNow < endTime)
            {
                try
                {
                    await operation();
                    iterationCount++;

                    // Take periodic measurements
                    if (iterationCount % 50 == 0)
                    {
                        var checkpoint = TakeDetailedCheckpoint($"{operationName}_StressTest_{iterationCount}");
                        testResult.Checkpoints.Add(checkpoint);

                        // Check for memory threshold breach
                        if (checkpoint.WorkingSet > _config.MemoryThresholdBytes)
                        {
                            _logger.LogWarning("Memory threshold exceeded during stress test: {Memory:N0} bytes", checkpoint.WorkingSet);
                            break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    exceptions.Add(ex);
                    if (!_config.ContinueOnError)
                    {
                        break;
                    }
                }
            }
        }
        finally
        {
            testResult.EndTime = DateTime.UtcNow;
            testResult.ActualDuration = testResult.EndTime - testResult.StartTime;
            testResult.CompletedIterations = iterationCount;
            testResult.Exceptions = exceptions;

            // Final cleanup and measurement
            await PerformGarbageCollectionAsync();
            testResult.FinalMemory = TakeDetailedCheckpoint($"{operationName}_StressTest_Final");

            // Analyze stress test results
            AnalyzeStressTestResults(testResult);
        }

        _logger.LogInformation("Memory stress test completed for {OperationName}. Completed {Iterations} iterations. Leak suspected: {LeakSuspected}",
            operationName, iterationCount, testResult.MemoryLeakSuspected);

        return testResult;
    }

    /// <summary>
    /// Analyzes object references to identify potential leak sources.
    /// </summary>
    /// <param name="targetTypes">Types to analyze for potential leaks.</param>
    /// <returns>Object reference analysis results.</returns>
    public ObjectReferenceAnalysis AnalyzeObjectReferences(params Type[] targetTypes)
    {
        var analysis = new ObjectReferenceAnalysis
        {
            AnalysisTime = DateTime.UtcNow,
            TargetTypes = targetTypes.Select(t => t.FullName ?? t.Name).ToList()
        };

        try
        {
            // Force garbage collection before analysis
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            foreach (var type in targetTypes)
            {
                var typeAnalysis = new TypeReferenceAnalysis
                {
                    TypeName = type.FullName ?? type.Name,
                    Generation0Count = CountObjectsInGeneration(type, 0),
                    Generation1Count = CountObjectsInGeneration(type, 1),
                    Generation2Count = CountObjectsInGeneration(type, 2),
                    LargeObjectHeapCount = CountObjectsInLargeObjectHeap(type)
                };

                analysis.TypeAnalyses.Add(typeAnalysis);

                _logger.LogDebug("Object reference analysis for {TypeName}: Gen0={Gen0}, Gen1={Gen1}, Gen2={Gen2}, LOH={LOH}",
                    type.Name, typeAnalysis.Generation0Count, typeAnalysis.Generation1Count,
                    typeAnalysis.Generation2Count, typeAnalysis.LargeObjectHeapCount);
            }
        }
        catch (Exception ex)
        {
            analysis.Exception = ex;
            _logger.LogError(ex, "Error during object reference analysis");
        }

        return analysis;
    }

    /// <summary>
    /// Generates a comprehensive memory leak detection report.
    /// </summary>
    /// <param name="outputPath">Path where to save the report.</param>
    /// <returns>Task representing the report generation.</returns>
    public async Task GenerateLeakDetectionReportAsync(string outputPath)
    {
        var report = new System.Text.StringBuilder();

        report.AppendLine("# Memory Leak Detection Report");
        report.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Process: {Process.GetCurrentProcess().ProcessName} (PID: {Process.GetCurrentProcess().Id})");
        report.AppendLine();

        // Current memory status
        var currentMemory = GC.GetTotalMemory(false);
        var workingSet = Process.GetCurrentProcess().WorkingSet64;

        report.AppendLine("## Current Memory Status");
        report.AppendLine($"- Managed Memory: {currentMemory:N0} bytes");
        report.AppendLine($"- Working Set: {workingSet:N0} bytes");
        report.AppendLine($"- Gen0 Collections: {GC.CollectionCount(0)}");
        report.AppendLine($"- Gen1 Collections: {GC.CollectionCount(1)}");
        report.AppendLine($"- Gen2 Collections: {GC.CollectionCount(2)}");
        report.AppendLine();

        // Checkpoints analysis
        if (_checkpoints.Count > 0)
        {
            report.AppendLine("## Memory Checkpoints");
            report.AppendLine("| Checkpoint | Timestamp | Working Set | Managed Memory | Gen0 | Gen1 | Gen2 |");
            report.AppendLine("|------------|-----------|-------------|----------------|------|------|------|");

            foreach (var checkpoint in _checkpoints.TakeLast(20)) // Last 20 checkpoints
            {
                report.AppendLine($"| {checkpoint.Label} | {checkpoint.Timestamp:HH:mm:ss} | {checkpoint.WorkingSet:N0} | {checkpoint.ManagedMemory:N0} | {checkpoint.Gen0Collections} | {checkpoint.Gen1Collections} | {checkpoint.Gen2Collections} |");
            }
            report.AppendLine();
        }

        // Memory leak indicators
        report.AppendLine("## Potential Leak Indicators");
        var leakIndicators = DetectLeakIndicators();
        if (leakIndicators.Count > 0)
        {
            foreach (var indicator in leakIndicators)
            {
                report.AppendLine($"- {indicator}");
            }
        }
        else
        {
            report.AppendLine("- No immediate leak indicators detected");
        }
        report.AppendLine();

        // Recommendations
        report.AppendLine("## Recommendations");
        var recommendations = GenerateRecommendations();
        foreach (var recommendation in recommendations)
        {
            report.AppendLine($"- {recommendation}");
        }

        await File.WriteAllTextAsync(outputPath, report.ToString());
        _logger.LogInformation("Memory leak detection report generated: {OutputPath}", outputPath);
    }

    private void TakeCheckpoint(object? state)
    {
        try
        {
            var checkpoint = TakeDetailedCheckpoint("AutoCheckpoint");
            _checkpoints.Add(checkpoint);

            // Keep only recent checkpoints to avoid memory bloat
            if (_checkpoints.Count > _config.MaxCheckpointsRetained)
            {
                _checkpoints.RemoveRange(0, _checkpoints.Count - _config.MaxCheckpointsRetained);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error taking automatic memory checkpoint");
        }
    }

    private MemoryCheckpoint TakeDetailedCheckpoint(string label)
    {
        var process = Process.GetCurrentProcess();

        return new MemoryCheckpoint
        {
            Label = label,
            Timestamp = DateTime.UtcNow,
            WorkingSet = process.WorkingSet64,
            PrivateMemorySize = process.PrivateMemorySize64,
            VirtualMemorySize = process.VirtualMemorySize64,
            ManagedMemory = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            ThreadCount = process.Threads.Count,
            HandleCount = process.HandleCount
        };
    }

    private static async Task PerformGarbageCollectionAsync()
    {
        // Force full garbage collection
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Wait a bit to allow cleanup
        await Task.Delay(100);
    }

    private void AnalyzeMemoryLeaks(MemoryLeakTestResult testResult)
    {
        if (testResult.InitialMemory == null || testResult.FinalMemory == null)
        {
            return;
        }

        var initialMemory = testResult.InitialMemory.WorkingSet;
        var finalMemory = testResult.FinalMemory.WorkingSet;
        var memoryIncrease = finalMemory - initialMemory;
        var percentIncrease = (double)memoryIncrease / initialMemory * 100;

        // Check for obvious memory leak
        testResult.MemoryLeakDetected = percentIncrease > _config.MemoryLeakThresholdPercent;
        testResult.MemoryIncreaseBytes = memoryIncrease;
        testResult.MemoryIncreasePercent = percentIncrease;

        // Analyze iteration patterns
        if (testResult.IterationResults.Count > 10)
        {
            var recentIterations = testResult.IterationResults.TakeLast(10).ToList();
            var earlyIterations = testResult.IterationResults.Take(10).ToList();

            var recentAverage = recentIterations.Average(r => r.MemoryAfter);
            var earlyAverage = earlyIterations.Average(r => r.MemoryAfter);

            if (recentAverage > earlyAverage * 1.2) // 20% increase
            {
                testResult.MemoryLeakDetected = true;
                testResult.LeakAnalysis = "Progressive memory increase detected across iterations";
            }
        }

        // Check for GC pressure
        var initialGen2 = testResult.InitialMemory.Gen2Collections;
        var finalGen2 = testResult.FinalMemory.Gen2Collections;
        var gen2Increase = finalGen2 - initialGen2;

        if (gen2Increase > testResult.Iterations * 0.1) // More than 10% of iterations triggered Gen2
        {
            testResult.LeakAnalysis += " High Gen2 collection frequency suggests object retention issues.";
        }

        testResult.LeakConfidence = CalculateLeakConfidence(testResult);
    }

    private void AnalyzeStressTestResults(MemoryStressTestResult testResult)
    {
        if (testResult.InitialMemory == null || testResult.FinalMemory == null)
        {
            return;
        }

        var memoryIncrease = testResult.FinalMemory.WorkingSet - testResult.InitialMemory.WorkingSet;
        var percentIncrease = (double)memoryIncrease / testResult.InitialMemory.WorkingSet * 100;

        testResult.MemoryLeakSuspected = percentIncrease > _config.MemoryLeakThresholdPercent ||
                                       testResult.Checkpoints.Count > 5 && IsMemoryGrowthContinuous(testResult.Checkpoints);

        testResult.MemoryIncreaseBytes = memoryIncrease;
        testResult.MemoryIncreasePercent = percentIncrease;

        if (testResult.Checkpoints.Count > 0)
        {
            testResult.PeakMemoryUsage = testResult.Checkpoints.Max(c => c.WorkingSet);
        }
    }

    private bool IsMemoryGrowthContinuous(List<MemoryCheckpoint> checkpoints)
    {
        if (checkpoints.Count < 3) return false;

        var orderedCheckpoints = checkpoints.OrderBy(c => c.Timestamp).ToList();
        var growthCount = 0;

        for (var i = 1; i < orderedCheckpoints.Count; i++)
        {
            if (orderedCheckpoints[i].WorkingSet > orderedCheckpoints[i - 1].WorkingSet)
            {
                growthCount++;
            }
        }

        return growthCount > orderedCheckpoints.Count * 0.7; // 70% of checkpoints show growth
    }

    private static double CalculateLeakConfidence(MemoryLeakTestResult testResult)
    {
        double confidence = 0;

        // Memory increase factor
        if (testResult.MemoryIncreasePercent > 50) confidence += 40;
        else if (testResult.MemoryIncreasePercent > 20) confidence += 25;
        else if (testResult.MemoryIncreasePercent > 10) confidence += 15;

        // Iteration consistency
        if (testResult.IterationResults.Count > 50)
        {
            var consistentGrowth = testResult.IterationResults
                .Skip(10)
                .Take(testResult.IterationResults.Count - 20)
                .Count(r => r.MemoryIncrease > 0);

            var totalIterations = testResult.IterationResults.Count - 20;
            if (totalIterations > 0)
            {
                var growthRatio = (double)consistentGrowth / totalIterations;
                if (growthRatio > 0.8) confidence += 30;
                else if (growthRatio > 0.6) confidence += 20;
                else if (growthRatio > 0.4) confidence += 10;
            }
        }

        // GC pressure
        if (testResult.FinalMemory != null && testResult.InitialMemory != null)
        {
            var gen2Increase = testResult.FinalMemory.Gen2Collections - testResult.InitialMemory.Gen2Collections;
            if (gen2Increase > testResult.Iterations * 0.2) confidence += 20;
            else if (gen2Increase > testResult.Iterations * 0.1) confidence += 10;
        }

        return Math.Min(100, confidence);
    }

    private int CountObjectsInGeneration(Type type, int generation)
    {
        // This is a simplified implementation
        // In a real scenario, you would use more sophisticated profiling tools
        try
        {
            return GC.GetGeneration(Activator.CreateInstance(type) ?? new object()) == generation ? 1 : 0;
        }
        catch
        {
            return 0;
        }
    }

    private int CountObjectsInLargeObjectHeap(Type type)
    {
        // This is a simplified implementation
        // In a real scenario, you would use memory profiling APIs
        return 0;
    }

    private List<string> DetectLeakIndicators()
    {
        var indicators = new List<string>();

        if (_checkpoints.Count > 5)
        {
            var recentCheckpoints = _checkpoints.TakeLast(5).ToList();
            var olderCheckpoints = _checkpoints.SkipLast(5).TakeLast(5).ToList();

            if (olderCheckpoints.Count > 0)
            {
                var recentAverage = recentCheckpoints.Average(c => c.WorkingSet);
                var olderAverage = olderCheckpoints.Average(c => c.WorkingSet);

                if (recentAverage > olderAverage * 1.2)
                {
                    indicators.Add("Working set memory increasing over time");
                }
            }
        }

        var currentProcess = Process.GetCurrentProcess();
        if (currentProcess.HandleCount > 10000)
        {
            indicators.Add($"High handle count: {currentProcess.HandleCount}");
        }

        if (GC.CollectionCount(2) > GC.CollectionCount(0) * 0.1)
        {
            indicators.Add("High Gen2 garbage collection frequency");
        }

        return indicators;
    }

    private List<string> GenerateRecommendations()
    {
        var recommendations = new List<string>
        {
            "Implement proper disposal patterns for IDisposable objects",
            "Use weak references for caches and event handlers",
            "Avoid creating unnecessary long-lived object references",
            "Consider using object pooling for frequently allocated objects",
            "Monitor and profile memory usage regularly in production",
            "Use memory profiling tools for detailed analysis"
        };

        return recommendations;
    }

    /// <summary>
    /// Disposes of resources used by the memory leak detector.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _monitoringTimer?.Dispose();
            _disposed = true;
        }
    }
}