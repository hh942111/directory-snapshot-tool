namespace DirectorySnapshot.Performance.Tests.MemoryTests;

/// <summary>
/// Represents a memory snapshot at a specific point in time.
/// </summary>
public class MemorySnapshot
{
    /// <summary>
    /// Gets or sets the timestamp when the snapshot was taken.
    /// </summary>
    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Gets or sets the label for this snapshot.
    /// </summary>
    public string Label { get; set; } = string.Empty;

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
    /// Gets or sets the paged memory size in bytes.
    /// </summary>
    public long PagedMemorySize { get; set; }

    /// <summary>
    /// Gets or sets the non-paged system memory size in bytes.
    /// </summary>
    public long NonPagedSystemMemorySize { get; set; }

    /// <summary>
    /// Gets or sets the paged system memory size in bytes.
    /// </summary>
    public long PagedSystemMemorySize { get; set; }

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
/// Results of memory usage analysis.
/// </summary>
public class MemoryAnalysisResult
{
    /// <summary>
    /// Gets or sets a value indicating whether the analysis is valid.
    /// </summary>
    public bool IsValid { get; set; }

    /// <summary>
    /// Gets or sets a message explaining the analysis status.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the peak working set memory observed.
    /// </summary>
    public long PeakWorkingSet { get; set; }

    /// <summary>
    /// Gets or sets the peak managed memory observed.
    /// </summary>
    public long PeakManagedMemory { get; set; }

    /// <summary>
    /// Gets or sets the average working set memory.
    /// </summary>
    public long AverageWorkingSet { get; set; }

    /// <summary>
    /// Gets or sets the average managed memory.
    /// </summary>
    public long AverageManagedMemory { get; set; }

    /// <summary>
    /// Gets or sets the memory growth trend (slope of linear regression).
    /// </summary>
    public double MemoryGrowthTrend { get; set; }

    /// <summary>
    /// Gets or sets the managed memory growth trend.
    /// </summary>
    public double ManagedMemoryGrowthTrend { get; set; }

    /// <summary>
    /// Gets or sets the list of potential memory leaks detected.
    /// </summary>
    public List<string> PotentialMemoryLeaks { get; set; } = new();

    /// <summary>
    /// Gets or sets the total number of Generation 0 collections.
    /// </summary>
    public int TotalGen0Collections { get; set; }

    /// <summary>
    /// Gets or sets the total number of Generation 1 collections.
    /// </summary>
    public int TotalGen1Collections { get; set; }

    /// <summary>
    /// Gets or sets the total number of Generation 2 collections.
    /// </summary>
    public int TotalGen2Collections { get; set; }

    /// <summary>
    /// Gets or sets the garbage collection frequency (collections per minute).
    /// </summary>
    public double GarbageCollectionFrequency { get; set; }

