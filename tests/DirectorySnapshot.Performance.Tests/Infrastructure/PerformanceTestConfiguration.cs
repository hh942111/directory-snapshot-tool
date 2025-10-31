using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Diagnosers;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Loggers;

namespace DirectorySnapshot.Performance.Tests.Infrastructure;

/// <summary>
/// Configuration for performance tests with optimized settings for accurate measurements.
/// </summary>
public class PerformanceTestConfiguration : ManualConfig
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PerformanceTestConfiguration"/> class.
    /// </summary>
    public PerformanceTestConfiguration()
    {
        // Add standard columns for comprehensive reporting
        AddColumn(StatisticColumn.Mean);
        AddColumn(StatisticColumn.Median);
        AddColumn(StatisticColumn.StdDev);
        AddColumn(StatisticColumn.Min);
        AddColumn(StatisticColumn.Max);
        AddColumn(StatisticColumn.P95);
        AddColumn(BaselineColumn.RatioMean);
        AddColumn(RankColumn.Arabic);

        // Add memory diagnoser for memory allocation tracking
        AddDiagnoser(MemoryDiagnoser.Default);

        // Add threading diagnoser for concurrent operations
        AddDiagnoser(ThreadingDiagnoser.Default);

        // Add hardware counters for detailed CPU metrics (Windows only)
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            AddHardwareCounters(
                HardwareCounter.BranchMispredictions,
                HardwareCounter.BranchInstructions,
                HardwareCounter.CacheMisses,
                HardwareCounter.LlcMisses,
                HardwareCounter.InstructionRetired,
                HardwareCounter.UnhaltedCoreCycles);
        }

        // Add exporters for various output formats
        AddExporter(CsvExporter.Default);
        AddExporter(JsonExporter.Full);
        AddExporter(HtmlExporter.Default);
        AddExporter(MarkdownExporter.GitHub);
        AddExporter(PlainExporter.Default);

        // Add console logger with detailed output
        AddLogger(ConsoleLogger.Default);

        // Configure job settings for consistent results
        AddJob(Job.Default
            .WithRuntime(CoreRuntime.Core80)
            .WithJit(Jit.RyuJit)
            .WithPlatform(Platform.X64)
            .WithGcServer(true)
            .WithGcConcurrent(true)
            .WithGcRetainVm(true)
            .WithWarmupCount(3)
            .WithIterationCount(10)
            .WithLaunchCount(1)
            .WithUnrollFactor(16)
            .WithInvocationCount(1)
            .WithStrategy(RunStrategy.Throughput)
            .WithId("PerformanceTest"));

        // Add memory pressure job for stress testing
        AddJob(Job.Default
            .WithRuntime(CoreRuntime.Core80)
            .WithJit(Jit.RyuJit)
            .WithPlatform(Platform.X64)
            .WithGcServer(false)
            .WithGcConcurrent(false)
            .WithGcForce(true)
            .WithWarmupCount(1)
            .WithIterationCount(5)
            .WithLaunchCount(1)
            .WithUnrollFactor(1)
            .WithInvocationCount(1)
            .WithStrategy(RunStrategy.ColdStart)
            .WithId("MemoryPressure"));

        // Set global setup and cleanup
        WithOption(ConfigOptions.DisableOptimizationsValidator, true);
        WithOption(ConfigOptions.KeepBenchmarkFiles, true);
        WithSummaryStyle(SummaryStyle.Default.WithRatioStyle(RatioStyle.Trend));
    }

    /// <summary>
    /// Creates a configuration optimized for quick feedback during development.
    /// </summary>
    /// <returns>A development-oriented configuration.</returns>
    public static PerformanceTestConfiguration CreateDevelopmentConfig()
    {
        var config = new PerformanceTestConfiguration();
        config.AddJob(Job.Default
            .WithRuntime(CoreRuntime.Core80)
            .WithWarmupCount(1)
            .WithIterationCount(3)
            .WithLaunchCount(1)
            .WithUnrollFactor(1)
            .WithInvocationCount(1)
            .WithStrategy(RunStrategy.Throughput)
            .WithId("Development"));

        return config;
    }

    /// <summary>
    /// Creates a configuration optimized for continuous integration environments.
    /// </summary>
    /// <returns>A CI-oriented configuration.</returns>
    public static PerformanceTestConfiguration CreateContinuousIntegrationConfig()
    {
        var config = new PerformanceTestConfiguration();
        config.AddJob(Job.Default
            .WithRuntime(CoreRuntime.Core80)
            .WithWarmupCount(2)
            .WithIterationCount(5)
            .WithLaunchCount(1)
            .WithUnrollFactor(8)
            .WithInvocationCount(1)
            .WithStrategy(RunStrategy.Throughput)
            .WithId("CI"));

        return config;
    }

    /// <summary>
    /// Creates a configuration optimized for detailed analysis and reporting.
    /// </summary>
    /// <returns>A production analysis configuration.</returns>
    public static PerformanceTestConfiguration CreateProductionAnalysisConfig()
    {
        var config = new PerformanceTestConfiguration();
        config.AddJob(Job.Default
            .WithRuntime(CoreRuntime.Core80)
            .WithWarmupCount(5)
            .WithIterationCount(20)
            .WithLaunchCount(3)
            .WithUnrollFactor(32)
            .WithInvocationCount(1)
            .WithStrategy(RunStrategy.Throughput)
            .WithId("ProductionAnalysis"));

        return config;
    }
}