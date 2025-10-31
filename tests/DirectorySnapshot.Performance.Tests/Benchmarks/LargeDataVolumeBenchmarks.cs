using BenchmarkDotNet.Attributes;
using DirectorySnapshot.Performance.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Performance.Tests.Benchmarks;

/// <summary>
/// Benchmarks for large data volume scenarios to test scalability and performance limits.
/// </summary>
[Config(typeof(PerformanceTestConfiguration))]
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net80)]
public class LargeDataVolumeBenchmarks
{
    private ISnapshotService? _snapshotService;
    private IDirectoryConfigService? _directoryConfigService;
    private string? _tempDirectory;
    private ILogger? _logger;
    private readonly Dictionary<string, TestDirectoryInfo> _testDirectories = new();
    private readonly Dictionary<string, DirectoryConfigInfo> _directoryConfigs = new();

    /// <summary>
    /// Gets or sets the file count for large volume tests.
    /// </summary>
    [Params(1000, 10000, 50000, 100000)]
    public int FileCount { get; set; }

    /// <summary>
    /// Gets or sets the file size in KB for large volume tests.
    /// </summary>
    [Params(1, 10, 100)] // 1KB, 10KB, 100KB per file
    public int FileSizeKB { get; set; }

    /// <summary>
    /// Gets or sets the directory depth for large volume tests.
    /// </summary>
    [Params(5, 10, 20)]
    public int DirectoryDepth { get; set; }

    /// <summary>
    /// Global setup for all benchmarks.
    /// </summary>
    [GlobalSetup]
    public async Task GlobalSetup()
    {
        _logger = new LoggerFactory().CreateLogger<LargeDataVolumeBenchmarks>();
        _tempDirectory = Path.Combine(Path.GetTempPath(), $"LargeDataBenchmarks_{Guid.NewGuid():N}");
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

        _logger.LogInformation("Large data volume benchmarks initialized");
    }

    /// <summary>
    /// Setup for iteration-specific parameters.
    /// </summary>
    [IterationSetup]
    public async Task IterationSetup()
    {
        // Create test scenario identifier
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";

        // Create test data if not already exists for this scenario
        if (!_testDirectories.ContainsKey(scenarioKey))
        {
            _logger?.LogInformation("Creating large data scenario: {Scenario}", scenarioKey);

            var testDir = TestDataGenerator.CreateTestDirectory(
                _tempDirectory!,
                fileCount: FileCount,
                directoryDepth: DirectoryDepth,
                avgFileSize: FileSizeKB * 1024);

            var config = new DirectoryConfigInfo
            {
                Id = Guid.NewGuid(),
                Name = $"Large Data Test - {scenarioKey}",
                Path = testDir.RootPath,
                IgnorePatterns = Array.Empty<string>(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _directoryConfigService!.AddDirectoryConfigAsync(config);

            _testDirectories[scenarioKey] = testDir;
            _directoryConfigs[scenarioKey] = config;

            _logger?.LogInformation("Created scenario {Scenario}: {FileCount} files, {TotalSize:N0} bytes",
                scenarioKey, testDir.FileCount, testDir.TotalSize);
        }
    }

    /// <summary>
    /// Benchmark: Snapshot creation with large number of small files.
    /// </summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("LargeVolume")]
    public async Task<SnapshotResult> CreateSnapshot_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var config = _directoryConfigs[scenarioKey];

        if (_snapshotService == null)
            throw new InvalidOperationException("Snapshot service not initialized");

        return await _snapshotService.CreateSnapshotAsync(
            config.Id,
            $"Large Volume Snapshot - {FileCount} files",
            $"Benchmark with {FileCount} files of {FileSizeKB}KB each",
            cancellationToken: CancellationToken.None);
    }

    /// <summary>
    /// Benchmark: Directory enumeration performance with large volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Enumeration")]
    public async Task<int> EnumerateDirectory_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        return await Task.Run(() =>
        {
            var fileCount = 0;
            var files = Directory.EnumerateFiles(testDir.RootPath, "*", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                fileCount++;
                // Simulate some work with each file
                _ = Path.GetFileName(file);
            }

            return fileCount;
        });
    }

