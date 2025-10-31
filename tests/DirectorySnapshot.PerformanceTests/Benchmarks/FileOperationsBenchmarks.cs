using System;
using System.IO;
using System.Threading.Tasks;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using DirectorySnapshot.Infrastructure.FileSystem;
using DirectorySnapshot.Tests.Common.Helpers;
using Microsoft.Extensions.Logging;
using Moq;

namespace DirectorySnapshot.PerformanceTests.Benchmarks;

/// <summary>
/// Performance benchmarks for FileOperationsService
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class FileOperationsBenchmarks : IDisposable
{
    private FileOperationsService _service = null!;
    private string _tempDirectory = string.Empty;
    private string _sourceDirectory = string.Empty;
    private string _destinationDirectory = string.Empty;
    private bool _disposed;

    [GlobalSetup]
    public void GlobalSetup()
    {
        var mockLogger = new Mock<ILogger<FileOperationsService>>();
        _service = new FileOperationsService(mockLogger.Object);

        _tempDirectory = TestHelpers.CreateTempDirectory("FileOperationsBenchmarks");
        _sourceDirectory = Path.Combine(_tempDirectory, "source");
        _destinationDirectory = Path.Combine(_tempDirectory, "destination");

        Directory.CreateDirectory(_sourceDirectory);
        Directory.CreateDirectory(_destinationDirectory);
    }

    [GlobalCleanup]
    public void GlobalCleanup()
    {
        Dispose();
    }

    [IterationSetup]
    public void IterationSetup()
    {
        // Clean destination directory for each iteration
        if (Directory.Exists(_destinationDirectory))
        {
            Directory.Delete(_destinationDirectory, true);
        }
        Directory.CreateDirectory(_destinationDirectory);
    }

    [Benchmark]
    [Arguments(10, 1)]
    [Arguments(100, 10)]
    [Arguments(1000, 50)]
    public async Task CopySmallFiles(int fileCount, int subdirectoryCount)
    {
        // Setup
        var testSource = Path.Combine(_sourceDirectory, "small_files");
        CreateTestFileSystem(testSource, fileCount, subdirectoryCount, 1024); // 1KB files

        var testDest = Path.Combine(_destinationDirectory, "small_files");

        // Benchmark
        await _service.CopyDirectoryAsync(testSource, testDest);
    }

    [Benchmark]
    [Arguments(10, 1)]
    [Arguments(50, 5)]
    [Arguments(100, 10)]
    public async Task CopyMediumFiles(int fileCount, int subdirectoryCount)
    {
        // Setup
        var testSource = Path.Combine(_sourceDirectory, "medium_files");
        CreateTestFileSystem(testSource, fileCount, subdirectoryCount, 1024 * 100); // 100KB files

        var testDest = Path.Combine(_destinationDirectory, "medium_files");

        // Benchmark
        await _service.CopyDirectoryAsync(testSource, testDest);
    }

    [Benchmark]
    [Arguments(5, 1)]
    [Arguments(10, 2)]
    [Arguments(20, 5)]
    public async Task CopyLargeFiles(int fileCount, int subdirectoryCount)
    {
        // Setup
        var testSource = Path.Combine(_sourceDirectory, "large_files");
        CreateTestFileSystem(testSource, fileCount, subdirectoryCount, 1024 * 1024); // 1MB files

        var testDest = Path.Combine(_destinationDirectory, "large_files");

        // Benchmark
        await _service.CopyDirectoryAsync(testSource, testDest);
    }

    [Benchmark]
    [Arguments(100)]
    [Arguments(1000)]
    [Arguments(5000)]
    public async Task CalculateDirectorySize(int fileCount)
    {
        // Setup
        var testSource = Path.Combine(_sourceDirectory, "size_calc");
        CreateTestFileSystem(testSource, fileCount, 10, 1024); // 1KB files

        // Benchmark
        await _service.CalculateDirectorySizeAsync(testSource);
    }

    [Benchmark]
    [Arguments("*.tmp")]
    [Arguments("*.log", "*.bak")]
    [Arguments("*.tmp", "*.log", "*.bak", "*.cache")]
    public async Task CopyWithIgnorePatterns(params string[] ignorePatterns)
    {
        // Setup
        var testSource = Path.Combine(_sourceDirectory, "ignore_patterns");
        CreateTestFileSystemWithIgnorableFiles(testSource, 100, 10, ignorePatterns);

        var testDest = Path.Combine(_destinationDirectory, "ignore_patterns");

        // Benchmark
        await _service.CopyDirectoryAsync(testSource, testDest, ignorePatterns: ignorePatterns);
    }

    [Benchmark]
    public async Task FileChecksumCalculation()
    {
        // Setup
        var testFile = Path.Combine(_sourceDirectory, "checksum_test.dat");
        TestHelpers.CreateRandomFile(_sourceDirectory, 1024 * 1024, "checksum_test.dat"); // 1MB file

        // Benchmark
        await _service.GetFileChecksumAsync(testFile);
    }

    [Benchmark]
    [Arguments(10)]
    [Arguments(50)]
    [Arguments(100)]
    public async Task DeleteDirectory(int fileCount)
    {
        // Setup
        var testDir = Path.Combine(_tempDirectory, $"delete_test_{Guid.NewGuid():N}");
        CreateTestFileSystem(testDir, fileCount, 5, 1024);

        // Benchmark
        await _service.DeleteDirectoryAsync(testDir);
    }

    [Benchmark]
    [Arguments(50, 5)]
    [Arguments(100, 10)]
    public async Task BackupDirectory(int fileCount, int subdirectoryCount)
    {
        // Setup
        var testSource = Path.Combine(_sourceDirectory, "backup_test");
        var backupDestination = Path.Combine(_tempDirectory, "backups");

        CreateTestFileSystem(testSource, fileCount, subdirectoryCount, 1024);
        Directory.CreateDirectory(backupDestination);

        // Benchmark
        await _service.BackupDirectoryAsync(testSource, backupDestination);
    }

    private void CreateTestFileSystem(string rootPath, int fileCount, int subdirectoryCount, int fileSizeBytes)
    {
        if (Directory.Exists(rootPath))
        {
            Directory.Delete(rootPath, true);
        }
        Directory.CreateDirectory(rootPath);

        // Create subdirectories
        for (int i = 0; i < subdirectoryCount; i++)
        {
            var subDir = Path.Combine(rootPath, $"subdir_{i:D3}");
            Directory.CreateDirectory(subDir);

            // Create files in each subdirectory
            var filesPerDir = fileCount / subdirectoryCount;
            for (int j = 0; j < filesPerDir; j++)
            {
                var fileName = $"file_{j:D3}.dat";
                TestHelpers.CreateRandomFile(subDir, fileSizeBytes, fileName);
            }
        }

        // Create remaining files in root
        var remainingFiles = fileCount % subdirectoryCount;
        for (int i = 0; i < remainingFiles; i++)
        {
            var fileName = $"root_file_{i:D3}.dat";
            TestHelpers.CreateRandomFile(rootPath, fileSizeBytes, fileName);
        }
    }

    private void CreateTestFileSystemWithIgnorableFiles(string rootPath, int fileCount, int subdirectoryCount, string[] ignorePatterns)
    {
        CreateTestFileSystem(rootPath, fileCount, subdirectoryCount, 1024);

        // Add files that match ignore patterns
        foreach (var pattern in ignorePatterns)
        {
            var extension = pattern.Replace("*", "");
            for (int i = 0; i < 20; i++)
            {
                var fileName = $"ignorable_{i:D2}{extension}";
                TestHelpers.CreateRandomFile(rootPath, 512, fileName);
            }
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            TestHelpers.SafeDeleteDirectory(_tempDirectory);
            _disposed = true;
        }
    }
}