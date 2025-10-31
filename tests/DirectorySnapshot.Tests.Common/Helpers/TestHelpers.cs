using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace DirectorySnapshot.Tests.Common.Helpers;

/// <summary>
/// Common test helper utilities
/// </summary>
public static class TestHelpers
{
    /// <summary>
    /// Creates a temporary directory for tests
    /// </summary>
    /// <param name="testName">Optional test name for directory identification</param>
    /// <returns>Path to the created temporary directory</returns>
    public static string CreateTempDirectory(string? testName = null)
    {
        var basePath = Path.Combine(Path.GetTempPath(), "DirectorySnapshotTests");
        var uniqueName = testName != null ? $"{testName}_{Guid.NewGuid():N}" : Guid.NewGuid().ToString("N");
        var tempDir = Path.Combine(basePath, uniqueName);

        Directory.CreateDirectory(tempDir);
        return tempDir;
    }

    /// <summary>
    /// Creates a test file with specified content
    /// </summary>
    /// <param name="directory">Directory to create the file in</param>
    /// <param name="fileName">Name of the file</param>
    /// <param name="content">Content of the file</param>
    /// <returns>Full path to the created file</returns>
    public static string CreateTestFile(string directory, string fileName, string content = "Test content")
    {
        Directory.CreateDirectory(directory);
        var filePath = Path.Combine(directory, fileName);
        File.WriteAllText(filePath, content);
        return filePath;
    }

    /// <summary>
    /// Creates multiple test files in a directory
    /// </summary>
    /// <param name="directory">Directory to create files in</param>
    /// <param name="fileNames">Names of files to create</param>
    /// <param name="contentPrefix">Prefix for file content</param>
    /// <returns>List of created file paths</returns>
    public static List<string> CreateTestFiles(string directory, IEnumerable<string> fileNames, string contentPrefix = "Content of ")
    {
        Directory.CreateDirectory(directory);
        var createdFiles = new List<string>();

        foreach (var fileName in fileNames)
        {
            var content = $"{contentPrefix}{fileName}";
            var filePath = CreateTestFile(directory, fileName, content);
            createdFiles.Add(filePath);
        }

        return createdFiles;
    }

    /// <summary>
    /// Creates a test directory structure with files and subdirectories
    /// </summary>
    /// <param name="rootDirectory">Root directory path</param>
    /// <param name="structure">Dictionary where keys are relative paths and values are content (null for directories)</param>
    /// <returns>Root directory path</returns>
    public static string CreateTestDirectoryStructure(string rootDirectory, Dictionary<string, string?> structure)
    {
        Directory.CreateDirectory(rootDirectory);

        foreach (var (relativePath, content) in structure)
        {
            var fullPath = Path.Combine(rootDirectory, relativePath);
            var directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            if (content != null)
            {
                // It's a file
                File.WriteAllText(fullPath, content);
            }
            else
            {
                // It's a directory
                Directory.CreateDirectory(fullPath);
            }
        }

        return rootDirectory;
    }

    /// <summary>
    /// Creates a standard test directory structure with common files and folders
    /// </summary>
    /// <param name="rootDirectory">Root directory path</param>
    /// <returns>Root directory path</returns>
    public static string CreateStandardTestStructure(string rootDirectory)
    {
        var structure = new Dictionary<string, string?>
        {
            // Root files
            { "readme.txt", "This is a readme file" },
            { "config.json", """{"setting1": "value1", "setting2": "value2"}""" },
            { "data.csv", "Name,Age,City\nJohn,30,New York\nJane,25,London" },

            // Documents folder
            { "Documents", null },
            { "Documents/document1.docx", "Document 1 content" },
            { "Documents/document2.pdf", "PDF content simulation" },
            { "Documents/notes.txt", "Some important notes" },

            // Images folder
            { "Images", null },
            { "Images/photo1.jpg", "JPEG image data simulation" },
            { "Images/photo2.png", "PNG image data simulation" },
            { "Images/Thumbnails", null },
            { "Images/Thumbnails/thumb1.jpg", "Thumbnail 1 data" },

            // Source folder
            { "Source", null },
            { "Source/main.cs", "public class Program { public static void Main() { } }" },
            { "Source/helper.cs", "public static class Helper { }" },
            { "Source/Tests", null },
            { "Source/Tests/test1.cs", "[Test] public void Test1() { }" },

            // Temporary files (for ignore pattern testing)
            { "temp.tmp", "Temporary file" },
            { "debug.log", "Debug log content" },
            { ".hidden", "Hidden file content" }
        };

        return CreateTestDirectoryStructure(rootDirectory, structure);
    }

    /// <summary>
    /// Safely deletes a directory and all its contents
    /// </summary>
    /// <param name="directory">Directory to delete</param>
    /// <param name="retryCount">Number of retry attempts</param>
    /// <returns>True if deleted successfully, false otherwise</returns>
    public static bool SafeDeleteDirectory(string directory, int retryCount = 3)
    {
        if (!Directory.Exists(directory))
            return true;

        for (int i = 0; i < retryCount; i++)
        {
            try
            {
                // First, make all files writable
                MakeDirectoryWritable(directory);

                Directory.Delete(directory, true);
                return true;
            }
            catch (Exception)
            {
                if (i == retryCount - 1)
                    return false;

                // Wait a bit before retrying
                Task.Delay(100).Wait();
            }
        }

        return false;
    }

