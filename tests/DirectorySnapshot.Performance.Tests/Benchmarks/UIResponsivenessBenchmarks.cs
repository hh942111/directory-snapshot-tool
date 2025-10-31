using BenchmarkDotNet.Attributes;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Windows.Threading;

namespace DirectorySnapshot.Performance.Tests.Benchmarks;

/// <summary>
/// Benchmarks for UI responsiveness and thread performance in WPF scenarios.
/// </summary>
[Config(typeof(PerformanceTestConfiguration))]
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net80)]
public class UIResponsivenessBenchmarks
{
    private ISnapshotService? _snapshotService;
    private IDirectoryConfigService? _directoryConfigService;
    private TestDirectoryInfo? _testDirectory;
    private DirectoryConfigInfo? _directoryConfig;
    private string? _tempDirectory;
    private ILogger? _logger;
    private Dispatcher? _dispatcher;

    /// <summary>
    /// Gets or sets the number of UI operations to simulate.
    /// </summary>
    [Params(10, 50, 100)]
    public int UIOperationCount { get; set; }

    /// <summary>
    /// Gets or sets the delay between UI operations in milliseconds.
    /// </summary>
    [Params(0, 16, 33)] // 0ms, 60fps, 30fps
    public int UIOperationDelay { get; set; }

    /// <summary>
    /// Global setup for all benchmarks.
    /// </summary>
    [GlobalSetup]
    public async Task GlobalSetup()
    {
        _logger = new LoggerFactory().CreateLogger<UIResponsivenessBenchmarks>();
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"UIBenchmarks_{Guid.NewGuid():N}");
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

        // Create test data
        _testDirectory = TestDataGenerator.CreateTestDirectory(_tempDirectory, fileCount: 100, directoryDepth: 3, avgFileSize: 1024);
        _directoryConfig = new DirectoryConfigInfo
        {
            Id = Guid.NewGuid(),
            Name = "UI Test Directory",
            Path = _testDirectory.RootPath,
            IgnorePatterns = Array.Empty<string>(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _directoryConfigService.AddDirectoryConfigAsync(_directoryConfig);

        // Initialize dispatcher for UI thread simulation
        InitializeDispatcher();
    }

    /// <summary>
    /// Benchmark: Snapshot creation on background thread with UI updates.
    /// </summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("BackgroundOperations")]
    public async Task SnapshotCreation_WithUIUpdates()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        var progress = new Progress<int>(percent =>
        {
            // Simulate UI update on dispatcher thread
            SimulateUIUpdate($"Progress: {percent}%");
        });

        var cancellationToken = CancellationToken.None;

        // Create snapshot on background thread while simulating UI updates
        var snapshotTask = _snapshotService.CreateSnapshotAsync(
            _directoryConfig.Id,
            "UI Responsiveness Test",
            "Testing UI responsiveness during snapshot creation",
            cancellationToken: cancellationToken);

        // Simulate concurrent UI operations
        var uiTask = SimulateConcurrentUIOperationsAsync();

        await Task.WhenAll(snapshotTask, uiTask);
    }

    /// <summary>
    /// Benchmark: Multiple snapshots with progress reporting.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("ProgressReporting")]
    public async Task MultipleSnapshots_WithProgressReporting()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        var tasks = new List<Task>();
        var progressCounter = 0;

        for (var i = 0; i < 5; i++)
        {
            var snapshotIndex = i;
            var task = Task.Run(async () =>
            {
                var progress = new Progress<int>(percent =>
                {
                    Interlocked.Increment(ref progressCounter);
                    SimulateUIUpdate($"Snapshot {snapshotIndex + 1}: {percent}%");
                });

                await _snapshotService.CreateSnapshotAsync(
                    _directoryConfig.Id,
                    $"Concurrent Snapshot {snapshotIndex + 1}",
                    "Testing concurrent snapshot creation");
            });
            tasks.Add(task);
        }

        // Simulate UI responsiveness during concurrent operations
        var uiTask = SimulateConcurrentUIOperationsAsync();

