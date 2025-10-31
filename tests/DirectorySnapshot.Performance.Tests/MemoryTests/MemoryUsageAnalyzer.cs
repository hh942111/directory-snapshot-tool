using System.Diagnostics;
using System.Runtime;
using Microsoft.Diagnostics.NETCore.Client;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;

namespace DirectorySnapshot.Performance.Tests.MemoryTests;

/// <summary>
/// Analyzes memory usage patterns and detects potential memory leaks.
/// </summary>
public class MemoryUsageAnalyzer : IDisposable
{
    private readonly List<MemorySnapshot> _snapshots = new();
    private readonly Process _process;
    private readonly ILogger _logger;
    private readonly Timer? _monitoringTimer;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="MemoryUsageAnalyzer"/> class.
    /// </summary>
    /// <param name="process">The process to monitor.</param>
    /// <param name="logger">Logger for analysis output.</param>
    public MemoryUsageAnalyzer(Process? process = null, ILogger? logger = null)
    {
        _process = process ?? Process.GetCurrentProcess();
        _logger = logger ?? new LoggerFactory().CreateLogger<MemoryUsageAnalyzer>();

        // Start continuous monitoring
        _monitoringTimer = new Timer(TakeMemorySnapshot, null, TimeSpan.Zero, TimeSpan.FromSeconds(1));
    }

    /// <summary>
    /// Gets the current memory snapshots collected.
    /// </summary>
    public IReadOnlyList<MemorySnapshot> Snapshots => _snapshots.AsReadOnly();

    /// <summary>
    /// Takes a memory snapshot at the current moment.
    /// </summary>
    /// <param name="label">Optional label for the snapshot.</param>
    /// <returns>The memory snapshot taken.</returns>
    public MemorySnapshot TakeSnapshot(string? label = null)
    {
        // Force garbage collection to get accurate measurements
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var snapshot = new MemorySnapshot
        {
            Timestamp = DateTime.UtcNow,
            Label = label ?? $"Snapshot_{_snapshots.Count + 1}",
            WorkingSet = _process.WorkingSet64,
            PrivateMemorySize = _process.PrivateMemorySize64,
            VirtualMemorySize = _process.VirtualMemorySize64,
            PagedMemorySize = _process.PagedMemorySize64,
            NonPagedSystemMemorySize = _process.NonpagedSystemMemorySize64,
            PagedSystemMemorySize = _process.PagedSystemMemorySize64,
            ManagedMemory = GC.GetTotalMemory(false),
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            ThreadCount = _process.Threads.Count,
            HandleCount = _process.HandleCount
        };

        _snapshots.Add(snapshot);
        _logger.LogDebug("Memory snapshot taken: {Label} - Working Set: {WorkingSet:N0} bytes, Managed: {ManagedMemory:N0} bytes",
            snapshot.Label, snapshot.WorkingSet, snapshot.ManagedMemory);

        return snapshot;
    }

    /// <summary>
    /// Analyzes memory usage trends and detects potential memory leaks.
    /// </summary>
    /// <param name="minSnapshotsRequired">Minimum number of snapshots required for analysis.</param>
    /// <returns>Memory analysis results.</returns>
    public MemoryAnalysisResult AnalyzeMemoryUsage(int minSnapshotsRequired = 10)
    {
        if (_snapshots.Count < minSnapshotsRequired)
        {
            return new MemoryAnalysisResult
            {
                IsValid = false,
                Message = $"Insufficient snapshots for analysis. Need at least {minSnapshotsRequired}, have {_snapshots.Count}."
            };
        }

        var orderedSnapshots = _snapshots.OrderBy(s => s.Timestamp).ToList();
        var result = new MemoryAnalysisResult { IsValid = true };

        // Analyze memory trends
        AnalyzeMemoryTrends(orderedSnapshots, result);

        // Detect potential memory leaks
        DetectMemoryLeaks(orderedSnapshots, result);

        // Analyze garbage collection patterns
        AnalyzeGarbageCollectionPatterns(orderedSnapshots, result);

        // Calculate memory statistics
        CalculateMemoryStatistics(orderedSnapshots, result);

        return result;
    }