    /// <summary>
    /// Makes all files in a directory writable (removes read-only attributes)
    /// </summary>
    /// <param name="directory">Directory to process</param>
    public static void MakeDirectoryWritable(string directory)
    {
        if (!Directory.Exists(directory))
            return;

        try
        {
            var files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
            foreach (var file in files)
            {
                try
                {
                    var attributes = File.GetAttributes(file);
                    if ((attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly)
                    {
                        File.SetAttributes(file, attributes & ~FileAttributes.ReadOnly);
                    }
                }
                catch
                {
                    // Ignore individual file errors
                }
            }
        }
        catch
        {
            // Ignore directory processing errors
        }
    }

    /// <summary>
    /// Calculates the total size of a directory
    /// </summary>
    /// <param name="directory">Directory to calculate size for</param>
    /// <returns>Total size in bytes</returns>
    public static long CalculateDirectorySize(string directory)
    {
        if (!Directory.Exists(directory))
            return 0;

        try
        {
            var files = Directory.GetFiles(directory, "*", SearchOption.AllDirectories);
            return files.Sum(file => new FileInfo(file).Length);
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Counts the number of files in a directory
    /// </summary>
    /// <param name="directory">Directory to count files in</param>
    /// <param name="includeSubdirectories">Whether to include subdirectories</param>
    /// <returns>Number of files</returns>
    public static int CountFiles(string directory, bool includeSubdirectories = true)
    {
        if (!Directory.Exists(directory))
            return 0;

        try
        {
            var searchOption = includeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            return Directory.GetFiles(directory, "*", searchOption).Length;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Counts the number of directories in a directory
    /// </summary>
    /// <param name="directory">Directory to count subdirectories in</param>
    /// <param name="includeSubdirectories">Whether to include nested subdirectories</param>
    /// <returns>Number of directories</returns>
    public static int CountDirectories(string directory, bool includeSubdirectories = true)
    {
        if (!Directory.Exists(directory))
            return 0;

        try
        {
            var searchOption = includeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
            return Directory.GetDirectories(directory, "*", searchOption).Length;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Compares two directories for equality (same files and content)
    /// </summary>
    /// <param name="directory1">First directory</param>
    /// <param name="directory2">Second directory</param>
    /// <returns>True if directories have same content</returns>
    public static bool DirectoriesAreEqual(string directory1, string directory2)
    {
        if (!Directory.Exists(directory1) || !Directory.Exists(directory2))
            return false;

        try
        {
            var files1 = Directory.GetFiles(directory1, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(directory1, f))
                .OrderBy(f => f)
                .ToList();

            var files2 = Directory.GetFiles(directory2, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(directory2, f))
                .OrderBy(f => f)
                .ToList();

            if (!files1.SequenceEqual(files2))
                return false;

            // Compare file contents
            foreach (var relativeFile in files1)
            {
                var file1 = Path.Combine(directory1, relativeFile);
                var file2 = Path.Combine(directory2, relativeFile);

                if (!FilesAreEqual(file1, file2))
                    return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Compares two files for equality
    /// </summary>
    /// <param name="file1">First file</param>
    /// <param name="file2">Second file</param>
    /// <returns>True if files have same content</returns>
    public static bool FilesAreEqual(string file1, string file2)
    {
        if (!File.Exists(file1) || !File.Exists(file2))
            return false;

        try
        {
            var info1 = new FileInfo(file1);
            var info2 = new FileInfo(file2);

            if (info1.Length != info2.Length)
                return false;

            var content1 = File.ReadAllBytes(file1);
            var content2 = File.ReadAllBytes(file2);

            return content1.SequenceEqual(content2);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Waits for a file to be created with timeout
    /// </summary>
    /// <param name="filePath">File path to wait for</param>
    /// <param name="timeoutMs">Timeout in milliseconds</param>
    /// <returns>True if file was created within timeout</returns>
    public static async Task<bool> WaitForFileAsync(string filePath, int timeoutMs = 5000)
    {
        var endTime = DateTime.UtcNow.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow < endTime)
        {
            if (File.Exists(filePath))
                return true;

            await Task.Delay(50);
        }

        return false;
    }

    /// <summary>
    /// Waits for a directory to be created with timeout
    /// </summary>
    /// <param name="directoryPath">Directory path to wait for</param>
    /// <param name="timeoutMs">Timeout in milliseconds</param>
    /// <returns>True if directory was created within timeout</returns>
    public static async Task<bool> WaitForDirectoryAsync(string directoryPath, int timeoutMs = 5000)
    {
        var endTime = DateTime.UtcNow.AddMilliseconds(timeoutMs);

        while (DateTime.UtcNow < endTime)
        {
            if (Directory.Exists(directoryPath))
                return true;

            await Task.Delay(50);
        }

        return false;
    }

    /// <summary>
    /// Creates a temporary file with random content
    /// </summary>
    /// <param name="directory">Directory to create file in</param>
    /// <param name="sizeBytes">Size of file in bytes</param>
    /// <param name="fileName">Optional file name</param>
    /// <returns>Path to created file</returns>
    public static string CreateRandomFile(string directory, int sizeBytes, string? fileName = null)
    {
        Directory.CreateDirectory(directory);
        fileName ??= $"random_{Guid.NewGuid():N}.dat";
        var filePath = Path.Combine(directory, fileName);

        var random = new Random();
        var buffer = new byte[Math.Min(sizeBytes, 8192)];

        using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write);
        var remaining = sizeBytes;

        while (remaining > 0)
        {
            var bytesToWrite = Math.Min(remaining, buffer.Length);
            random.NextBytes(buffer);
            fileStream.Write(buffer, 0, bytesToWrite);
            remaining -= bytesToWrite;
        }

        return filePath;
    }

    /// <summary>
    /// Gets a unique test name based on calling method
    /// </summary>
    /// <param name="prefix">Optional prefix</param>
    /// <returns>Unique test name</returns>
    public static string GetUniqueTestName(string prefix = "Test")
    {
        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
        var guid = Guid.NewGuid().ToString("N")[..8];
        return $"{prefix}_{timestamp}_{guid}";
    }
}