        await Task.WhenAll(tasks.Concat(new[] { uiTask }));
    }

    /// <summary>
    /// Benchmark: UI thread blocking operations.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("UIBlocking")]
    public async Task UIThread_BlockingOperations()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        var uiOperations = new List<Task>();

        for (var i = 0; i < UIOperationCount; i++)
        {
            var operation = Task.Run(() =>
            {
                // Simulate UI-bound operation that could block
                SimulateUIUpdate($"Operation {i + 1}");

                // Simulate work that might block UI
                Thread.Sleep(UIOperationDelay);

                return Task.CompletedTask;
            });

            uiOperations.Add(operation);
        }

        await Task.WhenAll(uiOperations);
    }

    /// <summary>
    /// Benchmark: Asynchronous UI updates with proper dispatching.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("AsyncUI")]
    public async Task UIThread_AsyncOperations()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        var uiOperations = new List<Task>();

        for (var i = 0; i < UIOperationCount; i++)
        {
            var operationIndex = i;
            var operation = Task.Run(async () =>
            {
                // Simulate async UI operation
                await SimulateAsyncUIUpdateAsync($"Async Operation {operationIndex + 1}");

                if (UIOperationDelay > 0)
                {
                    await Task.Delay(UIOperationDelay);
                }
            });

            uiOperations.Add(operation);
        }

        await Task.WhenAll(uiOperations);
    }

    /// <summary>
    /// Benchmark: Data binding update performance.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("DataBinding")]
    public async Task DataBinding_UpdatePerformance()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        // Simulate loading snapshots for data binding
        var snapshots = await _snapshotService.GetSnapshotsAsync(_directoryConfig.Id);

        // Simulate data binding updates
        var bindingUpdates = new List<Task>();

        for (var i = 0; i < UIOperationCount; i++)
        {
            var update = Task.Run(async () =>
            {
                // Simulate property change notifications
                await SimulateDataBindingUpdateAsync($"Snapshot {i + 1}", snapshots.Count());

                if (UIOperationDelay > 0)
                {
                    await Task.Delay(UIOperationDelay);
                }
            });

            bindingUpdates.Add(update);
        }

        await Task.WhenAll(bindingUpdates);
    }

    /// <summary>
    /// Benchmark: UI virtualization performance.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Virtualization")]
    public async Task UIVirtualization_Performance()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        // Create many snapshots to test virtualization
        var createTasks = new List<Task>();
        for (var i = 0; i < 20; i++)
        {
            var task = _snapshotService.CreateSnapshotAsync(
                _directoryConfig.Id,
                $"Virtualization Test {i + 1}",
                "Testing UI virtualization performance");
            createTasks.Add(task);
        }

        await Task.WhenAll(createTasks);

        // Simulate virtualized UI scrolling/loading
        var snapshots = await _snapshotService.GetSnapshotsAsync(_directoryConfig.Id);
        var snapshotList = snapshots.ToList();

        var virtualizationTasks = new List<Task>();

        for (var i = 0; i < UIOperationCount; i++)
        {
            var task = Task.Run(async () =>
            {
                // Simulate loading virtual items
                var startIndex = i % Math.Max(1, snapshotList.Count - 10);
                var endIndex = Math.Min(startIndex + 10, snapshotList.Count);

                for (var j = startIndex; j < endIndex; j++)
                {
                    await SimulateVirtualItemLoadAsync(snapshotList[j]);
                }

                if (UIOperationDelay > 0)
                {
                    await Task.Delay(UIOperationDelay);
                }
            });

            virtualizationTasks.Add(task);
        }

        await Task.WhenAll(virtualizationTasks);
    }

    /// <summary>
    /// Benchmark: Memory pressure impact on UI responsiveness.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("MemoryPressure")]
    public async Task UIResponsiveness_UnderMemoryPressure()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        // Create memory pressure
        var memoryPressure = new List<byte[]>();
        for (var i = 0; i < 10; i++)
        {
            memoryPressure.Add(new byte[10 * 1024 * 1024]); // 10MB chunks
        }

        try
        {
            // Test UI responsiveness under memory pressure
            var uiTasks = new List<Task>();

            for (var i = 0; i < UIOperationCount; i++)
            {
                var task = Task.Run(async () =>
                {
                    await SimulateUIUpdate($"Memory Pressure Operation {i + 1}");

                    // Force some GC pressure
                    if (i % 5 == 0)
                    {
                        GC.Collect();
                    }

                    if (UIOperationDelay > 0)
                    {
                        await Task.Delay(UIOperationDelay);
                    }
                });

                uiTasks.Add(task);
            }

            await Task.WhenAll(uiTasks);
        }
        finally
        {
            // Clean up memory pressure
            memoryPressure.Clear();
            GC.Collect();
        }
    }

    /// <summary>
    /// Benchmark: Concurrent UI and background operations.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Concurrency")]
    public async Task ConcurrentUI_BackgroundOperations()
    {
        if (_snapshotService == null || _directoryConfig == null)
            throw new InvalidOperationException("Benchmark not properly initialized");

        // Start background operations
        var backgroundTasks = new List<Task>();
        for (var i = 0; i < 3; i++)
        {
            var task = _snapshotService.CreateSnapshotAsync(
                _directoryConfig.Id,
                $"Background Snapshot {i + 1}",
                "Background operation during UI testing");
            backgroundTasks.Add(task);
        }

        // Concurrent UI operations
        var uiTask = SimulateConcurrentUIOperationsAsync();

        await Task.WhenAll(backgroundTasks.Concat(new[] { uiTask }));
    }

    /// <summary>
    /// Global cleanup for all benchmarks.
    /// </summary>
    [GlobalCleanup]
    public void GlobalCleanup()
    {
        if (_testDirectory != null)
        {
            TestDataGenerator.CleanupTestDirectory(_testDirectory);
        }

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

        if (_snapshotService is IDisposable disposableService)
        {
            disposableService.Dispose();
        }

        _dispatcher?.InvokeShutdown();
    }

    private void InitializeDispatcher()
    {
        // Create a dispatcher for UI thread simulation
        var thread = new Thread(() =>
        {
            _dispatcher = Dispatcher.CurrentDispatcher;
            Dispatcher.Run();
        })
        {
            SetApartmentState = ApartmentState.STA
        };

        thread.Start();

        // Wait for dispatcher to be ready
        var timeout = TimeSpan.FromSeconds(5);
        var start = DateTime.UtcNow;
        while (_dispatcher == null && DateTime.UtcNow - start < timeout)
        {
            Thread.Sleep(10);
        }

        if (_dispatcher == null)
        {
            throw new InvalidOperationException("Failed to initialize dispatcher");
        }
    }

    private void SimulateUIUpdate(string message)
    {
        // Simulate UI update operation
        _dispatcher?.BeginInvoke(() =>
        {
            // Simulate UI work
            var dummy = message.GetHashCode();
            Thread.SpinWait(100); // Simulate UI rendering time
        }, DispatcherPriority.Normal);
    }

    private async Task SimulateAsyncUIUpdateAsync(string message)
    {
        if (_dispatcher == null) return;

        await _dispatcher.BeginInvoke(async () =>
        {
            // Simulate async UI work
            await Task.Delay(1);
            var dummy = message.GetHashCode();
            Thread.SpinWait(50);
        }, DispatcherPriority.Normal);
    }

    private async Task SimulateDataBindingUpdateAsync(string itemName, int itemCount)
    {
        await Task.Delay(1); // Simulate async data loading

        // Simulate property change notification overhead
        for (var i = 0; i < 5; i++)
        {
            var dummy = $"{itemName}_{itemCount}_{i}".GetHashCode();
            Thread.SpinWait(20);
        }
    }

    private async Task SimulateVirtualItemLoadAsync(SnapshotInfo snapshot)
    {
        await Task.Delay(1); // Simulate async item loading

        // Simulate item rendering overhead
        var dummy = snapshot.Title.GetHashCode() + snapshot.FileCount.GetHashCode();
        Thread.SpinWait(30);
    }

    private async Task SimulateConcurrentUIOperationsAsync()
    {
        var operations = new List<Task>();

        for (var i = 0; i < UIOperationCount; i++)
        {
            var operation = Task.Run(async () =>
            {
                await SimulateAsyncUIUpdateAsync($"Concurrent UI {i + 1}");

                if (UIOperationDelay > 0)
                {
                    await Task.Delay(UIOperationDelay);
                }
            });

            operations.Add(operation);
        }

        await Task.WhenAll(operations);
    }
}