using Bogus;

namespace DirectorySnapshot.Performance.Tests.Infrastructure;

/// <summary>
/// Generates test data for performance testing scenarios.
/// </summary>
public static class TestDataGenerator
{
    private static readonly Random Random = new(42); // Fixed seed for reproducible tests

    /// <summary>
    /// Creates a temporary directory structure with specified characteristics.
    /// </summary>
    /// <param name="rootPath">The root path where to create the test directory.</param>
    /// <param name="fileCount">Number of files to create.</param>
    /// <param name="directoryDepth">Maximum depth of directory nesting.</param>
    /// <param name="avgFileSize">Average file size in bytes.</param>
    /// <param name="fileExtensions">File extensions to use.</param>
    /// <returns>Information about the created test directory.</returns>
    public static TestDirectoryInfo CreateTestDirectory(
        string rootPath,
        int fileCount = 1000,
        int directoryDepth = 5,
        long avgFileSize = 10240, // 10KB
        string[]? fileExtensions = null)
    {
        fileExtensions ??= [".txt", ".log", ".json", ".xml", ".csv", ".md"];

        var testDir = Path.Combine(rootPath, $"TestData_{Guid.NewGuid():N}");
        Directory.CreateDirectory(testDir);

        var faker = new Faker();
        var createdFiles = new List<FileInfo>();
        var createdDirectories = new List<DirectoryInfo>();
        var totalSize = 0L;

        // Create directory structure
        var directories = new Queue<(string path, int depth)>();
        directories.Enqueue((testDir, 0));
        createdDirectories.Add(new DirectoryInfo(testDir));

        while (directories.Count > 0)
        {
            var (currentDir, depth) = directories.Dequeue();

            if (depth < directoryDepth)
            {
                var subdirCount = Random.Next(1, Math.Max(2, 6 - depth));
                for (var i = 0; i < subdirCount; i++)
                {
                    var subdirName = faker.System.DirectoryPath().Split(Path.DirectorySeparatorChar).Last();
                    var subdirPath = Path.Combine(currentDir, $"{subdirName}_{i}");
                    Directory.CreateDirectory(subdirPath);
                    directories.Enqueue((subdirPath, depth + 1));
                    createdDirectories.Add(new DirectoryInfo(subdirPath));
                }
            }
        }

        // Distribute files across directories
        var allDirectories = createdDirectories.Select(d => d.FullName).ToArray();
        var filesPerDirectory = Math.Max(1, fileCount / allDirectories.Length);

        foreach (var directory in allDirectories)
        {
            var filesToCreate = directory == testDir ?
                fileCount - (createdFiles.Count) : // Remaining files in root
                Math.Min(filesPerDirectory, fileCount - createdFiles.Count);

            for (var i = 0; i < filesToCreate && createdFiles.Count < fileCount; i++)
            {
                var extension = fileExtensions[Random.Next(fileExtensions.Length)];
                var fileName = $"{faker.System.FileName()}{extension}";
                var filePath = Path.Combine(directory, fileName);

                var fileSize = GenerateFileSize(avgFileSize);
                CreateFileWithSize(filePath, fileSize, extension);

                var fileInfo = new FileInfo(filePath);
                createdFiles.Add(fileInfo);
                totalSize += fileInfo.Length;
            }
        }

        return new TestDirectoryInfo
        {
            RootPath = testDir,
            FileCount = createdFiles.Count,
            DirectoryCount = createdDirectories.Count,
            TotalSize = totalSize,
            MaxDepth = directoryDepth,
            Files = createdFiles,
            Directories = createdDirectories
        };
    }

    /// <summary>
    /// Creates a large file for testing file operation performance.
    /// </summary>
    /// <param name="filePath">The path where to create the file.</param>
    /// <param name="sizeInBytes">Size of the file in bytes.</param>
    /// <param name="content">Content pattern to use.</param>
    public static void CreateLargeFile(string filePath, long sizeInBytes, string content = "Test data content for performance testing.\n")
    {
        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize: 1024 * 1024);
        var buffer = System.Text.Encoding.UTF8.GetBytes(content);
        var written = 0L;

        while (written < sizeInBytes)
        {
            var toWrite = (int)Math.Min(buffer.Length, sizeInBytes - written);
            stream.Write(buffer, 0, toWrite);
            written += toWrite;
        }

