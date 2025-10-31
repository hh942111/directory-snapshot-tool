using BenchmarkDotNet.Attributes;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace DirectorySnapshot.Performance.Tests.Benchmarks;

/// <summary>
/// Benchmarks for application startup performance including service initialization and cold start scenarios.
/// </summary>
[Config(typeof(PerformanceTestConfiguration))]
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net80)]
public class StartupPerformanceBenchmarks
{
    private string? _tempDirectory;
    private ILogger? _logger;

    /// <summary>
    /// Gets or sets the number of directory configurations to create during startup.
    /// </summary>
    [Params(0, 10, 100, 500)]
    public int DirectoryConfigCount { get; set; }

    /// <summary>
    /// Gets or sets the number of existing snapshots to load during startup.
    /// </summary>
    [Params(0, 50, 200, 1000)]
    public int ExistingSnapshotCount { get; set; }

    /// <summary>
    /// Global setup for all benchmarks.
    /// </summary>
    [GlobalSetup]
    public void GlobalSetup()
    {
        _logger = new LoggerFactory().CreateLogger<StartupPerformanceBenchmarks>();
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"StartupBenchmarks_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDirectory);
    }

    /// <summary>
    /// Setup for iteration-specific parameters.
    /// </summary>
    [IterationSetup]
    public async Task IterationSetup()
    {
        // Create test data for startup scenario
        await CreateStartupTestDataAsync();
    }

    /// <summary>
    /// Benchmark: Core service container initialization.
    /// </summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("ServiceInitialization")]
    public ServiceProvider InitializeServiceContainer()
    {
        var services = new ServiceCollection();

        // Register core services
        services.AddSingleton<ILogger>(_logger!);
        services.AddTransient<IDirectoryConfigService, DirectoryConfigService>();
        services.AddTransient<IFileOperationsService, FileOperationsService>();

        // Mock screenshot service for performance testing
        services.AddTransient<IScreenshotService>(provider =>
        {
            var mock = new Mock<IScreenshotService>();
            mock.Setup(x => x.CaptureScreenshotAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ScreenshotResult { Success = true, FilePath = string.Empty });
            return mock.Object;
        });

        services.AddTransient<ISnapshotService>(provider =>
        {
            var directoryConfigService = provider.GetRequiredService<IDirectoryConfigService>();
            var screenshotService = provider.GetRequiredService<IScreenshotService>();
            var logger = provider.GetRequiredService<ILogger>();
            var snapshotRootPath = Path.Combine(_tempDirectory!, "Snapshots");
            return new SnapshotService(directoryConfigService, screenshotService, logger, snapshotRootPath);
        });

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Benchmark: Service container with full application services.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("ServiceInitialization")]
    public ServiceProvider InitializeFullServiceContainer()
    {
        var services = new ServiceCollection();

        // Register all application services
        services.AddSingleton<ILogger>(_logger!);
        services.AddLogging();
        services.AddTransient<IDirectoryConfigService, DirectoryConfigService>();
        services.AddTransient<IFileOperationsService, FileOperationsService>();

        // Mock services for testing
        services.AddTransient<IScreenshotService>(provider =>
        {
            var mock = new Mock<IScreenshotService>();
            mock.Setup(x => x.CaptureScreenshotAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ScreenshotResult { Success = true, FilePath = string.Empty });
            return mock.Object;
        });

        services.AddTransient<IHotkeyService>(provider =>
        {
            var mock = new Mock<IHotkeyService>();
            return mock.Object;
        });

        services.AddTransient<ISnapshotService>(provider =>
        {
            var directoryConfigService = provider.GetRequiredService<IDirectoryConfigService>();
            var screenshotService = provider.GetRequiredService<IScreenshotService>();
            var logger = provider.GetRequiredService<ILogger>();
            var snapshotRootPath = Path.Combine(_tempDirectory!, "Snapshots");
            return new SnapshotService(directoryConfigService, screenshotService, logger, snapshotRootPath);
        });

        return services.BuildServiceProvider();
    }

    /// <summary>
    /// Benchmark: Directory configuration service startup with existing configurations.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("DataLoading")]
    public async Task<IDirectoryConfigService> InitializeDirectoryConfigService()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILogger>(_logger!);
        services.AddTransient<IDirectoryConfigService, DirectoryConfigService>();

        var serviceProvider = services.BuildServiceProvider();
        var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();