    /// <summary>
    /// Performs a detailed memory profiling session for a specific operation.
    /// </summary>
    /// <param name="operation">The operation to profile.</param>
    /// <param name="operationName">Name of the operation for reporting.</param>
    /// <returns>Detailed memory profiling results.</returns>
    public async Task<MemoryProfilingResult> ProfileOperationAsync(Func<Task> operation, string operationName)
    {
        var beforeSnapshot = TakeSnapshot($"Before_{operationName}");
        var startTime = DateTime.UtcNow;

        Exception? operationException = null;
        try
        {
            await operation();
        }
        catch (Exception ex)
        {
            operationException = ex;
            _logger.LogError(ex, "Operation {OperationName} failed during memory profiling", operationName);
        }

        var afterSnapshot = TakeSnapshot($"After_{operationName}");
        var endTime = DateTime.UtcNow;

        // Take additional snapshots to detect memory cleanup
        await Task.Delay(1000); // Wait for potential cleanup
        var cleanupSnapshot1 = TakeSnapshot($"Cleanup1_{operationName}");

        await Task.Delay(2000); // Wait more
        var cleanupSnapshot2 = TakeSnapshot($"Cleanup2_{operationName}");

        // Force garbage collection and take final snapshot
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        var finalSnapshot = TakeSnapshot($"Final_{operationName}");

        return new MemoryProfilingResult
        {
            OperationName = operationName,
            StartTime = startTime,
            EndTime = endTime,
            Duration = endTime - startTime,
            BeforeSnapshot = beforeSnapshot,
            AfterSnapshot = afterSnapshot,
            CleanupSnapshot1 = cleanupSnapshot1,
            CleanupSnapshot2 = cleanupSnapshot2,
            FinalSnapshot = finalSnapshot,
            OperationException = operationException,
            PeakWorkingSet = Math.Max(afterSnapshot.WorkingSet, Math.Max(cleanupSnapshot1.WorkingSet, cleanupSnapshot2.WorkingSet)),
            PeakManagedMemory = Math.Max(afterSnapshot.ManagedMemory, Math.Max(cleanupSnapshot1.ManagedMemory, cleanupSnapshot2.ManagedMemory)),
            MemoryIncrease = afterSnapshot.WorkingSet - beforeSnapshot.WorkingSet,
            ManagedMemoryIncrease = afterSnapshot.ManagedMemory - beforeSnapshot.ManagedMemory,
            MemoryLeakSuspected = (finalSnapshot.WorkingSet - beforeSnapshot.WorkingSet) > (beforeSnapshot.WorkingSet * 0.1), // 10% increase
            GarbageCollectionsTriggered = (finalSnapshot.Gen0Collections - beforeSnapshot.Gen0Collections) +
                                        (finalSnapshot.Gen1Collections - beforeSnapshot.Gen1Collections) +
                                        (finalSnapshot.Gen2Collections - beforeSnapshot.Gen2Collections)
        };
    }

    /// <summary>
    /// Runs a comprehensive memory stress test.
    /// </summary>
    /// <param name="stressTestConfig">Configuration for the stress test.</param>
    /// <returns>Results of the memory stress test.</returns>
    public async Task<MemoryStressTestResult> RunMemoryStressTestAsync(MemoryStressTestConfig stressTestConfig)
    {
        var startSnapshot = TakeSnapshot("StressTest_Start");
        var startTime = DateTime.UtcNow;
        var results = new List<MemoryProfilingResult>();
        var exceptions = new List<Exception>();

        _logger.LogInformation("Starting memory stress test with {IterationCount} iterations", stressTestConfig.IterationCount);

        for (var i = 0; i < stressTestConfig.IterationCount; i++)
        {
            try
            {
                var iterationName = $"Iteration_{i + 1}";
                var result = await ProfileOperationAsync(stressTestConfig.Operation, iterationName);
                results.Add(result);

                // Check if we should stop due to memory pressure
                if (result.PeakWorkingSet > stressTestConfig.MaxMemoryThreshold)
                {
                    _logger.LogWarning("Stopping stress test at iteration {Iteration} due to memory threshold exceeded: {Memory:N0} bytes",
                        i + 1, result.PeakWorkingSet);
                    break;
                }

                // Optional delay between iterations
                if (stressTestConfig.DelayBetweenIterations > TimeSpan.Zero)
                {
                    await Task.Delay(stressTestConfig.DelayBetweenIterations);
                }
            }
            catch (Exception ex)
            {
                exceptions.Add(ex);
                _logger.LogError(ex, "Exception during stress test iteration {Iteration}", i + 1);

                if (!stressTestConfig.ContinueOnError)
                {
                    break;
                }
            }
        }

        var endSnapshot = TakeSnapshot("StressTest_End");
        var endTime = DateTime.UtcNow;

        return new MemoryStressTestResult
        {
            StartTime = startTime,
            EndTime = endTime,
            Duration = endTime - startTime,
            StartSnapshot = startSnapshot,
            EndSnapshot = endSnapshot,
            IterationResults = results,
            Exceptions = exceptions,
            CompletedIterations = results.Count,
            TotalMemoryIncrease = endSnapshot.WorkingSet - startSnapshot.WorkingSet,
            TotalManagedMemoryIncrease = endSnapshot.ManagedMemory - startSnapshot.ManagedMemory,
            PeakMemoryUsage = results.Count > 0 ? results.Max(r => r.PeakWorkingSet) : endSnapshot.WorkingSet,
            AverageMemoryPerIteration = results.Count > 0 ? results.Average(r => r.MemoryIncrease) : 0,
            MemoryLeaksDetected = results.Count(r => r.MemoryLeakSuspected),
            TotalGarbageCollections = results.Sum(r => r.GarbageCollectionsTriggered)
        };
    }

