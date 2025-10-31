using BenchmarkDotNet.Attributes;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Performance.Tests.Benchmarks;

/// <summary>
/// Benchmarks for snapshot creation performance across various scenarios.
/// </summary>
[Config(typeof(PerformanceTestConfiguration))]
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net80)]
public class SnapshotCreationBenchmarks
{
    private ISnapshotService? _snapshotService;
    private IDirectoryConfigService? _directoryConfigService;
    private TestDirectoryInfo? _smallFilesTestDir;
    private TestDirectoryInfo? _largeFilesTestDir;
    private TestDirectoryInfo? _deepNestingTestDir;
    private TestDirectoryInfo? _wideStructureTestDir;
    private TestDirectoryInfo? _mixedContentTestDir;
    private DirectoryConfigInfo? _smallFilesConfig;
    private DirectoryConfigInfo? _largeFilesConfig;
    private DirectoryConfigInfo? _deepNestingConfig;
    private DirectoryConfigInfo? _wideStructureConfig;
    private DirectoryConfigInfo? _mixedContentConfig;
    private string? _tempDirectory;
    private ILogger? _logger;

    /// <summary>
    /// Gets or sets the number of files to use in the small files test.
    /// </summary>
    [Params(100, 1000, 5000)]
    public int SmallFilesCount { get; set; }

    /// <summary>
    /// Gets or sets the file size in KB for large files test.
    /// </summary>
    [Params(1024, 10240, 51200)] // 1MB, 10MB, 50MB
    public int LargeFileSizeKB { get; set; }

    /// <summary>
    /// Gets or sets the directory depth for deep nesting test.
    /// </summary>
    [Params(5, 10, 15)]
    public int DirectoryDepth { get; set; }

    /// <summary>
    /// Global setup for all benchmarks.
    /// </summary>
    [GlobalSetup]
    public async Task GlobalSetup()
    {
        // Setup logging
        _logger = new LoggerFactory().CreateLogger<SnapshotCreationBenchmarks>();

        // Create temporary directory for tests
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"PerformanceTests_{Guid.NewGuid():N}");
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

