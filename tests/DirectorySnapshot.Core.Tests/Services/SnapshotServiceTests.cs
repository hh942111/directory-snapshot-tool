using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Enums;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Models;
using DirectorySnapshot.Core.Services;
using FluentAssertions;
using Moq;
using Serilog;

namespace DirectorySnapshot.Core.Tests.Services;

/// <summary>
/// Comprehensive unit tests for SnapshotService
/// </summary>
[TestClass]
public class SnapshotServiceTests : IDisposable
{
    public TestContext? TestContext { get; set; }

    private readonly Mock<IDirectoryConfigService> _mockDirectoryConfigService;
    private readonly Mock<IScreenshotService> _mockScreenshotService;
    private readonly Mock<ILogger> _mockLogger;
    private readonly string _testRootPath;
    private readonly string _testSnapshotPath;
    private readonly string _testSourcePath;
    private SnapshotService _snapshotService;
    private bool _disposed;

    public SnapshotServiceTests()
    {
        // Create mocks
        _mockDirectoryConfigService = new Mock<IDirectoryConfigService>();
        _mockScreenshotService = new Mock<IScreenshotService>();
        _mockLogger = new Mock<ILogger>();

        // Setup test directories
        _testRootPath = Path.Combine(Path.GetTempPath(), "SnapshotServiceTests", Guid.NewGuid().ToString());
        _testSnapshotPath = Path.Combine(_testRootPath, "snapshots");
        _testSourcePath = Path.Combine(_testRootPath, "source");

        Directory.CreateDirectory(_testSnapshotPath);
        Directory.CreateDirectory(_testSourcePath);

        // Create service instance
        _snapshotService = new SnapshotService(
            _mockDirectoryConfigService.Object,
            _mockScreenshotService.Object,
            _mockLogger.Object,
            _testSnapshotPath);
    }

    #region Constructor Tests

    [TestMethod]
    public void Constructor_WithValidParameters_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        var service = new SnapshotService(
            _mockDirectoryConfigService.Object,
            _mockScreenshotService.Object,
            _mockLogger.Object,
            _testSnapshotPath);

