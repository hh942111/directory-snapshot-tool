namespace DirectorySnapshot.Performance.Tests.MemoryTests;

/// <summary>
/// Configuration for memory leak detection.
/// </summary>
public class MemoryLeakDetectionConfig
{
    /// <summary>
    /// Gets or sets the memory leak threshold percentage.
    /// </summary>
    public double MemoryLeakThresholdPercent { get; set; } = 15.0;

    /// <summary>
    /// Gets or sets the memory threshold in bytes for stress testing.
    /// </summary>
    public long MemoryThresholdBytes { get; set; } = 2_000_000_000; // 2GB

    /// <summary>
    /// Gets or sets the interval for taking checkpoints during monitoring.
    /// </summary>
    public int CheckpointInterval { get; set; } = 10;

    /// <summary>
    /// Gets or sets the delay between iterations during testing.
    /// </summary>
    public TimeSpan DelayBetweenIterations { get; set; } = TimeSpan.Zero;

    /// <summary>
    /// Gets or sets a value indicating whether to continue testing on errors.
    /// </summary>
    public bool ContinueOnError { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to enable continuous monitoring.
    /// </summary>
    public bool EnableContinuousMonitoring { get; set; } = false;

    /// <summary>
    /// Gets or sets the monitoring interval for continuous monitoring.
    /// </summary>
    public TimeSpan MonitoringInterval { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Gets or sets the maximum number of checkpoints to retain.
    /// </summary>
    public int MaxCheckpointsRetained { get; set; } = 1000;
}

/// <summary>
/// Represents a memory checkpoint taken during monitoring.
/// </summary>
public class MemoryCheckpoint
{
    /// <summary>
    /// Gets or sets the label for this checkpoint.
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the timestamp when the checkpoint was taken.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the working set memory size in bytes.
    /// </summary>
    public long WorkingSet { get; set; }

    /// <summary>
    /// Gets or sets the private memory size in bytes.
    /// </summary>
    public long PrivateMemorySize { get; set; }

    /// <summary>
    /// Gets or sets the virtual memory size in bytes.
    /// </summary>
    public long VirtualMemorySize { get; set; }

    /// <summary>
    /// Gets or sets the managed memory size in bytes.
    /// </summary>
    public long ManagedMemory { get; set; }

    /// <summary>
    /// Gets or sets the number of Generation 0 garbage collections.
    /// </summary>
    public int Gen0Collections { get; set; }

    /// <summary>
    /// Gets or sets the number of Generation 1 garbage collections.
    /// </summary>
    public int Gen1Collections { get; set; }

    /// <summary>
    /// Gets or sets the number of Generation 2 garbage collections.
    /// </summary>
    public int Gen2Collections { get; set; }

    /// <summary>
    /// Gets or sets the number of threads.
    /// </summary>
    public int ThreadCount { get; set; }

    /// <summary>
    /// Gets or sets the number of system handles.
    /// </summary>
    public int HandleCount { get; set; }
}

/// <summary>
/// Results of a memory leak test for a specific operation.
/// </summary>
public class MemoryLeakTestResult
{
    /// <summary>
    /// Gets or sets the operation name being tested.
    /// </summary>
    public string OperationName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of iterations performed.
    /// </summary>
    public int Iterations { get; set; }

    /// <summary>
    /// Gets or sets the start time of the test.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the test.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the initial memory checkpoint.
    /// </summary>
    public MemoryCheckpoint? InitialMemory { get; set; }

    /// <summary>
    /// Gets or sets the final memory checkpoint.
    /// </summary>
    public MemoryCheckpoint? FinalMemory { get; set; }

    /// <summary>
    /// Gets or sets the checkpoints taken during the test.
    /// </summary>
    public List<MemoryCheckpoint> Checkpoints { get; set; } = new();

    /// <summary>
    /// Gets or sets the results from each iteration.
    /// </summary>
    public List<MemoryIterationResult> IterationResults { get; set; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether a memory leak was detected.
    /// </summary>
    public bool MemoryLeakDetected { get; set; }

    /// <summary>
    /// Gets or sets the memory increase in bytes from start to finish.
    /// </summary>
    public long MemoryIncreaseBytes { get; set; }

    /// <summary>
    /// Gets or sets the memory increase percentage from start to finish.
    /// </summary>
    public double MemoryIncreasePercent { get; set; }

    /// <summary>
    /// Gets or sets the confidence level in the leak detection (0-100).
    /// </summary>
    public double LeakConfidence { get; set; }

    /// <summary>
    /// Gets or sets the leak analysis description.
    /// </summary>
    public string LeakAnalysis { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets any exception that occurred during the test.
    /// </summary>
    public Exception? Exception { get; set; }
}

/// <summary>
/// Results from a single iteration of a memory leak test.
/// </summary>
public class MemoryIterationResult
{
    /// <summary>
    /// Gets or sets the iteration number.
    /// </summary>
    public int Iteration { get; set; }

    /// <summary>
    /// Gets or sets the start time of the iteration.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the iteration.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of the iteration.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the memory before the iteration.
    /// </summary>
    public long MemoryBefore { get; set; }

    /// <summary>
    /// Gets or sets the memory after the iteration.
    /// </summary>
    public long MemoryAfter { get; set; }

    /// <summary>
    /// Gets or sets the memory increase during the iteration.
    /// </summary>
    public long MemoryIncrease { get; set; }
}

/// <summary>
/// Results of a memory stress test.
/// </summary>
public class MemoryStressTestResult
{
    /// <summary>
    /// Gets or sets the operation name being tested.
    /// </summary>
    public string OperationName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the intended duration of the stress test.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the actual duration of the stress test.
    /// </summary>
    public TimeSpan ActualDuration { get; set; }

    /// <summary>
    /// Gets or sets the start time of the test.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the test.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the number of completed iterations.
    /// </summary>
    public int CompletedIterations { get; set; }

    /// <summary>
    /// Gets or sets the initial memory checkpoint.
    /// </summary>
    public MemoryCheckpoint? InitialMemory { get; set; }

    /// <summary>
    /// Gets or sets the final memory checkpoint.
    /// </summary>
    public MemoryCheckpoint? FinalMemory { get; set; }

    /// <summary>
    /// Gets or sets the checkpoints taken during the test.
    /// </summary>
    public List<MemoryCheckpoint> Checkpoints { get; set; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether a memory leak is suspected.
    /// </summary>
    public bool MemoryLeakSuspected { get; set; }

    /// <summary>
    /// Gets or sets the memory increase in bytes from start to finish.
    /// </summary>
    public long MemoryIncreaseBytes { get; set; }

    /// <summary>
    /// Gets or sets the memory increase percentage from start to finish.
    /// </summary>
    public double MemoryIncreasePercent { get; set; }

    /// <summary>
    /// Gets or sets the peak memory usage during the test.
    /// </summary>
    public long PeakMemoryUsage { get; set; }

    /// <summary>
    /// Gets or sets the exceptions that occurred during the test.
    /// </summary>
    public List<Exception> Exceptions { get; set; } = new();
}

/// <summary>
/// Analysis of object references to identify potential memory leaks.
/// </summary>
public class ObjectReferenceAnalysis
{
    /// <summary>
    /// Gets or sets the time when the analysis was performed.
    /// </summary>
    public DateTime AnalysisTime { get; set; }

    /// <summary>
    /// Gets or sets the target types that were analyzed.
    /// </summary>
    public List<string> TargetTypes { get; set; } = new();

    /// <summary>
    /// Gets or sets the type-specific analyses.
    /// </summary>
    public List<TypeReferenceAnalysis> TypeAnalyses { get; set; } = new();

    /// <summary>
    /// Gets or sets any exception that occurred during analysis.
    /// </summary>
    public Exception? Exception { get; set; }
}

/// <summary>
/// Analysis of object references for a specific type.
/// </summary>
public class TypeReferenceAnalysis
{
    /// <summary>
    /// Gets or sets the type name.
    /// </summary>
    public string TypeName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the number of objects in Generation 0.
    /// </summary>
    public int Generation0Count { get; set; }

    /// <summary>
    /// Gets or sets the number of objects in Generation 1.
    /// </summary>
    public int Generation1Count { get; set; }

    /// <summary>
    /// Gets or sets the number of objects in Generation 2.
    /// </summary>
    public int Generation2Count { get; set; }

    /// <summary>
    /// Gets or sets the number of objects in the Large Object Heap.
    /// </summary>
    public int LargeObjectHeapCount { get; set; }

    /// <summary>
    /// Gets the total number of objects for this type.
    /// </summary>
    public int TotalCount => Generation0Count + Generation1Count + Generation2Count + LargeObjectHeapCount;
}