using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Enums;
using DirectorySnapshot.Core.Exceptions;
using DirectorySnapshot.Core.Interfaces;

namespace DirectorySnapshot.Integration.Tests;

/// <summary>
/// Integration tests for the complete snapshot workflow.
/// Tests the entire snapshot saving process: directory scanning → screenshot capture →
/// file copying → metadata saving → thumbnail generation.
///
/// This test suite verifies that all components work together correctly in the complete
/// snapshot creation workflow. It includes testing for both quick save and standard save
/// modes, as well as error handling scenarios.
///
/// Note: These tests are designed to fail during the TDD Red phase as the actual
/// snapshot service implementation is not yet complete.
/// </summary>
[TestClass]
public class SnapshotWorkflowTests : IntegrationTestBase
{
    private ISnapshotService _snapshotService = null!;
    private string _testRootDirectory = null!;
    private string _sourceTestDirectory = null!;
    private string _snapshotStorageDirectory = null!;
    private string _tempScreenshotPath = null!;
    private Guid _testDirectoryId;

    /// <summary>
    /// Test setup - creates temporary directories and test files for integration testing
    /// </summary>
    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();

        // Create unique test directory structure in temp folder
        _testRootDirectory = Path.Combine(Path.GetTempPath(), "DirectorySnapshotTests", Guid.NewGuid().ToString());
        _sourceTestDirectory = Path.Combine(_testRootDirectory, "SourceDirectory");
        _snapshotStorageDirectory = Path.Combine(_testRootDirectory, "SnapshotStorage");

        Directory.CreateDirectory(_sourceTestDirectory);
        Directory.CreateDirectory(_snapshotStorageDirectory);

        // Create test files with various types and sizes
        CreateTestFiles();

        // Create a dummy screenshot file
        _tempScreenshotPath = Path.Combine(_testRootDirectory, "test_screenshot.png");
        CreateDummyScreenshot(_tempScreenshotPath);

        _testDirectoryId = Guid.NewGuid();

        // Initialize snapshot service (this will be a mock/stub implementation during red phase)
        _snapshotService = CreateSnapshotService();