        // Assert
        service.Should().NotBeNull();
    }

    [TestMethod]
    public void Constructor_WithNullDirectoryConfigService_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.ThrowsException<ArgumentNullException>(() =>
            new SnapshotService(null!, _mockScreenshotService.Object, _mockLogger.Object, _testSnapshotPath));
    }

    [TestMethod]
    public void Constructor_WithNullScreenshotService_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.ThrowsException<ArgumentNullException>(() =>
            new SnapshotService(_mockDirectoryConfigService.Object, null!, _mockLogger.Object, _testSnapshotPath));
    }

    [TestMethod]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.ThrowsException<ArgumentNullException>(() =>
            new SnapshotService(_mockDirectoryConfigService.Object, _mockScreenshotService.Object, null!, _testSnapshotPath));
    }

    [TestMethod]
    public void Constructor_WithNullSnapshotRootPath_ShouldUseDefaultPath()
    {
        // Arrange & Act
        var service = new SnapshotService(
            _mockDirectoryConfigService.Object,
            _mockScreenshotService.Object,
            _mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    #endregion

    #region CreateSnapshotAsync Tests

    [TestMethod]
    public async Task CreateSnapshotAsync_WithValidInputs_ShouldCreateSnapshotSuccessfully()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "Test Snapshot";
        var description = "Test Description";

        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title, description);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Snapshot.Should().NotBeNull();
        result.Snapshot!.Title.Should().Be(title);
        result.Snapshot.Description.Should().Be(description);
        result.ErrorMessage.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithEmptyDirectoryId_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.Empty;
        var title = "Test Snapshot";

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Invalid directory ID");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithNullTitle_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        string title = null!;

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Title cannot be null, empty, or whitespace");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithWhitespaceTitle_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "   ";

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Title cannot be null, empty, or whitespace");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithTooLongTitle_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = new string('a', 201); // Exceeds 200 character limit

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Title exceeds maximum length");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithNonExistentDirectoryConfig_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "Test Snapshot";

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync((DirectoryConfigInfo?)null);

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be($"Directory configuration not found for ID: {directoryId}");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithInactiveDirectoryConfig_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "Test Snapshot";

        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        directoryConfig.IsActive = false;

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Cannot create snapshot for inactive directory configuration");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithNonExistentSourceDirectory_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "Test Snapshot";
        var nonExistentPath = Path.Combine(_testRootPath, "nonexistent");

        var directoryConfig = CreateTestDirectoryConfig(directoryId, nonExistentPath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act
        var result = await _snapshotService.CreateSnapshotAsync(directoryId, title);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be($"Source directory does not exist: {nonExistentPath}");
        result.Snapshot.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateSnapshotAsync_WithCancellationToken_ShouldThrowOperationCanceledException()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var title = "Test Snapshot";
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        // Act & Assert
        await Assert.ThrowsExceptionAsync<OperationCanceledException>(async () =>
            await _snapshotService.CreateSnapshotAsync(directoryId, title, cancellationToken: cancellationTokenSource.Token));
    }

    #endregion

    #region CreateQuickSnapshotAsync Tests

    [TestMethod]
    public async Task CreateQuickSnapshotAsync_WithValidDirectoryId_ShouldCreateSnapshotSuccessfully()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act
        var result = await _snapshotService.CreateQuickSnapshotAsync(directoryId);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.Snapshot.Should().NotBeNull();
        result.Snapshot!.Title.Should().StartWith("Quick Snapshot");
        result.Snapshot.Description.Should().Contain("Auto-generated snapshot");
        result.ErrorMessage.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateQuickSnapshotAsync_WithNonExistentDirectoryConfig_ShouldReturnFailure()
    {
        // Arrange
        var directoryId = Guid.NewGuid();

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync((DirectoryConfigInfo?)null);

        // Act
        var result = await _snapshotService.CreateQuickSnapshotAsync(directoryId);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory configuration is required");
        result.Snapshot.Should().BeNull();
    }

    #endregion

    #region GetSnapshotsAsync Tests

    [TestMethod]
    public async Task GetSnapshotsAsync_WithNoSnapshots_ShouldReturnEmptyList()
    {
        // Arrange
        var directoryId = Guid.NewGuid();

        // Act
        var snapshots = await _snapshotService.GetSnapshotsAsync(directoryId);

        // Assert
        snapshots.Should().NotBeNull();
        snapshots.Should().BeEmpty();
    }

    [TestMethod]
    public async Task GetSnapshotsAsync_WithExistingSnapshots_ShouldReturnSnapshotsOrderedByDate()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Create multiple snapshots
        var snapshot1 = await _snapshotService.CreateSnapshotAsync(directoryId, "Snapshot 1");
        await Task.Delay(100); // Ensure different timestamps
        var snapshot2 = await _snapshotService.CreateSnapshotAsync(directoryId, "Snapshot 2");

        // Act
        var snapshots = await _snapshotService.GetSnapshotsAsync(directoryId);

        // Assert
        snapshots.Should().NotBeNull();
        snapshots.Should().HaveCount(2);

        var snapshotList = snapshots.ToList();
        snapshotList[0].Title.Should().Be("Snapshot 2"); // Most recent first
        snapshotList[1].Title.Should().Be("Snapshot 1");
    }

    #endregion

    #region SearchSnapshotsAsync Tests

    [TestMethod]
    public async Task SearchSnapshotsAsync_WithEmptyQuery_ShouldReturnEmpty()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var query = "";

        // Act
        var results = await _snapshotService.SearchSnapshotsAsync(directoryId, query);

        // Assert
        results.Should().NotBeNull();
        results.Should().BeEmpty();
    }

    [TestMethod]
    public async Task SearchSnapshotsAsync_WithMatchingTitle_ShouldReturnMatchingSnapshots()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Create snapshots with different titles
        await _snapshotService.CreateSnapshotAsync(directoryId, "Important Backup");
        await _snapshotService.CreateSnapshotAsync(directoryId, "Daily Snapshot");
        await _snapshotService.CreateSnapshotAsync(directoryId, "Weekly Backup");

        // Act
        var results = await _snapshotService.SearchSnapshotsAsync(directoryId, "backup");

        // Assert
        results.Should().NotBeNull();
        results.Should().HaveCount(2);
        results.All(s => s.Title.ToLowerInvariant().Contains("backup")).Should().BeTrue();
    }

    #endregion

    #region DeleteSnapshotAsync Tests

    [TestMethod]
    public async Task DeleteSnapshotAsync_WithEmptySnapshotId_ShouldReturnFalse()
    {
        // Arrange
        var snapshotId = Guid.Empty;

        // Act
        var result = await _snapshotService.DeleteSnapshotAsync(snapshotId);

        // Assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public async Task DeleteSnapshotAsync_WithNonExistentSnapshot_ShouldReturnFalse()
    {
        // Arrange
        var snapshotId = Guid.NewGuid();

        // Act
        var result = await _snapshotService.DeleteSnapshotAsync(snapshotId);

        // Assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public async Task DeleteSnapshotAsync_WithExistingSnapshot_ShouldDeleteSuccessfully()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        var snapshotResult = await _snapshotService.CreateSnapshotAsync(directoryId, "Test Snapshot");
        var snapshotId = snapshotResult.Snapshot!.Id;

        // Act
        var deleteResult = await _snapshotService.DeleteSnapshotAsync(snapshotId);

        // Assert
        deleteResult.Should().BeTrue();

        // Verify snapshot is no longer in the list
        var snapshots = await _snapshotService.GetSnapshotsAsync(directoryId);
        snapshots.Should().BeEmpty();
    }

    #endregion

    #region DeleteSnapshotsAsync Tests

    [TestMethod]
    public async Task DeleteSnapshotsAsync_WithEmptyList_ShouldReturnZero()
    {
        // Arrange
        var snapshotIds = new List<Guid>();

        // Act
        var deletedCount = await _snapshotService.DeleteSnapshotsAsync(snapshotIds);

        // Assert
        deletedCount.Should().Be(0);
    }

    [TestMethod]
    public async Task DeleteSnapshotsAsync_WithNullList_ShouldReturnZero()
    {
        // Arrange
        IEnumerable<Guid> snapshotIds = null!;

        // Act
        var deletedCount = await _snapshotService.DeleteSnapshotsAsync(snapshotIds);

        // Assert
        deletedCount.Should().Be(0);
    }

    [TestMethod]
    public async Task DeleteSnapshotsAsync_WithValidSnapshots_ShouldDeleteAllSuccessfully()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Create multiple snapshots
        var snapshot1 = await _snapshotService.CreateSnapshotAsync(directoryId, "Snapshot 1");
        var snapshot2 = await _snapshotService.CreateSnapshotAsync(directoryId, "Snapshot 2");

        var snapshotIds = new[] { snapshot1.Snapshot!.Id, snapshot2.Snapshot!.Id };

        // Act
        var deletedCount = await _snapshotService.DeleteSnapshotsAsync(snapshotIds);

        // Assert
        deletedCount.Should().Be(2);

        // Verify all snapshots are deleted
        var remainingSnapshots = await _snapshotService.GetSnapshotsAsync(directoryId);
        remainingSnapshots.Should().BeEmpty();
    }

    #endregion

    #region HasUnsavedChangesAsync Tests

    [TestMethod]
    public async Task HasUnsavedChangesAsync_WithNonExistentDirectory_ShouldReturnTrue()
    {
        // Arrange
        var directoryId = Guid.NewGuid();

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync((DirectoryConfigInfo?)null);

        // Act
        var hasChanges = await _snapshotService.HasUnsavedChangesAsync(directoryId);

        // Assert
        hasChanges.Should().BeTrue();
    }

    [TestMethod]
    public async Task HasUnsavedChangesAsync_WithNoSnapshots_ShouldReturnTrue()
    {
        // Arrange
        var directoryId = Guid.NewGuid();
        var directoryConfig = CreateTestDirectoryConfig(directoryId, _testSourcePath);
        CreateTestFiles(_testSourcePath);

        _mockDirectoryConfigService
            .Setup(x => x.GetDirectoryConfigAsync(directoryId))
            .ReturnsAsync(directoryConfig);

        // Act
        var hasChanges = await _snapshotService.HasUnsavedChangesAsync(directoryId);

        // Assert
        hasChanges.Should().BeTrue();
    }

    #endregion

    #region Helper Methods

    private DirectoryConfigInfo CreateTestDirectoryConfig(Guid id, string path)
    {
        return new DirectoryConfigInfo
        {
            Id = id,
            Name = "Test Directory",
            Path = path,
            IsActive = true,
            IgnorePatterns = new List<string> { "*.tmp", "*.log" },
            CreatedAt = DateTime.UtcNow,
            LastSnapshotAt = null,
            SnapshotCount = 0,
            TotalSnapshotSize = 0
        };
    }

    private void CreateTestFiles(string directoryPath)
    {
        // Create some test files
        File.WriteAllText(Path.Combine(directoryPath, "file1.txt"), "Content 1");
        File.WriteAllText(Path.Combine(directoryPath, "file2.txt"), "Content 2");

        var subDir = Path.Combine(directoryPath, "subdir");
        Directory.CreateDirectory(subDir);
        File.WriteAllText(Path.Combine(subDir, "file3.txt"), "Content 3");
    }

    #endregion

    #region Dispose

    public void Dispose()
    {
        if (_disposed)
            return;

        _snapshotService?.Dispose();

        if (Directory.Exists(_testRootPath))
        {
            try
            {
                Directory.Delete(_testRootPath, true);
            }
            catch
            {
                // Ignore cleanup errors in tests
            }
        }

        _disposed = true;
    }

    #endregion
}