    /// <summary>
    /// Generates a detailed memory usage report.
    /// </summary>
    /// <param name="outputPath">Path where to save the report.</param>
    /// <returns>Task representing the report generation.</returns>
    public async Task GenerateMemoryReportAsync(string outputPath)
    {
        var analysis = AnalyzeMemoryUsage();
        var report = new System.Text.StringBuilder();

        report.AppendLine("# Memory Usage Analysis Report");
        report.AppendLine($"Generated: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
        report.AppendLine($"Process: {_process.ProcessName} (PID: {_process.Id})");
        report.AppendLine($"Total Snapshots: {_snapshots.Count}");
        report.AppendLine();

        if (analysis.IsValid)
        {
            report.AppendLine("## Memory Statistics");
            report.AppendLine($"- Peak Working Set: {analysis.PeakWorkingSet:N0} bytes");
            report.AppendLine($"- Peak Managed Memory: {analysis.PeakManagedMemory:N0} bytes");
            report.AppendLine($"- Average Working Set: {analysis.AverageWorkingSet:N0} bytes");
            report.AppendLine($"- Average Managed Memory: {analysis.AverageManagedMemory:N0} bytes");
            report.AppendLine($"- Memory Growth Trend: {analysis.MemoryGrowthTrend}");
            report.AppendLine($"- Potential Memory Leaks: {analysis.PotentialMemoryLeaks.Count}");
            report.AppendLine();

            if (analysis.PotentialMemoryLeaks.Count > 0)
            {
                report.AppendLine("## Potential Memory Leaks");
                foreach (var leak in analysis.PotentialMemoryLeaks)
                {
                    report.AppendLine($"- {leak}");
                }
                report.AppendLine();
            }

            report.AppendLine("## Garbage Collection Analysis");
            report.AppendLine($"- Total Gen0 Collections: {analysis.TotalGen0Collections}");
            report.AppendLine($"- Total Gen1 Collections: {analysis.TotalGen1Collections}");
            report.AppendLine($"- Total Gen2 Collections: {analysis.TotalGen2Collections}");
            report.AppendLine($"- GC Frequency: {analysis.GarbageCollectionFrequency:F2} collections/minute");
            report.AppendLine();

            report.AppendLine("## Recommendations");
            foreach (var recommendation in analysis.Recommendations)
            {
                report.AppendLine($"- {recommendation}");
            }
        }
        else
        {
            report.AppendLine($"## Analysis Not Available");
            report.AppendLine($"Reason: {analysis.Message}");
        }

        await File.WriteAllTextAsync(outputPath, report.ToString());
        _logger.LogInformation("Memory usage report generated: {OutputPath}", outputPath);
    }

    private void TakeMemorySnapshot(object? state)
    {
        try
        {
            TakeSnapshot();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error taking automatic memory snapshot");
        }
    }

    private static void AnalyzeMemoryTrends(List<MemorySnapshot> snapshots, MemoryAnalysisResult result)
    {
        var workingSetValues = snapshots.Select(s => (double)s.WorkingSet).ToArray();
        var managedMemoryValues = snapshots.Select(s => (double)s.ManagedMemory).ToArray();

        result.PeakWorkingSet = snapshots.Max(s => s.WorkingSet);
        result.PeakManagedMemory = snapshots.Max(s => s.ManagedMemory);
        result.AverageWorkingSet = (long)workingSetValues.Average();
        result.AverageManagedMemory = (long)managedMemoryValues.Average();

        // Calculate trends using linear regression
        result.MemoryGrowthTrend = CalculateTrend(workingSetValues);
        result.ManagedMemoryGrowthTrend = CalculateTrend(managedMemoryValues);
    }

    private static void DetectMemoryLeaks(List<MemorySnapshot> snapshots, MemoryAnalysisResult result)
    {
        result.PotentialMemoryLeaks = new List<string>();

        // Check for continuous memory growth
        if (result.MemoryGrowthTrend > 0.1) // Growing at > 0.1 slope
        {
            result.PotentialMemoryLeaks.Add("Continuous working set memory growth detected");
        }

        if (result.ManagedMemoryGrowthTrend > 0.1)
        {
            result.PotentialMemoryLeaks.Add("Continuous managed memory growth detected");
        }

        // Check for memory spikes that don't recover
        var recentSnapshots = snapshots.TakeLast(10).ToList();
        if (recentSnapshots.Count >= 5)
        {
            var avgEarly = recentSnapshots.Take(5).Average(s => s.WorkingSet);
            var avgLate = recentSnapshots.Skip(5).Average(s => s.WorkingSet);

            if (avgLate > avgEarly * 1.2) // 20% increase in recent samples
            {
                result.PotentialMemoryLeaks.Add("Recent memory increase without recovery");
            }
        }

        // Check for increasing handle count
        var firstHandleCount = snapshots.First().HandleCount;
        var lastHandleCount = snapshots.Last().HandleCount;
        if (lastHandleCount > firstHandleCount * 1.5) // 50% increase in handles
        {
            result.PotentialMemoryLeaks.Add("Significant increase in system handles");
        }
    }

    private static void AnalyzeGarbageCollectionPatterns(List<MemorySnapshot> snapshots, MemoryAnalysisResult result)
    {
        var firstSnapshot = snapshots.First();
        var lastSnapshot = snapshots.Last();

        result.TotalGen0Collections = lastSnapshot.Gen0Collections - firstSnapshot.Gen0Collections;
        result.TotalGen1Collections = lastSnapshot.Gen1Collections - firstSnapshot.Gen1Collections;
        result.TotalGen2Collections = lastSnapshot.Gen2Collections - firstSnapshot.Gen2Collections;

        var durationMinutes = (lastSnapshot.Timestamp - firstSnapshot.Timestamp).TotalMinutes;
        if (durationMinutes > 0)
        {
            var totalCollections = result.TotalGen0Collections + result.TotalGen1Collections + result.TotalGen2Collections;
            result.GarbageCollectionFrequency = totalCollections / durationMinutes;
        }
    }

    private static void CalculateMemoryStatistics(List<MemorySnapshot> snapshots, MemoryAnalysisResult result)
    {
        result.Recommendations = new List<string>();

        // High memory usage recommendations
        if (result.PeakWorkingSet > 1_000_000_000) // > 1GB
        {
            result.Recommendations.Add("Consider optimizing memory usage - peak working set exceeded 1GB");
        }

        // Frequent GC recommendations
        if (result.GarbageCollectionFrequency > 60) // > 1 per second average
        {
            result.Recommendations.Add("High garbage collection frequency detected - consider object pooling or reducing allocations");
        }

        // Memory leak recommendations
        if (result.PotentialMemoryLeaks.Count > 0)
        {
            result.Recommendations.Add("Potential memory leaks detected - investigate object references and disposal patterns");
        }

        // Gen2 collection recommendations
        if (result.TotalGen2Collections > result.TotalGen0Collections * 0.1) // > 10% of Gen0
        {
            result.Recommendations.Add("High Gen2 collection frequency - consider reducing long-lived object allocations");
        }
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

    /// <summary>
    /// Disposes of resources used by the memory analyzer.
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