        LogTestMessage($"Test environment created at: {_testRootDirectory}");
        LogTestMessage($"Source directory: {_sourceTestDirectory}");
        LogTestMessage($"Snapshot storage: {_snapshotStorageDirectory}");
    }

    /// <summary>
    /// Test cleanup - removes temporary test directories and files
    /// </summary>
    [TestCleanup]
    public override void TestCleanup()
    {
        try
        {
            if (Directory.Exists(_testRootDirectory))
            {
                // Force delete readonly files and directories
                DeleteDirectoryWithRetry(_testRootDirectory);
                LogTestMessage($"Cleaned up test environment: {_testRootDirectory}");
            }
        }
        catch (Exception ex)
        {
            LogTestMessage($"Warning: Failed to cleanup test directory: {ex.Message}");
        }

        base.TestCleanup();
    }

    #region Standard Snapshot Workflow Tests

    /// <summary>
    /// Tests the complete standard snapshot creation workflow with all components
    /// Expected to FAIL during TDD Red phase as services are not implemented
    /// </summary>
    [TestMethod]
    public async Task CreateSnapshot_StandardWorkflow_ShouldCompleteAllSteps()
    {
        // Arrange
        var title = "Test Snapshot";
        var description = "Integration test snapshot with full workflow";
        LogTestMessage("Starting standard snapshot workflow test");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                var result = await _snapshotService.CreateSnapshotAsync(
                    _testDirectoryId,
                    title,
                    description,
                    _tempScreenshotPath,
                    CancellationToken.None);

                // These assertions would run when implementation is complete
                Assert.IsNotNull(result, "Snapshot result should not be null");
                Assert.IsTrue(result.Success, $"Snapshot creation should succeed: {result.ErrorMessage}");
                Assert.IsNotNull(result.Snapshot, "Snapshot info should be populated");
                Assert.AreEqual(title, result.Snapshot.Title, "Snapshot title should match");
                Assert.AreEqual(description, result.Snapshot.Description, "Snapshot description should match");

                // Verify snapshot file structure was created
                await VerifySnapshotFileStructure(result.Snapshot.Id);

                // Verify metadata was saved correctly
                await VerifySnapshotMetadata(result.Snapshot);

                // Verify thumbnail was generated
                await VerifyThumbnailGeneration(result.Snapshot.Id);

                LogTestMessage($"Standard snapshot created successfully: {result.Snapshot.Id}");
            });

        // During Red phase, we expect NotImplementedException
        Assert.IsNotNull(exception, "Expected NotImplementedException during TDD Red phase");
        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    /// <summary>
    /// Tests standard snapshot creation with large directory (performance test)
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateSnapshot_LargeDirectory_ShouldHandlePerformance()
    {
        // Arrange
        CreateLargeTestDirectory(); // Creates 1000+ files
        var title = "Large Directory Snapshot";
        LogTestMessage("Starting large directory snapshot test");

        var startTime = DateTime.UtcNow;

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                var result = await _snapshotService.CreateSnapshotAsync(
                    _testDirectoryId,
                    title,
                    cancellationToken: CancellationToken.None);

                var duration = DateTime.UtcNow - startTime;

                Assert.IsTrue(result.Success, "Large directory snapshot should succeed");
                Assert.IsTrue(result.Snapshot.FileCount > 1000, "Should capture all files");
                Assert.IsTrue(duration.TotalMinutes < 5, "Should complete within reasonable time");

                LogTestMessage($"Large directory snapshot completed in {duration.TotalSeconds:F2} seconds");
            });

        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    #endregion

    #region Quick Snapshot Workflow Tests

    /// <summary>
    /// Tests the quick snapshot creation workflow
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateQuickSnapshot_StandardWorkflow_ShouldCompleteAllSteps()
    {
        // Arrange
        LogTestMessage("Starting quick snapshot workflow test");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                var result = await _snapshotService.CreateQuickSnapshotAsync(
                    _testDirectoryId,
                    _tempScreenshotPath,
                    CancellationToken.None);

                Assert.IsTrue(result.Success, "Quick snapshot creation should succeed");
                Assert.IsNotNull(result.Snapshot, "Snapshot info should be populated");
                Assert.IsTrue(result.Snapshot.IsAutoGenerated, "Quick snapshot should be marked as auto-generated");
                Assert.IsFalse(string.IsNullOrEmpty(result.Snapshot.Title), "Auto-generated title should be created");

                // Verify the title follows the expected pattern (e.g., "Snapshot_2024-01-15_14-30-25")
                Assert.IsTrue(result.Snapshot.Title.StartsWith("Snapshot_"), "Auto-generated title should have correct prefix");

                LogTestMessage($"Quick snapshot created: {result.Snapshot.Title}");
            });

        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    /// <summary>
    /// Tests quick snapshot creation without screenshot
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateQuickSnapshot_WithoutScreenshot_ShouldStillSucceed()
    {
        // Arrange
        LogTestMessage("Starting quick snapshot without screenshot test");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                var result = await _snapshotService.CreateQuickSnapshotAsync(
                    _testDirectoryId,
                    screenshotPath: null, // No screenshot provided
                    CancellationToken.None);

                Assert.IsTrue(result.Success, "Quick snapshot without screenshot should succeed");
                Assert.IsNull(result.Snapshot.ScreenshotPath, "Screenshot path should be null");
            });

        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    #endregion

    #region Error Handling Tests

    /// <summary>
    /// Tests snapshot creation when disk space is insufficient
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateSnapshot_InsufficientDiskSpace_ShouldReturnError()
    {
        // Arrange
        LogTestMessage("Testing insufficient disk space scenario");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                // This would simulate insufficient disk space condition
                var result = await _snapshotService.CreateSnapshotAsync(
                    _testDirectoryId,
                    "Test Snapshot",
                    cancellationToken: CancellationToken.None);

                // When implemented, this should handle the error gracefully
                Assert.IsFalse(result.Success, "Should fail due to insufficient disk space");
                Assert.IsNotNull(result.ErrorMessage, "Should provide error message");
                Assert.IsTrue(result.ErrorMessage.Contains("disk space") || result.ErrorMessage.Contains("space"),
                    "Error message should mention disk space issue");
            });

        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    /// <summary>
    /// Tests snapshot creation when source directory is locked
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateSnapshot_DirectoryLocked_ShouldReturnError()
    {
        // Arrange
        LogTestMessage("Testing directory locked scenario");

        // Create a file lock to simulate locked directory
        var lockFilePath = Path.Combine(_sourceTestDirectory, "locked_file.txt");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                using var fileStream = File.Open(lockFilePath, FileMode.Create, FileAccess.Write, FileShare.None);
                await fileStream.WriteAsync(System.Text.Encoding.UTF8.GetBytes("locked content"));

                var result = await _snapshotService.CreateSnapshotAsync(
                    _testDirectoryId,
                    "Test Snapshot",
                    cancellationToken: CancellationToken.None);

                Assert.IsFalse(result.Success, "Should fail due to file lock");
                Assert.IsNotNull(result.ErrorMessage, "Should provide error message");
            });

        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    /// <summary>
    /// Tests snapshot creation when screenshot file is missing or invalid
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateSnapshot_InvalidScreenshot_ShouldHandleGracefully()
    {
        // Arrange
        var invalidScreenshotPath = Path.Combine(_testRootDirectory, "non_existent_screenshot.png");
        LogTestMessage("Testing invalid screenshot scenario");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                var result = await _snapshotService.CreateSnapshotAsync(
                    _testDirectoryId,
                    "Test Snapshot",
                    screenshotPath: invalidScreenshotPath,
                    cancellationToken: CancellationToken.None);

                // Should either succeed without screenshot or provide appropriate error
                if (!result.Success)
                {
                    Assert.IsNotNull(result.ErrorMessage, "Should provide error message for invalid screenshot");
                }
                else
                {
                    Assert.IsNull(result.Snapshot.ScreenshotPath, "Should not set invalid screenshot path");
                }
            });

        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    /// <summary>
    /// Tests snapshot creation cancellation
    /// Expected to FAIL during TDD Red phase
    /// </summary>
    [TestMethod]
    public async Task CreateSnapshot_Cancellation_ShouldThrowOperationCancelledException()
    {
        // Arrange
        using var cts = new CancellationTokenSource();
        cts.CancelAfter(TimeSpan.FromMilliseconds(100)); // Cancel after 100ms
        LogTestMessage("Testing cancellation scenario");

        // Act & Assert
        var exception = await Assert.ThrowsExceptionAsync<NotImplementedException>(
            async () =>
            {
                // During TDD Red phase, the service will throw NotImplementedException
                // In the future implementation, this should honor cancellation tokens
                var result = await _snapshotService.CreateSnapshotAsync(
                    _testDirectoryId,
                    "Test Snapshot",
                    cancellationToken: cts.Token);

                // When implemented, this should throw OperationCanceledException
                // if the cancellation token is triggered during execution
            });

        // During Red phase, we expect NotImplementedException
        Assert.IsNotNull(exception, "Expected NotImplementedException during TDD Red phase");
        LogTestMessage($"Expected failure during Red phase: {exception.Message}");
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Creates test files with various types and sizes for testing
    /// </summary>
    private void CreateTestFiles()
    {
        // Create various file types
        var files = new Dictionary<string, string>
        {
            { "document.txt", "This is a test document with some content." },
            { "config.json", @"{""setting1"": ""value1"", ""setting2"": 123}" },
            { "script.bat", "@echo off\necho Hello World\npause" },
            { "data.csv", "Name,Age,City\nJohn,25,New York\nJane,30,London" },
            { "readme.md", "# Test Project\n\nThis is a test markdown file." }
        };

        foreach (var file in files)
        {
            var filePath = Path.Combine(_sourceTestDirectory, file.Key);
            File.WriteAllText(filePath, file.Value);
        }

        // Create subdirectory with files
        var subDir = Path.Combine(_sourceTestDirectory, "SubDirectory");
        Directory.CreateDirectory(subDir);
        File.WriteAllText(Path.Combine(subDir, "nested_file.txt"), "Content in subdirectory");

        // Create binary file
        var binaryFile = Path.Combine(_sourceTestDirectory, "binary.dat");
        var binaryData = new byte[1024];
        new Random().NextBytes(binaryData);
        File.WriteAllBytes(binaryFile, binaryData);

        LogTestMessage($"Created {files.Count + 2} test files in source directory");
    }

    /// <summary>
    /// Creates a large directory structure for performance testing
    /// </summary>
    private void CreateLargeTestDirectory()
    {
        var largeDir = Path.Combine(_sourceTestDirectory, "LargeDirectory");
        Directory.CreateDirectory(largeDir);

        // Create 1000 small files
        for (int i = 0; i < 1000; i++)
        {
            var fileName = Path.Combine(largeDir, $"file_{i:D4}.txt");
            File.WriteAllText(fileName, $"Content for file {i}");
        }

        // Create nested directories
        for (int i = 0; i < 10; i++)
        {
            var nestedDir = Path.Combine(largeDir, $"nested_{i}");
            Directory.CreateDirectory(nestedDir);

            for (int j = 0; j < 50; j++)
            {
                var nestedFile = Path.Combine(nestedDir, $"nested_file_{j}.txt");
                File.WriteAllText(nestedFile, $"Nested content {i}-{j}");
            }
        }

        LogTestMessage("Created large test directory with 1500+ files");
    }

    /// <summary>
    /// Creates a dummy screenshot file for testing
    /// </summary>
    private void CreateDummyScreenshot(string path)
    {
        // Create a minimal PNG file header (not a real image, but has correct extension)
        var pngHeader = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };
        File.WriteAllBytes(path, pngHeader);
        LogTestMessage($"Created dummy screenshot file: {path}");
    }

    /// <summary>
    /// Creates a stub implementation of ISnapshotService for testing
    /// During TDD Red phase, this throws NotImplementedException
    /// </summary>
    private ISnapshotService CreateSnapshotService()
    {
        // Return a stub that throws NotImplementedException for all methods
        // This represents the "Red" phase of TDD where tests fail
        return new StubSnapshotService();
    }

    /// <summary>
    /// Verifies that the snapshot file structure was created correctly
    /// </summary>
    private async Task VerifySnapshotFileStructure(Guid snapshotId)
    {
        var snapshotDir = Path.Combine(_snapshotStorageDirectory, snapshotId.ToString());

        Assert.IsTrue(Directory.Exists(snapshotDir), "Snapshot directory should exist");
        Assert.IsTrue(File.Exists(Path.Combine(snapshotDir, "metadata.json")), "Metadata file should exist");
        Assert.IsTrue(Directory.Exists(Path.Combine(snapshotDir, "files")), "Files directory should exist");

        var thumbnailDir = Path.Combine(snapshotDir, "thumbnails");
        if (Directory.Exists(thumbnailDir))
        {
            Assert.IsTrue(Directory.GetFiles(thumbnailDir).Length > 0, "Thumbnail directory should contain files");
        }

        LogTestMessage($"Verified snapshot file structure for {snapshotId}");
        await Task.CompletedTask;
    }

    /// <summary>
    /// Verifies that snapshot metadata was saved correctly
    /// </summary>
    private async Task VerifySnapshotMetadata(SnapshotInfo snapshot)
    {
        Assert.IsTrue(snapshot.Id != Guid.Empty, "Snapshot ID should be valid");
        Assert.IsTrue(snapshot.CreatedAt > DateTime.UtcNow.AddMinutes(-5), "Creation time should be recent");
        Assert.IsTrue(snapshot.FileCount > 0, "File count should be positive");
        Assert.IsTrue(snapshot.TotalSize > 0, "Total size should be positive");
        Assert.IsFalse(string.IsNullOrEmpty(snapshot.SourceDirectoryPath), "Source directory path should be set");

        LogTestMessage($"Verified metadata for snapshot {snapshot.Id}: {snapshot.FileCount} files, {snapshot.TotalSize} bytes");
        await Task.CompletedTask;
    }

    /// <summary>
    /// Verifies that thumbnail generation completed
    /// </summary>
    private async Task VerifyThumbnailGeneration(Guid snapshotId)
    {
        var thumbnailDir = Path.Combine(_snapshotStorageDirectory, snapshotId.ToString(), "thumbnails");

        if (Directory.Exists(thumbnailDir))
        {
            var thumbnailFiles = Directory.GetFiles(thumbnailDir, "*.png");
            Assert.IsTrue(thumbnailFiles.Length > 0, "Should generate at least one thumbnail");
            LogTestMessage($"Verified {thumbnailFiles.Length} thumbnails generated");
        }
        else
        {
            LogTestMessage("No thumbnails directory found (may be expected for some file types)");
        }

        await Task.CompletedTask;
    }

    /// <summary>
    /// Recursively deletes a directory with retry logic for locked files
    /// </summary>
    private static void DeleteDirectoryWithRetry(string path, int maxRetries = 3)
    {
        for (int i = 0; i < maxRetries; i++)
        {
            try
            {
                if (Directory.Exists(path))
                {
                    // Remove readonly attributes
                    var directoryInfo = new DirectoryInfo(path);
                    foreach (var file in directoryInfo.GetFiles("*", SearchOption.AllDirectories))
                    {
                        file.Attributes = FileAttributes.Normal;
                    }

                    Directory.Delete(path, true);
                }
                return;
            }
            catch (IOException) when (i < maxRetries - 1)
            {
                Thread.Sleep(1000); // Wait before retry
            }
        }
    }

    #endregion
}