        stream.Flush();
    }

    /// <summary>
    /// Creates a complex directory structure for stress testing.
    /// </summary>
    /// <param name="rootPath">Root path for the complex structure.</param>
    /// <param name="scenario">The complexity scenario to create.</param>
    /// <returns>Information about the created structure.</returns>
    public static TestDirectoryInfo CreateComplexStructure(string rootPath, ComplexityScenario scenario)
    {
        return scenario switch
        {
            ComplexityScenario.ManySmallFiles => CreateTestDirectory(
                rootPath, fileCount: 10000, directoryDepth: 3, avgFileSize: 512),

            ComplexityScenario.FewLargeFiles => CreateTestDirectory(
                rootPath, fileCount: 50, directoryDepth: 2, avgFileSize: 50 * 1024 * 1024), // 50MB files

            ComplexityScenario.DeepNesting => CreateTestDirectory(
                rootPath, fileCount: 1000, directoryDepth: 15, avgFileSize: 10240),

            ComplexityScenario.WideStructure => CreateWideStructure(rootPath),

            ComplexityScenario.MixedContent => CreateMixedContentStructure(rootPath),

            _ => throw new ArgumentOutOfRangeException(nameof(scenario))
        };
    }

    /// <summary>
    /// Generates file patterns for testing ignore functionality.
    /// </summary>
    /// <param name="rootPath">Root path where to create the pattern test.</param>
    /// <returns>Information about created structure and suggested ignore patterns.</returns>
    public static (TestDirectoryInfo info, string[] suggestedIgnorePatterns) CreateIgnorePatternTestStructure(string rootPath)
    {
        var testDir = Path.Combine(rootPath, $"IgnorePatternTest_{Guid.NewGuid():N}");
        Directory.CreateDirectory(testDir);

        // Create various file types and patterns that should be ignored
        var ignorePatterns = new List<string>
        {
            "*.tmp",
            "*.log",
            "temp/",
            ".git/",
            "node_modules/",
            "bin/",
            "obj/",
            "*.cache"
        };

        var structures = new Dictionary<string, Action<string>>
        {
            ["temp"] = dir => {
                Directory.CreateDirectory(dir);
                CreateFileWithSize(Path.Combine(dir, "temp1.txt"), 1024, ".txt");
                CreateFileWithSize(Path.Combine(dir, "temp2.txt"), 1024, ".txt");
            },
            [".git"] = dir => {
                Directory.CreateDirectory(dir);
                Directory.CreateDirectory(Path.Combine(dir, "objects"));
                Directory.CreateDirectory(Path.Combine(dir, "refs"));
                CreateFileWithSize(Path.Combine(dir, "config"), 512, "");
                CreateFileWithSize(Path.Combine(dir, "HEAD"), 32, "");
            },
            ["node_modules"] = dir => {
                Directory.CreateDirectory(dir);
                var packageDir = Path.Combine(dir, "some-package");
                Directory.CreateDirectory(packageDir);
                CreateFileWithSize(Path.Combine(packageDir, "package.json"), 256, ".json");
                CreateFileWithSize(Path.Combine(packageDir, "index.js"), 1024, ".js");
            },
            ["bin"] = dir => {
                Directory.CreateDirectory(dir);
                CreateFileWithSize(Path.Combine(dir, "app.exe"), 2048, ".exe");
                CreateFileWithSize(Path.Combine(dir, "library.dll"), 1024, ".dll");
            },
            ["obj"] = dir => {
                Directory.CreateDirectory(dir);
                CreateFileWithSize(Path.Combine(dir, "project.cache"), 512, ".cache");
                CreateFileWithSize(Path.Combine(dir, "build.tmp"), 256, ".tmp");
            }
        };

        var createdFiles = new List<FileInfo>();
        var createdDirectories = new List<DirectoryInfo> { new(testDir) };
        var totalSize = 0L;

        // Create the ignore pattern structures
        foreach (var (name, createAction) in structures)
        {
            var dirPath = Path.Combine(testDir, name);
            createAction(dirPath);

            if (Directory.Exists(dirPath))
            {
                createdDirectories.Add(new DirectoryInfo(dirPath));
                AddFilesFromDirectory(dirPath, createdFiles, ref totalSize);
            }
        }

        // Create some files that match ignore patterns
        var filesToIgnore = new[]
        {
            "cache.tmp",
            "debug.log",
            "application.cache",
            "temp.tmp"
        };

        foreach (var fileName in filesToIgnore)
        {
            var filePath = Path.Combine(testDir, fileName);
            CreateFileWithSize(filePath, 512, Path.GetExtension(fileName));
            var fileInfo = new FileInfo(filePath);
            createdFiles.Add(fileInfo);
            totalSize += fileInfo.Length;
        }

        // Create some normal files that should NOT be ignored
        var normalFiles = new[]
        {
            "readme.md",
            "config.json",
            "data.xml",
            "script.ps1"
        };

        foreach (var fileName in normalFiles)
        {
            var filePath = Path.Combine(testDir, fileName);
            CreateFileWithSize(filePath, 1024, Path.GetExtension(fileName));
            var fileInfo = new FileInfo(filePath);
            createdFiles.Add(fileInfo);
            totalSize += fileInfo.Length;
        }

        var testDirInfo = new TestDirectoryInfo
        {
            RootPath = testDir,
            FileCount = createdFiles.Count,
            DirectoryCount = createdDirectories.Count,
            TotalSize = totalSize,
            MaxDepth = 3,
            Files = createdFiles,
            Directories = createdDirectories
        };

        return (testDirInfo, ignorePatterns.ToArray());
    }

    private static void AddFilesFromDirectory(string directoryPath, List<FileInfo> fileList, ref long totalSize)
    {
        var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories);
        foreach (var file in files)
        {
            var fileInfo = new FileInfo(file);
            fileList.Add(fileInfo);
            totalSize += fileInfo.Length;
        }
    }

    private static TestDirectoryInfo CreateWideStructure(string rootPath)
    {
        var testDir = Path.Combine(rootPath, $"WideStructure_{Guid.NewGuid():N}");
        Directory.CreateDirectory(testDir);

        var createdFiles = new List<FileInfo>();
        var createdDirectories = new List<DirectoryInfo> { new(testDir) };
        var totalSize = 0L;

        // Create 100 subdirectories at the root level
        for (var i = 0; i < 100; i++)
        {
            var subdirPath = Path.Combine(testDir, $"Directory_{i:D3}");
            Directory.CreateDirectory(subdirPath);
            createdDirectories.Add(new DirectoryInfo(subdirPath));

            // Add 10 files to each subdirectory
            for (var j = 0; j < 10; j++)
            {
                var filePath = Path.Combine(subdirPath, $"file_{j:D2}.txt");
                CreateFileWithSize(filePath, 1024, ".txt");
                var fileInfo = new FileInfo(filePath);
                createdFiles.Add(fileInfo);
                totalSize += fileInfo.Length;
            }
        }

        return new TestDirectoryInfo
        {
            RootPath = testDir,
            FileCount = createdFiles.Count,
            DirectoryCount = createdDirectories.Count,
            TotalSize = totalSize,
            MaxDepth = 2,
            Files = createdFiles,
            Directories = createdDirectories
        };
    }

    private static TestDirectoryInfo CreateMixedContentStructure(string rootPath)
    {
        var testDir = Path.Combine(rootPath, $"MixedContent_{Guid.NewGuid():N}");
        Directory.CreateDirectory(testDir);

        var createdFiles = new List<FileInfo>();
        var createdDirectories = new List<DirectoryInfo> { new(testDir) };
        var totalSize = 0L;

        // Mix of different file sizes and types
        var fileSizes = new[] { 100, 1024, 10240, 102400, 1048576, 10485760 }; // 100B to 10MB
        var extensions = new[] { ".txt", ".json", ".xml", ".log", ".csv", ".bin", ".dat" };

        for (var i = 0; i < 500; i++)
        {
            var size = fileSizes[Random.Next(fileSizes.Length)];
            var extension = extensions[Random.Next(extensions.Length)];
            var filePath = Path.Combine(testDir, $"mixed_file_{i:D4}{extension}");

            CreateFileWithSize(filePath, size, extension);
            var fileInfo = new FileInfo(filePath);
            createdFiles.Add(fileInfo);
            totalSize += fileInfo.Length;

            // Create subdirectories occasionally
            if (i % 50 == 0 && i > 0)
            {
                var subdirPath = Path.Combine(testDir, $"subdir_{i / 50}");
                Directory.CreateDirectory(subdirPath);
                createdDirectories.Add(new DirectoryInfo(subdirPath));

                // Add a few files to subdirectory
                for (var j = 0; j < 5; j++)
                {
                    var subFilePath = Path.Combine(subdirPath, $"sub_file_{j}{extension}");
                    CreateFileWithSize(subFilePath, size, extension);
                    var subFileInfo = new FileInfo(subFilePath);
                    createdFiles.Add(subFileInfo);
                    totalSize += subFileInfo.Length;
                }
            }
        }

        return new TestDirectoryInfo
        {
            RootPath = testDir,
            FileCount = createdFiles.Count,
            DirectoryCount = createdDirectories.Count,
            TotalSize = totalSize,
            MaxDepth = 2,
            Files = createdFiles,
            Directories = createdDirectories
        };
    }

    private static long GenerateFileSize(long averageSize)
    {
        // Generate file size with some variation (50% to 150% of average)
        var variation = 0.5 + (Random.NextDouble() * 1.0); // 0.5 to 1.5
        return (long)(averageSize * variation);
    }

    private static void CreateFileWithSize(string filePath, long sizeInBytes, string extension)
    {
        var content = extension switch
        {
            ".json" => """{"test": "data", "number": 42, "nested": {"key": "value"}}""",
            ".xml" => """<?xml version="1.0"?><root><item>test data</item></root>""",
            ".csv" => "Column1,Column2,Column3\nValue1,Value2,Value3\n",
            ".log" => $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] INFO: Test log entry\n",
            ".md" => "# Test Document\nThis is test content for markdown file.\n",
            _ => "Test file content for performance testing.\n"
        };

        using var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);
        var contentBytes = System.Text.Encoding.UTF8.GetBytes(content);
        var written = 0L;

        while (written < sizeInBytes)
        {
            var toWrite = (int)Math.Min(contentBytes.Length, sizeInBytes - written);
            stream.Write(contentBytes, 0, toWrite);
            written += toWrite;
        }
    }

    /// <summary>
    /// Cleans up test directories and files.
    /// </summary>
    /// <param name="testDirectoryInfo">Information about the test directory to clean up.</param>
    public static void CleanupTestDirectory(TestDirectoryInfo testDirectoryInfo)
    {
        try
        {
            if (Directory.Exists(testDirectoryInfo.RootPath))
            {
                Directory.Delete(testDirectoryInfo.RootPath, recursive: true);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to cleanup test directory {testDirectoryInfo.RootPath}: {ex.Message}");
        }
    }
}

