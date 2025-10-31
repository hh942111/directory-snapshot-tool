using BenchmarkDotNet.Attributes;
using DirectorySnapshot.Performance.Tests.Infrastructure;

namespace DirectorySnapshot.Performance.Tests.Benchmarks;

/// <summary>
/// Benchmarks for file operation performance including copy, restore, and checksum calculations.
/// </summary>
[Config(typeof(PerformanceTestConfiguration))]
[MemoryDiagnoser]
[ThreadingDiagnoser]
[SimpleJob(BenchmarkDotNet.Jobs.RuntimeMoniker.Net80)]
public class FileOperationBenchmarks
{
    private IFileOperationsService? _fileOperationsService;
    private string? _tempDirectory;
    private string? _sourceDirectory;
    private string? _targetDirectory;
    private TestDirectoryInfo? _testData;
    private ILogger? _logger;

    /// <summary>
    /// Gets or sets the file size in KB for file operation tests.
    /// </summary>
    [Params(1, 10, 100, 1000, 10000)] // 1KB to 10MB
    public int FileSizeKB { get; set; }

    /// <summary>
    /// Gets or sets the number of files for bulk operations.
    /// </summary>
    [Params(10, 100, 1000)]
    public int FileCount { get; set; }

    /// <summary>
    /// Gets or sets the buffer size for file operations.
    /// </summary>
    [Params(4096, 8192, 16384, 32768, 65536, 131072)] // 4KB to 128KB
    public int BufferSize { get; set; }

    /// <summary>
    /// Global setup for all benchmarks.
    /// </summary>
    [GlobalSetup]
    public void GlobalSetup()
    {
        _logger = new LoggerFactory().CreateLogger<FileOperationBenchmarks>();
        _fileOperationsService = new FileOperationsService(_logger);

        _tempDirectory = Path.Combine(Path.GetTempPath(), $"FileOpBenchmarks_{Guid.NewGuid():N}");
        _sourceDirectory = Path.Combine(_tempDirectory, "Source");
        _targetDirectory = Path.Combine(_tempDirectory, "Target");

        Directory.CreateDirectory(_tempDirectory);
        Directory.CreateDirectory(_sourceDirectory);
        Directory.CreateDirectory(_targetDirectory);
    }

    /// <summary>
    /// Setup for iteration-specific parameters.
    /// </summary>
    [IterationSetup]
    public void IterationSetup()
    {
        // Clean up previous iteration
        if (Directory.Exists(_targetDirectory))
        {
            Directory.Delete(_targetDirectory, recursive: true);
        }
        Directory.CreateDirectory(_targetDirectory);

        // Create test data with current parameters
        _testData = TestDataGenerator.CreateTestDirectory(
            _sourceDirectory,
            fileCount: FileCount,
            directoryDepth: 3,
            avgFileSize: FileSizeKB * 1024);
    }