    /// <summary>
    /// Gets or sets the list of performance recommendations.
    /// </summary>
    public List<string> Recommendations { get; set; } = new();
}

/// <summary>
/// Results of profiling a specific operation.
/// </summary>
public class MemoryProfilingResult
{
    /// <summary>
    /// Gets or sets the name of the operation profiled.
    /// </summary>
    public string OperationName { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the start time of the operation.
    /// </summary>
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Gets or sets the end time of the operation.
    /// </summary>
    public DateTime EndTime { get; set; }

    /// <summary>
    /// Gets or sets the duration of the operation.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the memory snapshot before the operation.
    /// </summary>
    public MemorySnapshot BeforeSnapshot { get; set; } = new();

    /// <summary>
    /// Gets or sets the memory snapshot after the operation.
    /// </summary>
    public MemorySnapshot AfterSnapshot { get; set; } = new();

    /// <summary>
    /// Gets or sets the first cleanup snapshot.
    /// </summary>
    public MemorySnapshot CleanupSnapshot1 { get; set; } = new();

    /// <summary>
    /// Gets or sets the second cleanup snapshot.
    /// </summary>
    public MemorySnapshot CleanupSnapshot2 { get; set; } = new();

    /// <summary>
    /// Gets or sets the final snapshot after forced garbage collection.
    /// </summary>
    public MemorySnapshot FinalSnapshot { get; set; } = new();

    /// <summary>
    /// Gets or sets any exception that occurred during the operation.
    /// </summary>
    public Exception? OperationException { get; set; }

    /// <summary>
    /// Gets or sets the peak working set memory during the operation.
    /// </summary>
    public long PeakWorkingSet { get; set; }

    /// <summary>
    /// Gets or sets the peak managed memory during the operation.
    /// </summary>
    public long PeakManagedMemory { get; set; }

    /// <summary>
    /// Gets or sets the memory increase during the operation.
    /// </summary>
    public long MemoryIncrease { get; set; }

    /// <summary>
    /// Gets or sets the managed memory increase during the operation.
    /// </summary>
    public long ManagedMemoryIncrease { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a memory leak is suspected.
    /// </summary>
    public bool MemoryLeakSuspected { get; set; }

    /// <summary>
    /// Gets or sets the number of garbage collections triggered during the operation.
    /// </summary>
    public int GarbageCollectionsTriggered { get; set; }
}

/// <summary>
/// Configuration for memory stress testing.
/// </summary>
public class MemoryStressTestConfig
{
    /// <summary>
    /// Gets or sets the operation to execute repeatedly.
    /// </summary>
    public Func<Task> Operation { get; set; } = () => Task.CompletedTask;

    /// <summary>
    /// Gets or sets the number of iterations to perform.
    /// </summary>
    public int IterationCount { get; set; } = 100;

    /// <summary>
    /// Gets or sets the maximum memory threshold in bytes.
    /// </summary>
    public long MaxMemoryThreshold { get; set; } = 2_000_000_000; // 2GB

    /// <summary>
    /// Gets or sets the delay between iterations.
    /// </summary>
    public TimeSpan DelayBetweenIterations { get; set; } = TimeSpan.Zero;

    /// <summary>
    /// Gets or sets a value indicating whether to continue on error.
    /// </summary>
    public bool ContinueOnError { get; set; } = true;
}

/// <summary>
/// Results of a memory stress test.
/// </summary>
public class MemoryStressTestResult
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
    /// Gets or sets the total duration of the stress test.
    /// </summary>
    public TimeSpan Duration { get; set; }

    /// <summary>
    /// Gets or sets the memory snapshot at the start of the test.
    /// </summary>
    public MemorySnapshot StartSnapshot { get; set; } = new();

    /// <summary>
    /// Gets or sets the memory snapshot at the end of the test.
    /// </summary>
    public MemorySnapshot EndSnapshot { get; set; } = new();

    /// <summary>
    /// Gets or sets the results from each iteration.
    /// </summary>
    public List<MemoryProfilingResult> IterationResults { get; set; } = new();

    /// <summary>
    /// Gets or sets the exceptions that occurred during the test.
    /// </summary>
    public List<Exception> Exceptions { get; set; } = new();

    /// <summary>
    /// Gets or sets the number of completed iterations.
    /// </summary>
    public int CompletedIterations { get; set; }

    /// <summary>
    /// Gets or sets the total memory increase from start to end.
    /// </summary>
    public long TotalMemoryIncrease { get; set; }

    /// <summary>
    /// Gets or sets the total managed memory increase from start to end.
    /// </summary>
    public long TotalManagedMemoryIncrease { get; set; }

    /// <summary>
    /// Gets or sets the peak memory usage observed during the test.
    /// </summary>
    public long PeakMemoryUsage { get; set; }

    /// <summary>
    /// Gets or sets the average memory increase per iteration.
    /// </summary>
    public double AverageMemoryPerIteration { get; set; }

    /// <summary>
    /// Gets or sets the number of iterations where memory leaks were detected.
    /// </summary>
    public int MemoryLeaksDetected { get; set; }

    /// <summary>
    /// Gets or sets the total number of garbage collections during the test.
    /// </summary>
    public int TotalGarbageCollections { get; set; }
}