        // Create test data for different scenarios
        await SetupTestScenarios();
    }

    /// <summary>
    /// Setup for iteration-specific parameters.
    /// </summary>
    [IterationSetup]
    public async Task IterationSetup()
    {
        // Recreate test directories with current parameters
        await SetupParameterizedTestData();
    }

    /// <summary>
    /// Benchmark: Create snapshot with many small files.
    /// </summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("FileCount")]
    public async Task<SnapshotResult> CreateSnapshot_ManySmallFiles()
    {
        if (_snapshotService == null || _smallFilesConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        return await _snapshotService.CreateSnapshotAsync(
            _smallFilesConfig.Id,
            $"Small Files Benchmark - {SmallFilesCount} files",
            "Performance test with many small files",
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Create snapshot with few large files.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("FileSize")]
    public async Task<SnapshotResult> CreateSnapshot_FewLargeFiles()
    {
        if (_snapshotService == null || _largeFilesConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        return await _snapshotService.CreateSnapshotAsync(
            _largeFilesConfig.Id,
            $"Large Files Benchmark - {LargeFileSizeKB}KB files",
            "Performance test with large files",
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Create snapshot with deep directory nesting.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Structure")]
    public async Task<SnapshotResult> CreateSnapshot_DeepNesting()
    {
        if (_snapshotService == null || _deepNestingConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        return await _snapshotService.CreateSnapshotAsync(
            _deepNestingConfig.Id,
            $"Deep Nesting Benchmark - {DirectoryDepth} levels",
            "Performance test with deep directory structure",
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Create snapshot with wide directory structure.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Structure")]
    public async Task<SnapshotResult> CreateSnapshot_WideStructure()
    {
        if (_snapshotService == null || _wideStructureConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        return await _snapshotService.CreateSnapshotAsync(
            _wideStructureConfig.Id,
            "Wide Structure Benchmark",
            "Performance test with wide directory structure",
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Create snapshot with mixed content.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Mixed")]
    public async Task<SnapshotResult> CreateSnapshot_MixedContent()
    {
        if (_snapshotService == null || _mixedContentConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        return await _snapshotService.CreateSnapshotAsync(
            _mixedContentConfig.Id,
            "Mixed Content Benchmark",
            "Performance test with mixed file types and sizes",
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Create quick snapshot (auto-generated title).
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("QuickOps")]
    public async Task<SnapshotResult> CreateQuickSnapshot()
    {
        if (_snapshotService == null || _smallFilesConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        return await _snapshotService.CreateQuickSnapshotAsync(
            _smallFilesConfig.Id,
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Parallel snapshot creation (stress test).
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Concurrency")]
    public async Task ParallelSnapshotCreation()
    {
        if (_snapshotService == null || _smallFilesConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        var tasks = new List<Task<SnapshotResult>>();
        var concurrency = Environment.ProcessorCount;

        for (var i = 0; i < concurrency; i++)
        {
            var task = _snapshotService.CreateSnapshotAsync(
                _smallFilesConfig.Id,
                $"Parallel Snapshot {i}",
                "Concurrent snapshot creation test",
                cancellationToken: CancellationToken.None);
            tasks.Add(task);
        }

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Benchmark: Snapshot creation with ignore patterns.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Filtering")]
    public async Task<SnapshotResult> CreateSnapshot_WithIgnorePatterns()
    {
        if (_snapshotService == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        // Create test directory with files that should be ignored
        var (testDir, ignorePatterns) = TestDataGenerator.CreateIgnorePatternTestStructure(_tempDirectory!);

        try
        {
            var config = new DirectoryConfigInfo
            {
                Id = Guid.NewGuid(),
                Name = "Ignore Patterns Test",
                Path = testDir.RootPath,
                IgnorePatterns = ignorePatterns,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            return await _snapshotService.CreateSnapshotAsync(
                config.Id,
                "Ignore Patterns Benchmark",
                "Performance test with ignore patterns",
                cancellationToken: CancellationToken.None);
        }
        finally
        {
            TestDataGenerator.CleanupTestDirectory(testDir);
        }
    }

    /// <summary>
    /// Global cleanup for all benchmarks.
    /// </summary>
    [GlobalCleanup]
    public void GlobalCleanup()
    {
        // Clean up test directories
        CleanupTestDirectory(_smallFilesTestDir);
        CleanupTestDirectory(_largeFilesTestDir);
        CleanupTestDirectory(_deepNestingTestDir);
        CleanupTestDirectory(_wideStructureTestDir);
        CleanupTestDirectory(_mixedContentTestDir);

        // Clean up temporary directory
        if (_tempDirectory != null && Directory.Exists(_tempDirectory))
        {
            try
            {
                Directory.Delete(_tempDirectory, recursive: true);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Failed to cleanup temp directory: {ex.Message}");
            }
        }

        // Dispose services
        if (_snapshotService is IDisposable disposableService)
        {
            disposableService.Dispose();
        }
    }

    private async Task SetupTestScenarios()
    {
        // Create base test scenarios (will be recreated with parameters in IterationSetup)
        _smallFilesTestDir = TestDataGenerator.CreateComplexStructure(_tempDirectory!, ComplexityScenario.ManySmallFiles);
        _largeFilesTestDir = TestDataGenerator.CreateComplexStructure(_tempDirectory!, ComplexityScenario.FewLargeFiles);
        _deepNestingTestDir = TestDataGenerator.CreateComplexStructure(_tempDirectory!, ComplexityScenario.DeepNesting);
        _wideStructureTestDir = TestDataGenerator.CreateComplexStructure(_tempDirectory!, ComplexityScenario.WideStructure);
        _mixedContentTestDir = TestDataGenerator.CreateComplexStructure(_tempDirectory!, ComplexityScenario.MixedContent);

        // Create directory configurations
        _smallFilesConfig = await CreateDirectoryConfig("Small Files Test", _smallFilesTestDir.RootPath);
        _largeFilesConfig = await CreateDirectoryConfig("Large Files Test", _largeFilesTestDir.RootPath);
        _deepNestingConfig = await CreateDirectoryConfig("Deep Nesting Test", _deepNestingTestDir.RootPath);
        _wideStructureConfig = await CreateDirectoryConfig("Wide Structure Test", _wideStructureTestDir.RootPath);
        _mixedContentConfig = await CreateDirectoryConfig("Mixed Content Test", _mixedContentTestDir.RootPath);
    }

    private async Task SetupParameterizedTestData()
    {
        // Recreate small files test directory with current parameter
        if (_smallFilesTestDir != null)
        {
            TestDataGenerator.CleanupTestDirectory(_smallFilesTestDir);
        }

        _smallFilesTestDir = TestDataGenerator.CreateTestDirectory(
            _tempDirectory!,
            fileCount: SmallFilesCount,
            directoryDepth: 3,
            avgFileSize: 512);

        _smallFilesConfig = await CreateDirectoryConfig("Small Files Test", _smallFilesTestDir.RootPath);

        // Recreate large files test directory with current parameter
        if (_largeFilesTestDir != null)
        {
            TestDataGenerator.CleanupTestDirectory(_largeFilesTestDir);
        }

        _largeFilesTestDir = TestDataGenerator.CreateTestDirectory(
            _tempDirectory!,
            fileCount: 10,
            directoryDepth: 2,
            avgFileSize: LargeFileSizeKB * 1024);

        _largeFilesConfig = await CreateDirectoryConfig("Large Files Test", _largeFilesTestDir.RootPath);

        // Recreate deep nesting test directory with current parameter
        if (_deepNestingTestDir != null)
        {
            TestDataGenerator.CleanupTestDirectory(_deepNestingTestDir);
        }

        _deepNestingTestDir = TestDataGenerator.CreateTestDirectory(
            _tempDirectory!,
            fileCount: 1000,
            directoryDepth: DirectoryDepth,
            avgFileSize: 1024);

        _deepNestingConfig = await CreateDirectoryConfig("Deep Nesting Test", _deepNestingTestDir.RootPath);
    }

    private async Task<DirectoryConfigInfo> CreateDirectoryConfig(string name, string path)
    {
        if (_directoryConfigService == null)
            throw new InvalidOperationException("Directory config service not initialized");

        var config = new DirectoryConfigInfo
        {
            Id = Guid.NewGuid(),
            Name = name,
            Path = path,
            IgnorePatterns = Array.Empty<string>(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _directoryConfigService.AddDirectoryConfigAsync(config);
        return config;
    }

    private static void CleanupTestDirectory(TestDirectoryInfo? testDir)
    {
        if (testDir != null)
        {
            TestDataGenerator.CleanupTestDirectory(testDir);
        }
    }
}