    /// <summary>
    /// Benchmark: File metadata collection for large volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Metadata")]
    public async Task<long> CollectFileMetadata_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        return await Task.Run(() =>
        {
            var totalSize = 0L;
            var files = Directory.EnumerateFiles(testDir.RootPath, "*", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                totalSize += fileInfo.Length;

                // Simulate metadata collection
                _ = fileInfo.CreationTime;
                _ = fileInfo.LastWriteTime;
                _ = fileInfo.LastAccessTime;
            }

            return totalSize;
        });
    }

    /// <summary>
    /// Benchmark: Parallel file processing for large volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Parallel")]
    public async Task<long> ProcessFiles_Parallel()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        var files = Directory.GetFiles(testDir.RootPath, "*", SearchOption.AllDirectories);
        var totalSize = 0L;

        await Parallel.ForEachAsync(files, new ParallelOptions
        {
            MaxDegreeOfParallelism = Environment.ProcessorCount
        }, async (file, ct) =>
        {
            await Task.Yield(); // Make it async

            var fileInfo = new FileInfo(file);
            Interlocked.Add(ref totalSize, fileInfo.Length);

            // Simulate some processing
            await Task.Delay(1, ct);
        });

        return totalSize;
    }

    /// <summary>
    /// Benchmark: Memory usage with large directory structures.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Memory")]
    public async Task<Dictionary<string, FileInfo>> LoadDirectoryIntoMemory()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        return await Task.Run(() =>
        {
            var fileMap = new Dictionary<string, FileInfo>();
            var files = Directory.EnumerateFiles(testDir.RootPath, "*", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                var relativePath = Path.GetRelativePath(testDir.RootPath, file);
                fileMap[relativePath] = new FileInfo(file);
            }

            return fileMap;
        });
    }

    /// <summary>
    /// Benchmark: Checksum calculation for large data volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Checksum")]
    public async Task<string> CalculateChecksum_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        return await CalculateDirectoryChecksumAsync(testDir.RootPath);
    }

    /// <summary>
    /// Benchmark: File compression for large volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Compression")]
    public async Task<long> CompressFiles_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        var compressedDir = Path.Combine(_tempDirectory!, $"Compressed_{scenarioKey}");
        Directory.CreateDirectory(compressedDir);

        var totalCompressedSize = 0L;
        var files = Directory.GetFiles(testDir.RootPath, "*", SearchOption.AllDirectories);

        await Parallel.ForEachAsync(files, new ParallelOptions
        {
            MaxDegreeOfParallelism = Environment.ProcessorCount / 2 // Limit to avoid I/O saturation
        }, async (sourceFile, ct) =>
        {
            var relativePath = Path.GetRelativePath(testDir.RootPath, sourceFile);
            var compressedFile = Path.Combine(compressedDir, relativePath + ".gz");
            var compressedFileDir = Path.GetDirectoryName(compressedFile);

            if (!string.IsNullOrEmpty(compressedFileDir))
            {
                Directory.CreateDirectory(compressedFileDir);
            }

            await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using var compressedStream = new FileStream(compressedFile, FileMode.Create, FileAccess.Write, FileShare.None);
            await using var gzipStream = new System.IO.Compression.GZipStream(compressedStream, System.IO.Compression.CompressionMode.Compress);

            await sourceStream.CopyToAsync(gzipStream, ct);
            await gzipStream.FlushAsync(ct);

            var compressedFileInfo = new FileInfo(compressedFile);
            Interlocked.Add(ref totalCompressedSize, compressedFileInfo.Length);
        });

        // Cleanup compressed files
        Directory.Delete(compressedDir, recursive: true);

        return totalCompressedSize;
    }

    /// <summary>
    /// Benchmark: Search operations over large data volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Search")]
    public async Task<List<string>> SearchFiles_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var testDir = _testDirectories[scenarioKey];

        return await Task.Run(() =>
        {
            var searchResults = new List<string>();
            var searchPatterns = new[] { "*.txt", "*.log", "*.json", "*.xml" };

            foreach (var pattern in searchPatterns)
            {
                var files = Directory.EnumerateFiles(testDir.RootPath, pattern, SearchOption.AllDirectories);
                searchResults.AddRange(files);
            }

            return searchResults.Distinct().ToList();
        });
    }

    /// <summary>
    /// Benchmark: Concurrent snapshot operations.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Concurrency")]
    public async Task ConcurrentSnapshots_LargeVolume()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var config = _directoryConfigs[scenarioKey];

        if (_snapshotService == null)
            throw new InvalidOperationException("Snapshot service not initialized");

        var concurrencyLevel = Math.Min(4, Environment.ProcessorCount);
        var tasks = new List<Task<SnapshotResult>>();

        for (var i = 0; i < concurrencyLevel; i++)
        {
            var task = _snapshotService.CreateSnapshotAsync(
                config.Id,
                $"Concurrent Snapshot {i + 1} - {FileCount} files",
                $"Concurrent benchmark with {FileCount} files");
            tasks.Add(task);
        }

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Benchmark: Memory pressure simulation with large volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("MemoryPressure")]
    public async Task<SnapshotResult> CreateSnapshot_UnderMemoryPressure()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var config = _directoryConfigs[scenarioKey];

        if (_snapshotService == null)
            throw new InvalidOperationException("Snapshot service not initialized");

        // Create memory pressure
        var memoryPressure = new List<byte[]>();
        var pressureSize = Math.Min(500, FileCount / 10); // Scale with file count

        try
        {
            for (var i = 0; i < pressureSize; i++)
            {
                memoryPressure.Add(new byte[1024 * 1024]); // 1MB chunks
            }

            // Perform snapshot creation under memory pressure
            return await _snapshotService.CreateSnapshotAsync(
                config.Id,
                $"Memory Pressure Snapshot - {FileCount} files",
                $"Snapshot created under memory pressure with {FileCount} files");
        }
        finally
        {
            // Clean up memory pressure
            memoryPressure.Clear();
            GC.Collect();
        }
    }

    /// <summary>
    /// Benchmark: Scalability test with progressive data volumes.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Scalability")]
    public async Task<TimeSpan> MeasureScalability()
    {
        var scenarioKey = $"Files_{FileCount}_Size_{FileSizeKB}KB_Depth_{DirectoryDepth}";
        var config = _directoryConfigs[scenarioKey];

        if (_snapshotService == null)
            throw new InvalidOperationException("Snapshot service not initialized");

        var stopwatch = Stopwatch.StartNew();

        await _snapshotService.CreateSnapshotAsync(
            config.Id,
            $"Scalability Test - {FileCount} files",
            $"Scalability measurement with {FileCount} files");

        stopwatch.Stop();
        return stopwatch.Elapsed;
    }

    /// <summary>
    /// Global cleanup for all benchmarks.
    /// </summary>
    [GlobalCleanup]
    public void GlobalCleanup()
    {
        foreach (var testDir in _testDirectories.Values)
        {
            TestDataGenerator.CleanupTestDirectory(testDir);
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

        _logger?.LogInformation("Large data volume benchmarks cleanup completed");
    }

    private static async Task<string> CalculateDirectoryChecksumAsync(string directoryPath)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            var relativePath = Path.GetRelativePath(directoryPath, file);
            var pathBytes = System.Text.Encoding.UTF8.GetBytes(relativePath);
            sha256.TransformBlock(pathBytes, 0, pathBytes.Length, null, 0);

            await using var fileStream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
            var buffer = new byte[81920];
            int bytesRead;

            while ((bytesRead = await fileStream.ReadAsync(buffer)) > 0)
            {
                if (bytesRead == buffer.Length)
                {
                    sha256.TransformBlock(buffer, 0, bytesRead, null, 0);
                }
                else
                {
                    sha256.TransformFinalBlock(buffer, 0, bytesRead);
                    break;
                }
            }
        }

        if (sha256.Hash == null)
        {
            sha256.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        }

        return Convert.ToHexString(sha256.Hash ?? Array.Empty<byte>());
    }
}