        // Load existing configurations (simulates startup data loading)
        var configs = await directoryConfigService.GetAllDirectoryConfigsAsync();

        return directoryConfigService;
    }

    /// <summary>
    /// Benchmark: Snapshot service startup with existing snapshots.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("DataLoading")]
    public async Task<ISnapshotService> InitializeSnapshotService()
    {
        var services = new ServiceCollection();
        services.AddSingleton<ILogger>(_logger!);
        services.AddTransient<IDirectoryConfigService, DirectoryConfigService>();

        services.AddTransient<IScreenshotService>(provider =>
        {
            var mock = new Mock<IScreenshotService>();
            mock.Setup(x => x.CaptureScreenshotAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ScreenshotResult { Success = true, FilePath = string.Empty });
            return mock.Object;
        });

        var serviceProvider = services.BuildServiceProvider();
        var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
        var screenshotService = serviceProvider.GetRequiredService<IScreenshotService>();

        var snapshotRootPath = Path.Combine(_tempDirectory!, "Snapshots");
        var snapshotService = new SnapshotService(directoryConfigService, screenshotService, _logger!, snapshotRootPath);

        // Simulate loading existing snapshots
        var configs = await directoryConfigService.GetAllDirectoryConfigsAsync();
        foreach (var config in configs)
        {
            await snapshotService.GetSnapshotsAsync(config.Id);
        }

        return snapshotService;
    }

    /// <summary>
    /// Benchmark: Cold start application initialization.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("ColdStart")]
    public async Task<ServiceProvider> ColdStartApplication()
    {
        // Simulate cold start by clearing caches and forcing GC
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var serviceProvider = InitializeFullServiceContainer();

        // Initialize all services (simulate application startup)
        var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
        var snapshotService = serviceProvider.GetRequiredService<ISnapshotService>();
        var fileOperationsService = serviceProvider.GetRequiredService<IFileOperationsService>();

        // Load initial data
        var configs = await directoryConfigService.GetAllDirectoryConfigsAsync();

        // Preload some snapshots
        var loadTasks = configs.Take(5).Select(async config =>
        {
            var snapshots = await snapshotService.GetSnapshotsAsync(config.Id);
            return snapshots.Count();
        });

        await Task.WhenAll(loadTasks);

        return serviceProvider;
    }

    /// <summary>
    /// Benchmark: Warm start application initialization.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("WarmStart")]
    public async Task<ServiceProvider> WarmStartApplication()
    {
        // Simulate warm start (previous initialization has warmed up JIT)
        var serviceProvider = InitializeFullServiceContainer();

        var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
        var snapshotService = serviceProvider.GetRequiredService<ISnapshotService>();

        // Quick data loading
        var configs = await directoryConfigService.GetAllDirectoryConfigsAsync();

        return serviceProvider;
    }

    /// <summary>
    /// Benchmark: Concurrent service initialization.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Concurrency")]
    public async Task<ServiceProvider[]> ConcurrentServiceInitialization()
    {
        var tasks = new Task<ServiceProvider>[Environment.ProcessorCount];

        for (var i = 0; i < tasks.Length; i++)
        {
            tasks[i] = Task.Run(async () =>
            {
                var serviceProvider = InitializeFullServiceContainer();

                // Initialize services concurrently
                var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
                await directoryConfigService.GetAllDirectoryConfigsAsync();

                return serviceProvider;
            });
        }

        return await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Benchmark: Service resolution performance.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("ServiceResolution")]
    public void ServiceResolutionPerformance()
    {
        using var serviceProvider = InitializeFullServiceContainer();

        // Resolve services multiple times to test container performance
        for (var i = 0; i < 1000; i++)
        {
            var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
            var snapshotService = serviceProvider.GetRequiredService<ISnapshotService>();
            var fileOperationsService = serviceProvider.GetRequiredService<IFileOperationsService>();
            var screenshotService = serviceProvider.GetRequiredService<IScreenshotService>();

            // Ensure services are properly resolved
            _ = directoryConfigService.GetType();
            _ = snapshotService.GetType();
            _ = fileOperationsService.GetType();
            _ = screenshotService.GetType();
        }
    }

    /// <summary>
    /// Benchmark: Application shutdown performance.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Shutdown")]
    public async Task ApplicationShutdown()
    {
        var serviceProvider = InitializeFullServiceContainer();

        // Initialize services
        var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();
        var snapshotService = serviceProvider.GetRequiredService<ISnapshotService>();

        // Simulate some work
        await directoryConfigService.GetAllDirectoryConfigsAsync();

        // Measure shutdown time
        if (serviceProvider is IAsyncDisposable asyncDisposable)
        {
            await asyncDisposable.DisposeAsync();
        }
        else
        {
            serviceProvider.Dispose();
        }
    }

    /// <summary>
    /// Benchmark: Memory overhead of service initialization.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("MemoryOverhead")]
    public ServiceProvider MeasureMemoryOverhead()
    {
        // Force GC before measurement
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var initialMemory = GC.GetTotalMemory(false);

        var serviceProvider = InitializeFullServiceContainer();

        // Initialize all services to measure actual memory usage
        var services = new object[]
        {
            serviceProvider.GetRequiredService<IDirectoryConfigService>(),
            serviceProvider.GetRequiredService<ISnapshotService>(),
            serviceProvider.GetRequiredService<IFileOperationsService>(),
            serviceProvider.GetRequiredService<IScreenshotService>()
        };

        var finalMemory = GC.GetTotalMemory(false);
        var memoryOverhead = finalMemory - initialMemory;

        // Log memory overhead for analysis
        _logger?.LogInformation("Service initialization memory overhead: {MemoryOverhead:N0} bytes", memoryOverhead);

        return serviceProvider;
    }

    /// <summary>
    /// Global cleanup for all benchmarks.
    /// </summary>
    [GlobalCleanup]
    public void GlobalCleanup()
    {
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
    }

    private async Task CreateStartupTestDataAsync()
    {
        if (_tempDirectory == null) return;

        // Clean up previous iteration data
        var dataDir = Path.Combine(_tempDirectory, "TestData");
        if (Directory.Exists(dataDir))
        {
            Directory.Delete(dataDir, recursive: true);
        }
        Directory.CreateDirectory(dataDir);

        // Create directory configurations
        var services = new ServiceCollection();
        services.AddSingleton<ILogger>(_logger!);
        services.AddTransient<IDirectoryConfigService, DirectoryConfigService>();

        using var serviceProvider = services.BuildServiceProvider();
        var directoryConfigService = serviceProvider.GetRequiredService<IDirectoryConfigService>();

        var configs = new List<DirectoryConfigInfo>();
        for (var i = 0; i < DirectoryConfigCount; i++)
        {
            var testDir = TestDataGenerator.CreateTestDirectory(
                dataDir,
                fileCount: 10,
                directoryDepth: 2,
                avgFileSize: 1024);

            var config = new DirectoryConfigInfo
            {
                Id = Guid.NewGuid(),
                Name = $"Test Config {i + 1}",
                Path = testDir.RootPath,
                IgnorePatterns = Array.Empty<string>(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await directoryConfigService.AddDirectoryConfigAsync(config);
            configs.Add(config);
        }

        // Create existing snapshots
        if (ExistingSnapshotCount > 0 && configs.Count > 0)
        {
            services.AddTransient<IScreenshotService>(provider =>
            {
                var mock = new Mock<IScreenshotService>();
                mock.Setup(x => x.CaptureScreenshotAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new ScreenshotResult { Success = true, FilePath = string.Empty });
                return mock.Object;
            });

            using var snapshotServiceProvider = services.BuildServiceProvider();
            var screenshotService = snapshotServiceProvider.GetRequiredService<IScreenshotService>();
            var directoryConfigServiceForSnapshots = snapshotServiceProvider.GetRequiredService<IDirectoryConfigService>();

            var snapshotRootPath = Path.Combine(_tempDirectory, "Snapshots");
            var snapshotService = new SnapshotService(directoryConfigServiceForSnapshots, screenshotService, _logger!, snapshotRootPath);

            var snapshotTasks = new List<Task>();
            var snapshotsPerConfig = Math.Max(1, ExistingSnapshotCount / configs.Count);

            foreach (var config in configs)
            {
                for (var j = 0; j < snapshotsPerConfig && snapshotTasks.Count < ExistingSnapshotCount; j++)
                {
                    var task = snapshotService.CreateSnapshotAsync(
                        config.Id,
                        $"Startup Test Snapshot {j + 1}",
                        "Snapshot for startup performance testing");
                    snapshotTasks.Add(task);
                }
            }

            await Task.WhenAll(snapshotTasks);

            if (snapshotService is IDisposable disposableService)
            {
                disposableService.Dispose();
            }
        }
    }
}