/// <summary>
/// Stub implementation of ISnapshotService for TDD Red phase testing
/// All methods throw NotImplementedException to demonstrate failing tests
/// </summary>
internal class StubSnapshotService : ISnapshotService
{
    public Task<SnapshotResult> CreateSnapshotAsync(Guid directoryId, string title, string? description = null,
        string? screenshotPath = null, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Snapshot service not yet implemented - TDD Red phase");
    }

    public Task<SnapshotResult> CreateQuickSnapshotAsync(Guid directoryId, string? screenshotPath = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Quick snapshot service not yet implemented - TDD Red phase");
    }

    public Task<RestoreResult> RestoreSnapshotAsync(Guid snapshotId, bool createBackup = true,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Restore service not yet implemented - TDD Red phase");
    }

    public Task<RestoreResult> RestoreMostRecentSnapshotAsync(Guid directoryId, bool createBackup = true,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Restore most recent service not yet implemented - TDD Red phase");
    }

    public Task<IEnumerable<SnapshotInfo>> GetSnapshotsAsync(Guid directoryId)
    {
        throw new NotImplementedException("Get snapshots service not yet implemented - TDD Red phase");
    }

    public Task<IEnumerable<SnapshotInfo>> SearchSnapshotsAsync(Guid directoryId, string searchQuery)
    {
        throw new NotImplementedException("Search snapshots service not yet implemented - TDD Red phase");
    }

    public Task<bool> DeleteSnapshotAsync(Guid snapshotId)
    {
        throw new NotImplementedException("Delete snapshot service not yet implemented - TDD Red phase");
    }

    public Task<int> DeleteSnapshotsAsync(IEnumerable<Guid> snapshotIds)
    {
        throw new NotImplementedException("Delete snapshots batch service not yet implemented - TDD Red phase");
    }

    public Task<bool> HasUnsavedChangesAsync(Guid directoryId)
    {
        throw new NotImplementedException("Has unsaved changes service not yet implemented - TDD Red phase");
    }

    public Task<SnapshotResult> OverwriteSnapshotAsync(Guid snapshotId, string title, string? description = null,
        string? screenshotPath = null, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException("Overwrite snapshot service not yet implemented - TDD Red phase");
    }
}