    /// <summary>
    /// Benchmark: Single file copy operation.
    /// </summary>
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("SingleFile")]
    public async Task CopyFile_Single()
    {
        if (_testData?.Files.Count == 0)
            throw new InvalidOperationException("No test files available");

        var sourceFile = _testData.Files[0].FullName;
        var targetFile = Path.Combine(_targetDirectory!, Path.GetFileName(sourceFile));

        await CopyFileAsync(sourceFile, targetFile, BufferSize);
    }

    /// <summary>
    /// Benchmark: Bulk file copy operation.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("BulkOperations")]
    public async Task CopyFiles_Bulk()
    {
        if (_testData?.Files == null)
            throw new InvalidOperationException("No test files available");

        var tasks = _testData.Files.Select(async file =>
        {
            var targetFile = Path.Combine(_targetDirectory!, Path.GetRelativePath(_sourceDirectory!, file.FullName));
            var targetDir = Path.GetDirectoryName(targetFile);
            if (!string.IsNullOrEmpty(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }
            await CopyFileAsync(file.FullName, targetFile, BufferSize);
        });

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Benchmark: Parallel file copy operation.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Concurrency")]
    public async Task CopyFiles_Parallel()
    {
        if (_testData?.Files == null)
            throw new InvalidOperationException("No test files available");

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = Environment.ProcessorCount
        };

        await Parallel.ForEachAsync(_testData.Files, parallelOptions, async (file, ct) =>
        {
            var targetFile = Path.Combine(_targetDirectory!, Path.GetRelativePath(_sourceDirectory!, file.FullName));
            var targetDir = Path.GetDirectoryName(targetFile);
            if (!string.IsNullOrEmpty(targetDir))
            {
                Directory.CreateDirectory(targetDir);
            }
            await CopyFileAsync(file.FullName, targetFile, BufferSize);
        });
    }

    /// <summary>
    /// Benchmark: File checksum calculation (SHA-256).
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Checksum")]
    public async Task<string> CalculateChecksum_SHA256()
    {
        if (_testData?.Files.Count == 0)
            throw new InvalidOperationException("No test files available");

        var sourceFile = _testData.Files[0].FullName;
        return await CalculateFileChecksumAsync(sourceFile);
    }

    /// <summary>
    /// Benchmark: Directory tree checksum calculation.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Checksum")]
    public async Task<string> CalculateDirectoryChecksum()
    {
        if (_sourceDirectory == null)
            throw new InvalidOperationException("Source directory not initialized");

        return await CalculateDirectoryChecksumAsync(_sourceDirectory);
    }

    /// <summary>
    /// Benchmark: File validation (exists, size, timestamp).
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Validation")]
    public async Task ValidateFiles()
    {
        if (_testData?.Files == null)
            throw new InvalidOperationException("No test files available");

        var tasks = _testData.Files.Select(async file =>
        {
            await Task.Yield(); // Make it async

            // Validate file exists
            if (!File.Exists(file.FullName))
                throw new FileNotFoundException($"File not found: {file.FullName}");

            // Validate file size
            var info = new FileInfo(file.FullName);
            if (info.Length != file.Length)
                throw new InvalidDataException($"File size mismatch: {file.FullName}");

            // Validate file is readable
            using var stream = File.OpenRead(file.FullName);
            var buffer = new byte[1024];
            await stream.ReadAsync(buffer, CancellationToken.None);
        });

        await Task.WhenAll(tasks);
    }

    /// <summary>
    /// Benchmark: Large file streaming copy.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Streaming")]
    public async Task CopyFile_LargeStreaming()
    {
        // Create a large file for streaming test
        var largeFile = Path.Combine(_sourceDirectory!, "large_file.bin");
        var targetFile = Path.Combine(_targetDirectory!, "large_file_copy.bin");

        TestDataGenerator.CreateLargeFile(largeFile, FileSizeKB * 1024L);

        await CopyFileAsync(largeFile, targetFile, BufferSize);
    }

    /// <summary>
    /// Benchmark: File compression during copy.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Compression")]
    public async Task CopyFile_WithCompression()
    {
        if (_testData?.Files.Count == 0)
            throw new InvalidOperationException("No test files available");

        var sourceFile = _testData.Files[0].FullName;
        var targetFile = Path.Combine(_targetDirectory!, Path.GetFileName(sourceFile) + ".gz");

        await CopyFileWithCompressionAsync(sourceFile, targetFile);
    }

    /// <summary>
    /// Benchmark: File copy with progress reporting.
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Progress")]
    public async Task CopyFile_WithProgress()
    {
        if (_testData?.Files.Count == 0)
            throw new InvalidOperationException("No test files available");

        var sourceFile = _testData.Files[0].FullName;
        var targetFile = Path.Combine(_targetDirectory!, Path.GetFileName(sourceFile));

        var progress = new Progress<FileOperationProgress>(p =>
        {
            // Simulate progress handling overhead
            _ = p.BytesProcessed;
            _ = p.TotalBytes;
            _ = p.PercentComplete;
        });

        await CopyFileWithProgressAsync(sourceFile, targetFile, BufferSize, progress);
    }

    /// <summary>
    /// Benchmark: Directory synchronization (differential copy).
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Synchronization")]
    public async Task SynchronizeDirectories()
    {
        if (_sourceDirectory == null || _targetDirectory == null)
            throw new InvalidOperationException("Directories not initialized");

        // First, copy all files
        await CopyDirectoryAsync(_sourceDirectory, _targetDirectory);

        // Modify some source files
        if (_testData?.Files != null && _testData.Files.Count > 0)
        {
            var fileToModify = _testData.Files[0].FullName;
            await File.AppendAllTextAsync(fileToModify, "Modified content");
        }

        // Now synchronize (differential copy)
        await SynchronizeDirectoriesAsync(_sourceDirectory, _targetDirectory);
    }

    /// <summary>
    /// Global cleanup for all benchmarks.
    /// </summary>
    [GlobalCleanup]
    public void GlobalCleanup()
    {
        if (_testData != null)
        {
            TestDataGenerator.CleanupTestDirectory(_testData);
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

        if (_fileOperationsService is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    private static async Task CopyFileAsync(string sourceFile, string targetFile, int bufferSize)
    {
        await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, useAsync: true);
        await using var targetStream = new FileStream(targetFile, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true);

        await sourceStream.CopyToAsync(targetStream);
    }

    private static async Task<string> CalculateFileChecksumAsync(string filePath)
    {
        using var sha256 = System.Security.Cryptography.SHA256.Create();
        await using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);

        var hashBytes = await sha256.ComputeHashAsync(stream);
        return Convert.ToHexString(hashBytes);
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

    private static async Task CopyFileWithCompressionAsync(string sourceFile, string targetFile)
    {
        await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read);
        await using var targetStream = new FileStream(targetFile, FileMode.Create, FileAccess.Write, FileShare.None);
        await using var compressionStream = new System.IO.Compression.GZipStream(targetStream, System.IO.Compression.CompressionMode.Compress);

        await sourceStream.CopyToAsync(compressionStream);
    }

    private static async Task CopyFileWithProgressAsync(string sourceFile, string targetFile, int bufferSize, IProgress<FileOperationProgress> progress)
    {
        var sourceInfo = new FileInfo(sourceFile);
        var totalBytes = sourceInfo.Length;
        var bytesProcessed = 0L;

        await using var sourceStream = new FileStream(sourceFile, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, useAsync: true);
        await using var targetStream = new FileStream(targetFile, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true);

        var buffer = new byte[bufferSize];
        int bytesRead;

        while ((bytesRead = await sourceStream.ReadAsync(buffer)) > 0)
        {
            await targetStream.WriteAsync(buffer.AsMemory(0, bytesRead));
            bytesProcessed += bytesRead;

            progress.Report(new FileOperationProgress
            {
                BytesProcessed = bytesProcessed,
                TotalBytes = totalBytes,
                PercentComplete = (double)bytesProcessed / totalBytes * 100
            });
        }
    }

    private static async Task CopyDirectoryAsync(string sourceDir, string targetDir)
    {
        Directory.CreateDirectory(targetDir);

        var files = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories);

        await Parallel.ForEachAsync(files, async (sourceFile, ct) =>
        {
            var relativePath = Path.GetRelativePath(sourceDir, sourceFile);
            var targetFile = Path.Combine(targetDir, relativePath);
            var targetFileDir = Path.GetDirectoryName(targetFile);

            if (!string.IsNullOrEmpty(targetFileDir))
            {
                Directory.CreateDirectory(targetFileDir);
            }

            await CopyFileAsync(sourceFile, targetFile, 81920);
        });
    }

    private static async Task SynchronizeDirectoriesAsync(string sourceDir, string targetDir)
    {
        var sourceFiles = Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(sourceDir, f), f => new FileInfo(f));

        var targetFiles = Directory.GetFiles(targetDir, "*", SearchOption.AllDirectories)
            .ToDictionary(f => Path.GetRelativePath(targetDir, f), f => new FileInfo(f));

        var tasks = new List<Task>();

        foreach (var (relativePath, sourceFileInfo) in sourceFiles)
        {
            if (targetFiles.TryGetValue(relativePath, out var targetFileInfo))
            {
                // File exists in both locations, check if source is newer
                if (sourceFileInfo.LastWriteTime > targetFileInfo.LastWriteTime ||
                    sourceFileInfo.Length != targetFileInfo.Length)
                {
                    var task = CopyFileAsync(sourceFileInfo.FullName, targetFileInfo.FullName, 81920);
                    tasks.Add(task);
                }
            }
            else
            {
                // File only exists in source, copy it
                var targetFile = Path.Combine(targetDir, relativePath);
                var targetFileDir = Path.GetDirectoryName(targetFile);

                if (!string.IsNullOrEmpty(targetFileDir))
                {
                    Directory.CreateDirectory(targetFileDir);
                }

                var task = CopyFileAsync(sourceFileInfo.FullName, targetFile, 81920);
                tasks.Add(task);
            }
        }

        await Task.WhenAll(tasks);
    }
}