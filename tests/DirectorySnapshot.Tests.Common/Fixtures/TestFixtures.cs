using System;
using System.IO;
using DirectorySnapshot.Tests.Common.Helpers;
using Xunit;

namespace DirectorySnapshot.Tests.Common.Fixtures;

/// <summary>
/// Test fixture for managing temporary directories across test lifecycle
/// </summary>
public class TempDirectoryFixture : IDisposable
{
    private readonly string _tempDirectory;
    private bool _disposed = false;

    public TempDirectoryFixture()
    {
        _tempDirectory = TestHelpers.CreateTempDirectory("TempDirectoryFixture");
    }

    /// <summary>
    /// Gets the temporary directory path
    /// </summary>
    public string TempDirectory => _tempDirectory;

    /// <summary>
    /// Creates a subdirectory within the temp directory
    /// </summary>
    /// <param name="subdirectoryName">Name of subdirectory</param>
    /// <returns>Path to created subdirectory</returns>
    public string CreateSubdirectory(string subdirectoryName)
    {
        var subDir = Path.Combine(_tempDirectory, subdirectoryName);
        Directory.CreateDirectory(subDir);
        return subDir;
    }

    /// <summary>
    /// Creates a test file in the temp directory
    /// </summary>
    /// <param name="fileName">File name</param>
    /// <param name="content">File content</param>
    /// <returns>Path to created file</returns>
    public string CreateTestFile(string fileName, string content = "Test content")
    {
        return TestHelpers.CreateTestFile(_tempDirectory, fileName, content);
    }

    /// <summary>
    /// Creates a test file in a subdirectory
    /// </summary>
    /// <param name="subdirectory">Subdirectory name</param>
    /// <param name="fileName">File name</param>
    /// <param name="content">File content</param>
    /// <returns>Path to created file</returns>
    public string CreateTestFileInSubdirectory(string subdirectory, string fileName, string content = "Test content")
    {
        var subDir = CreateSubdirectory(subdirectory);
        return TestHelpers.CreateTestFile(subDir, fileName, content);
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

/// <summary>
/// Collection fixture for sharing temp directory across multiple test classes
/// </summary>
[CollectionDefinition("TempDirectory")]
public class TempDirectoryCollection : ICollectionFixture<TempDirectoryFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}

/// <summary>
/// Test fixture for setting up a standard file system structure
/// </summary>
public class StandardFileSystemFixture : IDisposable
{
    private readonly string _rootDirectory;
    private bool _disposed = false;

    public StandardFileSystemFixture()
    {
        _rootDirectory = TestHelpers.CreateTempDirectory("StandardFileSystemFixture");
        TestHelpers.CreateStandardTestStructure(_rootDirectory);
    }

    /// <summary>
    /// Gets the root directory with standard structure
    /// </summary>
    public string RootDirectory => _rootDirectory;

    /// <summary>
    /// Gets the Documents subdirectory path
    /// </summary>
    public string DocumentsDirectory => Path.Combine(_rootDirectory, "Documents");

    /// <summary>
    /// Gets the Images subdirectory path
    /// </summary>
    public string ImagesDirectory => Path.Combine(_rootDirectory, "Images");

    /// <summary>
    /// Gets the Source subdirectory path
    /// </summary>
    public string SourceDirectory => Path.Combine(_rootDirectory, "Source");

    /// <summary>
    /// Gets path to a specific file in the standard structure
    /// </summary>
    /// <param name="relativePath">Relative path from root</param>
    /// <returns>Full path to file</returns>
    public string GetFilePath(string relativePath)
    {
        return Path.Combine(_rootDirectory, relativePath);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            TestHelpers.SafeDeleteDirectory(_rootDirectory);
            _disposed = true;
        }
    }
}

/// <summary>
/// Collection fixture for sharing standard file system across multiple test classes
/// </summary>
[CollectionDefinition("StandardFileSystem")]
public class StandardFileSystemCollection : ICollectionFixture<StandardFileSystemFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}

/// <summary>
/// Test fixture for database-like operations (in-memory storage)
/// </summary>
public class InMemoryStorageFixture : IDisposable
{
    private readonly string _tempStorageDirectory;
    private bool _disposed = false;

    public InMemoryStorageFixture()
    {
        _tempStorageDirectory = TestHelpers.CreateTempDirectory("InMemoryStorageFixture");
    }

    /// <summary>
    /// Gets the temporary storage directory
    /// </summary>
    public string StorageDirectory => _tempStorageDirectory;

    /// <summary>
    /// Creates a temporary JSON file for testing storage operations
    /// </summary>
    /// <param name="fileName">JSON file name</param>
    /// <param name="content">JSON content</param>
    /// <returns>Path to created JSON file</returns>
    public string CreateJsonFile(string fileName, string content = "{}")
    {
        return TestHelpers.CreateTestFile(_tempStorageDirectory, fileName, content);
    }

    /// <summary>
    /// Gets path for a storage file
    /// </summary>
    /// <param name="fileName">File name</param>
    /// <returns>Full path</returns>
    public string GetStorageFilePath(string fileName)
    {
        return Path.Combine(_tempStorageDirectory, fileName);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            TestHelpers.SafeDeleteDirectory(_tempStorageDirectory);
            _disposed = true;
        }
    }
}

/// <summary>
/// Collection fixture for sharing in-memory storage across multiple test classes
/// </summary>
[CollectionDefinition("InMemoryStorage")]
public class InMemoryStorageCollection : ICollectionFixture<InMemoryStorageFixture>
{
    // This class has no code, and is never created. Its purpose is simply
    // to be the place to apply [CollectionDefinition] and all the
    // ICollectionFixture<> interfaces.
}

/// <summary>
/// Base test class with common test utilities
/// </summary>
public abstract class BaseTestClass : IDisposable
{
    protected readonly string TestDirectory;
    private bool _disposed = false;

    protected BaseTestClass()
    {
        TestDirectory = TestHelpers.CreateTempDirectory(GetType().Name);
    }

    /// <summary>
    /// Creates a test subdirectory
    /// </summary>
    /// <param name="name">Directory name</param>
    /// <returns>Path to created directory</returns>
    protected string CreateTestSubdirectory(string name)
    {
        var path = Path.Combine(TestDirectory, name);
        Directory.CreateDirectory(path);
        return path;
    }

    /// <summary>
    /// Creates a test file
    /// </summary>
    /// <param name="fileName">File name</param>
    /// <param name="content">File content</param>
    /// <returns>Path to created file</returns>
    protected string CreateTestFile(string fileName, string content = "Test content")
    {
        return TestHelpers.CreateTestFile(TestDirectory, fileName, content);
    }

    /// <summary>
    /// Creates a random file with specified size
    /// </summary>
    /// <param name="fileName">File name</param>
    /// <param name="sizeBytes">File size in bytes</param>
    /// <returns>Path to created file</returns>
    protected string CreateRandomTestFile(string fileName, int sizeBytes)
    {
        return TestHelpers.CreateRandomFile(TestDirectory, sizeBytes, fileName);
    }

    /// <summary>
    /// Gets a unique test name
    /// </summary>
    /// <param name="prefix">Optional prefix</param>
    /// <returns>Unique test name</returns>
    protected string GetUniqueTestName(string prefix = "Test")
    {
        return TestHelpers.GetUniqueTestName($"{GetType().Name}_{prefix}");
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            TestHelpers.SafeDeleteDirectory(TestDirectory);
            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}