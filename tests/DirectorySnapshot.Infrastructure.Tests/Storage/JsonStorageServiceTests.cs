using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using DirectorySnapshot.Infrastructure.Storage;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using Xunit.Abstractions;

namespace DirectorySnapshot.Infrastructure.Tests.Storage;

/// <summary>
/// Comprehensive unit tests for JsonStorageService
/// </summary>
public class JsonStorageServiceTests : IDisposable
{
    private readonly ITestOutputHelper _output;
    private readonly Mock<ILogger<JsonStorageService>> _mockLogger;
    private readonly string _testBaseDirectory;
    private JsonStorageService _service;
    private bool _disposed;

    public JsonStorageServiceTests(ITestOutputHelper output)
    {
        _output = output;
        _mockLogger = new Mock<ILogger<JsonStorageService>>();

        // Setup test directory
        _testBaseDirectory = Path.Combine(Path.GetTempPath(), "JsonStorageServiceTests", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testBaseDirectory);

        _service = new JsonStorageService(_mockLogger.Object, _testBaseDirectory);
    }

    #region Constructor Tests

    [Fact]
    public void Constructor_WithValidParameters_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        var service = new JsonStorageService(_mockLogger.Object, _testBaseDirectory);

        // Assert
        service.Should().NotBeNull();
    }

    [Fact]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new JsonStorageService(null!, _testBaseDirectory));
    }

    [Fact]
    public void Constructor_WithNullBaseDirectory_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
            new JsonStorageService(_mockLogger.Object, null!));
    }

    [Fact]
    public void Constructor_WithEncryption_ShouldInitializeWithEncryption()
    {
        // Arrange
        var encryptionKey = new byte[32]; // 256-bit key
        new Random().NextBytes(encryptionKey);

        // Act
        var service = new JsonStorageService(_mockLogger.Object, _testBaseDirectory, true, encryptionKey);

        // Assert
        service.Should().NotBeNull();
    }

    #endregion

    #region SaveAsync Tests

    [Fact]
    public async Task SaveAsync_WithValidData_ShouldSaveSuccessfully()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test", Value = 42.5 };
        var filePath = "test/data.json";

        // Act
        var result = await _service.SaveAsync(filePath, testData);

        // Assert
        result.Should().BeTrue();

        // Verify file exists
        var fullPath = Path.Combine(_testBaseDirectory, filePath);
        File.Exists(fullPath).Should().BeTrue();
    }

    [Fact]
    public async Task SaveAsync_WithNullFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        string filePath = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.SaveAsync(filePath, testData));
    }

    [Fact]
    public async Task SaveAsync_WithEmptyFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.SaveAsync(filePath, testData));
    }

    [Fact]
    public async Task SaveAsync_WithWhitespaceFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "   ";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.SaveAsync(filePath, testData));
    }

    [Fact]
    public async Task SaveAsync_WithNullData_ShouldThrowArgumentNullException()
    {
        // Arrange
        TestModel testData = null!;
        var filePath = "test/data.json";

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.SaveAsync(filePath, testData));
    }

    [Fact]
    public async Task SaveAsync_WithComplexData_ShouldSaveAndPreserveStructure()
    {
        // Arrange
        var complexData = new ComplexTestModel
        {
            Id = Guid.NewGuid(),
            Items = new List<TestModel>
            {
                new() { Id = 1, Name = "Item 1", Value = 10.5 },
                new() { Id = 2, Name = "Item 2", Value = 20.3 }
            },
            Metadata = new Dictionary<string, object>
            {
                { "version", "1.0" },
                { "created", DateTime.UtcNow },
                { "enabled", true }
            }
        };
        var filePath = "complex/data.json";

        // Act
        var saveResult = await _service.SaveAsync(filePath, complexData);
        var loadedData = await _service.LoadAsync<ComplexTestModel>(filePath);

        // Assert
        saveResult.Should().BeTrue();
        loadedData.Should().NotBeNull();
        loadedData!.Id.Should().Be(complexData.Id);
        loadedData.Items.Should().HaveCount(complexData.Items.Count);
        loadedData.Items.First().Name.Should().Be("Item 1");
    }

    [Fact]
    public async Task SaveAsync_WithBackupEnabled_ShouldCreateBackup()
    {
        // Arrange
        var testData1 = new TestModel { Id = 1, Name = "Original" };
        var testData2 = new TestModel { Id = 1, Name = "Updated" };
        var filePath = "backup/test.json";

        // Create initial file
        await _service.SaveAsync(filePath, testData1, createBackup: false);

        // Act - Save with backup enabled
        var result = await _service.SaveAsync(filePath, testData2, createBackup: true);

        // Assert
        result.Should().BeTrue();

        // Check that backup directory has files
        var backupDir = Path.Combine(_testBaseDirectory, "backups");
        Directory.Exists(backupDir).Should().BeTrue();
        Directory.GetFiles(backupDir, "*.json").Should().NotBeEmpty();
    }

    [Fact]
    public async Task SaveAsync_WithCancellationToken_ShouldRespectCancellation()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "cancel/test.json";
        var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _service.SaveAsync(filePath, testData, cancellationToken: cancellationTokenSource.Token));
    }

    #endregion

    #region LoadAsync Tests

    [Fact]
    public async Task LoadAsync_WithExistingFile_ShouldLoadSuccessfully()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test", Value = 42.5 };
        var filePath = "load/test.json";
        await _service.SaveAsync(filePath, testData);

        // Act
        var loadedData = await _service.LoadAsync<TestModel>(filePath);

        // Assert
        loadedData.Should().NotBeNull();
        loadedData!.Id.Should().Be(testData.Id);
        loadedData.Name.Should().Be(testData.Name);
        loadedData.Value.Should().Be(testData.Value);
    }

    [Fact]
    public async Task LoadAsync_WithNonExistentFile_ShouldReturnDefaultValue()
    {
        // Arrange
        var filePath = "nonexistent/test.json";
        var defaultValue = new TestModel { Id = -1, Name = "Default" };

        // Act
        var result = await _service.LoadAsync(filePath, defaultValue);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(defaultValue.Id);
        result.Name.Should().Be(defaultValue.Name);
    }

    [Fact]
    public async Task LoadAsync_WithNullFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        string filePath = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.LoadAsync<TestModel>(filePath));
    }

    [Fact]
    public async Task LoadAsync_WithCorruptedFile_ShouldReturnDefaultValue()
    {
        // Arrange
        var filePath = "corrupted/test.json";
        var fullPath = Path.Combine(_testBaseDirectory, filePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, "{ invalid json content");

        var defaultValue = new TestModel { Id = -1, Name = "Default" };

        // Act
        var result = await _service.LoadAsync(filePath, defaultValue);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(defaultValue.Id);
    }

    [Fact]
    public async Task LoadAsync_WithRecoveryEnabled_ShouldAttemptBackupRecovery()
    {
        // Arrange
        var originalData = new TestModel { Id = 1, Name = "Original" };
        var filePath = "recovery/test.json";

        // Save original data with backup
        await _service.SaveAsync(filePath, originalData, createBackup: true);

        // Corrupt the main file
        var fullPath = Path.Combine(_testBaseDirectory, filePath);
        File.WriteAllText(fullPath, "corrupted content");

        // Act
        var result = await _service.LoadAsync<TestModel>(filePath, attemptRecovery: true);

        // Assert - Should recover from backup
        result.Should().NotBeNull();
        result!.Name.Should().Be("Original");
    }

    #endregion

    #region DeleteAsync Tests

    [Fact]
    public async Task DeleteAsync_WithExistingFile_ShouldDeleteSuccessfully()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "delete/test.json";
        await _service.SaveAsync(filePath, testData);

        // Act
        var result = await _service.DeleteAsync(filePath);

        // Assert
        result.Should().BeTrue();

        // Verify file is deleted
        var fullPath = Path.Combine(_testBaseDirectory, filePath);
        File.Exists(fullPath).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithNonExistentFile_ShouldReturnTrue()
    {
        // Arrange
        var filePath = "nonexistent/test.json";

        // Act
        var result = await _service.DeleteAsync(filePath);

        // Assert
        result.Should().BeTrue(); // Non-existent file is considered successfully deleted
    }

    [Fact]
    public async Task DeleteAsync_WithBackupEnabled_ShouldCreateBackupBeforeDelete()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "backup_delete/test.json";
        await _service.SaveAsync(filePath, testData);

        // Act
        var result = await _service.DeleteAsync(filePath, createBackup: true);

        // Assert
        result.Should().BeTrue();

        // Verify backup was created
        var backupDir = Path.Combine(_testBaseDirectory, "backups");
        Directory.Exists(backupDir).Should().BeTrue();
        Directory.GetFiles(backupDir, "*test*").Should().NotBeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_WithNullFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        string filePath = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.DeleteAsync(filePath));
    }

    #endregion

    #region ExistsAsync Tests

    [Fact]
    public async Task ExistsAsync_WithExistingFile_ShouldReturnTrue()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "exists/test.json";
        await _service.SaveAsync(filePath, testData);

        // Act
        var exists = await _service.ExistsAsync(filePath);

        // Assert
        exists.Should().BeTrue();
    }

    [Fact]
    public async Task ExistsAsync_WithNonExistentFile_ShouldReturnFalse()
    {
        // Arrange
        var filePath = "nonexistent/test.json";

        // Act
        var exists = await _service.ExistsAsync(filePath);

        // Assert
        exists.Should().BeFalse();
    }

    [Fact]
    public async Task ExistsAsync_WithNullFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        string filePath = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.ExistsAsync(filePath));
    }

    #endregion

    #region BackupAsync Tests

    [Fact]
    public async Task BackupAsync_WithExistingFile_ShouldCreateBackupSuccessfully()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "backup_test/test.json";
        await _service.SaveAsync(filePath, testData);

        // Act
        var backupPath = await _service.BackupAsync(filePath);

        // Assert
        backupPath.Should().NotBeNull();
        File.Exists(backupPath!).Should().BeTrue();

        // Verify backup content
        var backupContent = File.ReadAllText(backupPath);
        backupContent.Should().Contain("Test");
    }

    [Fact]
    public async Task BackupAsync_WithNonExistentFile_ShouldReturnNull()
    {
        // Arrange
        var filePath = "nonexistent/test.json";

        // Act
        var backupPath = await _service.BackupAsync(filePath);

        // Assert
        backupPath.Should().BeNull();
    }

    [Fact]
    public async Task BackupAsync_WithNullFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        string filePath = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.BackupAsync(filePath));
    }

    #endregion

    #region RestoreFromBackupAsync Tests

    [Fact]
    public async Task RestoreFromBackupAsync_WithExistingBackup_ShouldRestoreSuccessfully()
    {
        // Arrange
        var originalData = new TestModel { Id = 1, Name = "Original" };
        var modifiedData = new TestModel { Id = 1, Name = "Modified" };
        var filePath = "restore/test.json";

        // Save original and create backup
        await _service.SaveAsync(filePath, originalData, createBackup: true);

        // Modify the file
        await _service.SaveAsync(filePath, modifiedData, createBackup: false);

        // Act
        var result = await _service.RestoreFromBackupAsync(filePath);

        // Assert
        result.Should().BeTrue();

        // Verify restoration
        var restoredData = await _service.LoadAsync<TestModel>(filePath);
        restoredData!.Name.Should().Be("Original");
    }

    [Fact]
    public async Task RestoreFromBackupAsync_WithNoBackup_ShouldReturnFalse()
    {
        // Arrange
        var filePath = "no_backup/test.json";

        // Act
        var result = await _service.RestoreFromBackupAsync(filePath);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task RestoreFromBackupAsync_WithNullFilePath_ShouldThrowArgumentNullException()
    {
        // Arrange
        string filePath = null!;

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            _service.RestoreFromBackupAsync(filePath));
    }

    #endregion

    #region GetStorageInfoAsync Tests

    [Fact]
    public async Task GetStorageInfoAsync_ShouldReturnValidStorageInfo()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        await _service.SaveAsync("info/test1.json", testData);
        await _service.SaveAsync("info/test2.json", testData);

        // Act
        var storageInfo = await _service.GetStorageInfoAsync();

        // Assert
        storageInfo.Should().NotBeNull();
        storageInfo.BaseDirectory.Should().Be(_testBaseDirectory);
        storageInfo.TotalFiles.Should().BeGreaterOrEqualTo(2);
        storageInfo.TotalSize.Should().BeGreaterThan(0);
        storageInfo.AvailableFreeSpace.Should().BeGreaterThan(0);
        storageInfo.TotalDiskSpace.Should().BeGreaterThan(0);
    }

    #endregion

    #region CleanupOldBackupsAsync Tests

    [Fact]
    public async Task CleanupOldBackupsAsync_WithOldBackups_ShouldCleanupSuccessfully()
    {
        // Arrange
        var testData = new TestModel { Id = 1, Name = "Test" };
        var filePath = "cleanup/test.json";

        // Create multiple backups
        for (int i = 0; i < 15; i++)
        {
            await _service.SaveAsync(filePath, testData, createBackup: true);
            await Task.Delay(10); // Ensure different timestamps
        }

        // Act
        var deletedCount = await _service.CleanupOldBackupsAsync(TimeSpan.FromDays(-1), maxCount: 5);

        // Assert
        deletedCount.Should().BeGreaterThan(0);

        // Verify cleanup
        var backupDir = Path.Combine(_testBaseDirectory, "backups");
        if (Directory.Exists(backupDir))
        {
            var remainingBackups = Directory.GetFiles(backupDir, "*test*");
            remainingBackups.Length.Should().BeLessOrEqualTo(5);
        }
    }

    [Fact]
    public async Task CleanupOldBackupsAsync_WithNoBackups_ShouldReturnZero()
    {
        // Act
        var deletedCount = await _service.CleanupOldBackupsAsync();

        // Assert
        deletedCount.Should().Be(0);
    }

    #endregion

    #region Encryption Tests

    [Fact]
    public async Task SaveAndLoad_WithEncryption_ShouldWorkCorrectly()
    {
        // Arrange
        var encryptionKey = new byte[32];
        new Random().NextBytes(encryptionKey);

        using var encryptedService = new JsonStorageService(_mockLogger.Object, _testBaseDirectory, true, encryptionKey);

        var testData = new TestModel { Id = 1, Name = "Encrypted Test", Value = 99.9 };
        var filePath = "encrypted/test.json";

        // Act
        var saveResult = await encryptedService.SaveAsync(filePath, testData);
        var loadedData = await encryptedService.LoadAsync<TestModel>(filePath);

        // Assert
        saveResult.Should().BeTrue();
        loadedData.Should().NotBeNull();
        loadedData!.Id.Should().Be(testData.Id);
        loadedData.Name.Should().Be(testData.Name);
        loadedData.Value.Should().Be(testData.Value);

        // Verify file content is encrypted (not plain JSON)
        var fullPath = Path.Combine(_testBaseDirectory, filePath);
        var fileContent = File.ReadAllText(fullPath);
        fileContent.Should().NotContain("Encrypted Test"); // Content should be encrypted
    }

    #endregion

    #region Concurrent Access Tests

    [Fact]
    public async Task SaveAsync_WithConcurrentAccess_ShouldHandleCorrectly()
    {
        // Arrange
        var filePath = "concurrent/test.json";
        var tasks = new List<Task<bool>>();

        // Act - Multiple concurrent saves
        for (int i = 0; i < 10; i++)
        {
            var data = new TestModel { Id = i, Name = $"Test {i}" };
            tasks.Add(_service.SaveAsync(filePath, data));
        }

        var results = await Task.WhenAll(tasks);

        // Assert
        results.Should().AllSatisfy(result => result.Should().BeTrue());

        // Verify final file contains valid data
        var finalData = await _service.LoadAsync<TestModel>(filePath);
        finalData.Should().NotBeNull();
    }

    #endregion

    #region Test Models

    public class TestModel
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public double Value { get; set; }
    }

    public class ComplexTestModel
    {
        public Guid Id { get; set; }
        public List<TestModel> Items { get; set; } = new();
        public Dictionary<string, object> Metadata { get; set; } = new();
    }

    #endregion

    #region Dispose

    public void Dispose()
    {
        if (_disposed)
            return;

        _service?.Dispose();

        if (Directory.Exists(_testBaseDirectory))
        {
            try
            {
                Directory.Delete(_testBaseDirectory, true);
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