/// <summary>
/// Information about a test directory structure.
/// </summary>
public class TestDirectoryInfo
{
    /// <summary>
    /// Gets or sets the root path of the test directory.
    /// </summary>
    public required string RootPath { get; set; }

    /// <summary>
    /// Gets or sets the number of files created.
    /// </summary>
    public int FileCount { get; set; }

    /// <summary>
    /// Gets or sets the number of directories created.
    /// </summary>
    public int DirectoryCount { get; set; }

    /// <summary>
    /// Gets or sets the total size of all files in bytes.
    /// </summary>
    public long TotalSize { get; set; }

    /// <summary>
    /// Gets or sets the maximum depth of directory nesting.
    /// </summary>
    public int MaxDepth { get; set; }

    /// <summary>
    /// Gets or sets the list of created files.
    /// </summary>
    public List<FileInfo> Files { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of created directories.
    /// </summary>
    public List<DirectoryInfo> Directories { get; set; } = new();
}

/// <summary>
/// Defines different complexity scenarios for test data generation.
/// </summary>
public enum ComplexityScenario
{
    /// <summary>
    /// Many small files (thousands of files, each under 1KB).
    /// </summary>
    ManySmallFiles,

    /// <summary>
    /// Few large files (dozens of files, each multiple MB).
    /// </summary>
    FewLargeFiles,

    /// <summary>
    /// Deep directory nesting (many levels of subdirectories).
    /// </summary>
    DeepNesting,

    /// <summary>
    /// Wide directory structure (many directories at the same level).
    /// </summary>
    WideStructure,

    /// <summary>
    /// Mixed content (variety of file sizes and types).
    /// </summary>
    MixedContent
}