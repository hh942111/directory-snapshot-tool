using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Services;
using DirectorySnapshot.Tests.Common.Builders;
using DirectorySnapshot.Tests.Common.Fixtures;
using DirectorySnapshot.Tests.Common.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace DirectorySnapshot.IntegrationTests.Services;

/// <summary>
/// Integration tests for SnapshotService with real file system operations
/// </summary>
[Collection("TempDirectory")]
public class SnapshotServiceIntegrationTests : IDisposable
{
    private readonly TempDirectoryFixture _tempDirectoryFixture;
    private readonly Mock<ILogger> _mockLogger;
    private readonly string _testSourceDirectory;
    private readonly string _testSnapshotDirectory;
    private bool _disposed;

    public SnapshotServiceIntegrationTests(TempDirectoryFixture tempDirectoryFixture)
    {
        _tempDirectoryFixture = tempDirectoryFixture;
        _mockLogger = new Mock<ILogger>();

        _testSourceDirectory = _tempDirectoryFixture.CreateSubdirectory("source");
        _testSnapshotDirectory = _tempDirectoryFixture.CreateSubdirectory("snapshots");
    }

    [Fact]
    public async Task CreateSnapshot_WithRealFileSystem_ShouldCreateSnapshotSuccessfully()
    {
        // Arrange
        var directoryConfigService = CreateMockDirectoryConfigService();
        var screenshotService = CreateMockScreenshotService();

        using var snapshotService = new SnapshotService(
            directoryConfigService.Object,
            screenshotService.Object,
            _mockLogger.Object,
            _testSnapshotDirectory);

        var directoryId = Guid.NewGuid();
        CreateRealTestFiles(_testSourceDirectory);

        var directoryConfig = TestDataBuilders.DirectoryConfig()
            .WithId(directoryId)
            .WithPath(_testSourceDirectory)
            .Build();

        directoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act
        var result = await snapshotService.CreateSnapshotAsync(directoryId, "Integration Test Snapshot");

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Snapshot.Should().NotBeNull();
        result.Snapshot!.FileCount.Should().BeGreaterThan(0);
        result.Snapshot.TotalSize.Should().BeGreaterThan(0);

        // Verify snapshot files were created
        var snapshotPath = Path.Combine(_testSnapshotDirectory, result.Snapshot.Id.ToString());
        Directory.Exists(snapshotPath).Should().BeTrue();
        Directory.GetFiles(snapshotPath, "*", SearchOption.AllDirectories).Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateSnapshot_WithLargeFileSystem_ShouldHandlePerformanceWell()
    {
        // Arrange
        var directoryConfigService = CreateMockDirectoryConfigService();
        var screenshotService = CreateMockScreenshotService();

        using var snapshotService = new SnapshotService(
            directoryConfigService.Object,
            screenshotService.Object,
            _mockLogger.Object,
            _testSnapshotDirectory);

        var directoryId = Guid.NewGuid();
        CreateLargeTestFileSystem(_testSourceDirectory, fileCount: 100, subdirectoryCount: 10);

        var directoryConfig = TestDataBuilders.DirectoryConfig()
            .WithId(directoryId)
            .WithPath(_testSourceDirectory)
            .Build();

        directoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        var startTime = DateTime.UtcNow;

        // Act
        var result = await snapshotService.CreateSnapshotAsync(directoryId, "Large FileSystem Test");

        // Assert
        var elapsed = DateTime.UtcNow - startTime;
        elapsed.Should().BeLessThan(TimeSpan.FromMinutes(2), "Large snapshot should complete within 2 minutes");

        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Snapshot.Should().NotBeNull();
        result.Snapshot!.FileCount.Should().BeGreaterThan(90); // Allowing for some files to be ignored
    }

    [Fact]
    public async Task CreateMultipleSnapshots_ShouldCreateUniqueSnapshots()
    {
        // Arrange
        var directoryConfigService = CreateMockDirectoryConfigService();
        var screenshotService = CreateMockScreenshotService();

        using var snapshotService = new SnapshotService(
            directoryConfigService.Object,
            screenshotService.Object,
            _mockLogger.Object,
            _testSnapshotDirectory);

        var directoryId = Guid.NewGuid();
        CreateRealTestFiles(_testSourceDirectory);

        var directoryConfig = TestDataBuilders.DirectoryConfig()
            .WithId(directoryId)
            .WithPath(_testSourceDirectory)
            .Build();

        directoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act - Create multiple snapshots
        var snapshot1 = await snapshotService.CreateSnapshotAsync(directoryId, "Snapshot 1");

        // Modify the source directory
        _tempDirectoryFixture.CreateTestFileInSubdirectory("source", "newfile.txt", "New content");

        var snapshot2 = await snapshotService.CreateSnapshotAsync(directoryId, "Snapshot 2");

        // Assert
        snapshot1.Success.Should().BeTrue();
        snapshot2.Success.Should().BeTrue();

        snapshot1.Snapshot!.Id.Should().NotBe(snapshot2.Snapshot!.Id);
        snapshot1.Snapshot.CreatedAt.Should().BeBefore(snapshot2.Snapshot.CreatedAt);

        // Verify both snapshots exist
        var snapshots = await snapshotService.GetSnapshotsAsync(directoryId);
        snapshots.Should().HaveCount(2);
        snapshots.Should().Contain(s => s.Title == "Snapshot 1");
        snapshots.Should().Contain(s => s.Title == "Snapshot 2");
    }

    [Fact]
    public async Task DeleteSnapshot_WithRealSnapshots_ShouldDeleteCorrectly()
    {
        // Arrange
        var directoryConfigService = CreateMockDirectoryConfigService();
        var screenshotService = CreateMockScreenshotService();

        using var snapshotService = new SnapshotService(
            directoryConfigService.Object,
            screenshotService.Object,
            _mockLogger.Object,
            _testSnapshotDirectory);

        var directoryId = Guid.NewGuid();
        CreateRealTestFiles(_testSourceDirectory);

        var directoryConfig = TestDataBuilders.DirectoryConfig()
            .WithId(directoryId)
            .WithPath(_testSourceDirectory)
            .Build();

        directoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Create snapshot
        var createResult = await snapshotService.CreateSnapshotAsync(directoryId, "Test Snapshot");
        var snapshotId = createResult.Snapshot!.Id;
        var snapshotPath = Path.Combine(_testSnapshotDirectory, snapshotId.ToString());

        // Verify snapshot exists
        Directory.Exists(snapshotPath).Should().BeTrue();

        // Act
        var deleteResult = await snapshotService.DeleteSnapshotAsync(snapshotId);

        // Assert
        deleteResult.Should().BeTrue();
        Directory.Exists(snapshotPath).Should().BeFalse();

        var snapshots = await snapshotService.GetSnapshotsAsync(directoryId);
        snapshots.Should().BeEmpty();
    }

    [Fact]
    public async Task SearchSnapshots_WithRealData_ShouldReturnCorrectResults()
    {
        // Arrange
        var directoryConfigService = CreateMockDirectoryConfigService();
        var screenshotService = CreateMockScreenshotService();

        using var snapshotService = new SnapshotService(
            directoryConfigService.Object,
            screenshotService.Object,
            _mockLogger.Object,
            _testSnapshotDirectory);

        var directoryId = Guid.NewGuid();
        CreateRealTestFiles(_testSourceDirectory);

        var directoryConfig = TestDataBuilders.DirectoryConfig()
            .WithId(directoryId)
            .WithPath(_testSourceDirectory)
            .Build();

        directoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Create snapshots with different titles
        await snapshotService.CreateSnapshotAsync(directoryId, "Important Backup Snapshot");
        await snapshotService.CreateSnapshotAsync(directoryId, "Daily Work Snapshot");
        await snapshotService.CreateSnapshotAsync(directoryId, "Weekly Backup Snapshot");

        // Act
        var searchResults = await snapshotService.SearchSnapshotsAsync(directoryId, "backup");

        // Assert
        searchResults.Should().HaveCount(2);
        searchResults.Should().Contain(s => s.Title.Contains("Important Backup"));
        searchResults.Should().Contain(s => s.Title.Contains("Weekly Backup"));
        searchResults.Should().NotContain(s => s.Title.Contains("Daily Work"));
    }

    private void CreateRealTestFiles(string directory)
    {
        TestHelpers.CreateStandardTestStructure(directory);
    }

    private void CreateLargeTestFileSystem(string directory, int fileCount, int subdirectoryCount)
    {
        Directory.CreateDirectory(directory);

        // Create subdirectories
        for (int i = 0; i < subdirectoryCount; i++)
        {
            var subDir = Path.Combine(directory, $"subdir_{i:D3}");
            Directory.CreateDirectory(subDir);

            // Create files in each subdirectory
            var filesPerDir = fileCount / subdirectoryCount;
            for (int j = 0; j < filesPerDir; j++)
            {
                var fileName = $"file_{j:D3}.txt";
                var content = $"Content for file {j} in directory {i}\n" + new string('x', 1000); // 1KB per file
                TestHelpers.CreateTestFile(subDir, fileName, content);
            }
        }

        // Create some files in root
        for (int i = 0; i < fileCount % subdirectoryCount; i++)
        {
            var fileName = $"root_file_{i:D3}.txt";
            var content = $"Root file {i} content\n" + new string('y', 500);
            TestHelpers.CreateTestFile(directory, fileName, content);
        }
    }

    private Mock<IDirectoryConfigService> CreateMockDirectoryConfigService()
    {
        var mock = new Mock<IDirectoryConfigService>();
        return mock;
    }

    private Mock<IScreenshotService> CreateMockScreenshotService()
    {
        var mock = new Mock<IScreenshotService>();

        // Setup to return a mock screenshot path
        mock.Setup(x => x.CaptureScreenshotAsync(It.IsAny<string>()))
            .ReturnsAsync("mock_screenshot.png");

        return mock;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            // Cleanup is handled by the fixture
            _disposed = true;
        }
    }
}