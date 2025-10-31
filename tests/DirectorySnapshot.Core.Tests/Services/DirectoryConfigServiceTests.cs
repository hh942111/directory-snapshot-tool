using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Models;
using DirectorySnapshot.Core.Services;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace DirectorySnapshot.Core.Tests.Services;

/// <summary>
/// Comprehensive unit tests for DirectoryConfigService
/// </summary>
[TestClass]
public class DirectoryConfigServiceTests : IDisposable
{
    public TestContext? TestContext { get; set; }
    private readonly Mock<ILogger<DirectoryConfigService>> _mockLogger;
    private readonly string _testConfigFilePath;
    private readonly string _testDirectoryPath;
    private DirectoryConfigService _service;
    private bool _disposed;

    public DirectoryConfigServiceTests()
    {
        _mockLogger = new Mock<ILogger<DirectoryConfigService>>();

        // Setup test paths
        var tempPath = Path.GetTempPath();
        var testGuid = Guid.NewGuid().ToString();
        _testConfigFilePath = Path.Combine(tempPath, "DirectoryConfigServiceTests", testGuid, "test-config.json");
        _testDirectoryPath = Path.Combine(tempPath, "DirectoryConfigServiceTests", testGuid, "testdir");

        // Ensure test directory exists
        Directory.CreateDirectory(_testDirectoryPath);
        Directory.CreateDirectory(Path.GetDirectoryName(_testConfigFilePath)!);

        // Create service instance
        _service = new DirectoryConfigService(_mockLogger.Object, _testConfigFilePath);
    }

    #region Constructor Tests

    [TestMethod]
    public void Constructor_WithValidLogger_ShouldInitializeSuccessfully()
    {
        // Arrange & Act
        var service = new DirectoryConfigService(_mockLogger.Object);

        // Assert
        service.Should().NotBeNull();
    }

    [TestMethod]
    public void Constructor_WithNullLogger_ShouldThrowArgumentNullException()
    {
        // Arrange, Act & Assert
        Assert.ThrowsException<ArgumentNullException>(() => new DirectoryConfigService(null!));
    }

    [TestMethod]
    public void Constructor_WithCustomConfigFilePath_ShouldUseCustomPath()
    {
        // Arrange & Act
        var service = new DirectoryConfigService(_mockLogger.Object, _testConfigFilePath);

        // Assert
        service.Should().NotBeNull();
    }

    #endregion

    #region CreateDirectoryConfigAsync Tests

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithValidInputs_ShouldCreateSuccessfully()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;
        var ignorePatterns = new[] { "*.tmp", "*.log" };

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path, ignorePatterns);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeTrue();
        result.DirectoryConfig.Should().NotBeNull();
        result.DirectoryConfig!.Name.Should().Be(name);
        result.DirectoryConfig.Path.Should().Be(Path.GetFullPath(path));
        result.DirectoryConfig.IgnorePatterns.Should().BeEquivalentTo(ignorePatterns);
        result.DirectoryConfig.IsActive.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithNullName_ShouldReturnFailure()
    {
        // Arrange
        string name = null!;
        var path = _testDirectoryPath;

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory name cannot be null or empty.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithEmptyName_ShouldReturnFailure()
    {
        // Arrange
        var name = "";
        var path = _testDirectoryPath;

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory name cannot be null or empty.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithWhitespaceName_ShouldReturnFailure()
    {
        // Arrange
        var name = "   ";
        var path = _testDirectoryPath;

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory name cannot be null or empty.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithNullPath_ShouldReturnFailure()
    {
        // Arrange
        var name = "Test Directory";
        string path = null!;

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory path cannot be null or empty.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithEmptyPath_ShouldReturnFailure()
    {
        // Arrange
        var name = "Test Directory";
        var path = "";

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory path cannot be null or empty.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithNonExistentPath_ShouldReturnFailure()
    {
        // Arrange
        var name = "Test Directory";
        var path = Path.Combine(_testDirectoryPath, "nonexistent");

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().StartWith("Invalid directory path:");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithDuplicatePath_ShouldReturnFailure()
    {
        // Arrange
        var name1 = "Test Directory 1";
        var name2 = "Test Directory 2";
        var path = _testDirectoryPath;

        // Create first configuration
        await _service.CreateDirectoryConfigAsync(name1, path);

        // Act - Try to create second configuration with same path
        var result = await _service.CreateDirectoryConfigAsync(name2, path);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("already exists");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithInvalidIgnorePatterns_ShouldReturnFailure()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;
        var invalidPatterns = new[] { "", "   " }; // Empty and whitespace patterns

        // Act
        var result = await _service.CreateDirectoryConfigAsync(name, path, invalidPatterns);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().StartWith("Invalid ignore patterns:");
        result.DirectoryConfig.Should().BeNull();
    }

    #endregion

    #region UpdateDirectoryConfigAsync Tests

    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithValidChanges_ShouldUpdateSuccessfully()
    {
        // Arrange
        var originalName = "Original Name";
        var updatedName = "Updated Name";
        var path = _testDirectoryPath;

        var createResult = await _service.CreateDirectoryConfigAsync(originalName, path);
        var configId = createResult.DirectoryConfig!.Id;

        // Act
        var updateResult = await _service.UpdateDirectoryConfigAsync(configId, name: updatedName);

        // Assert
        updateResult.Should().NotBeNull();
        updateResult.Success.Should().BeTrue();
        updateResult.DirectoryConfig.Should().NotBeNull();
        updateResult.DirectoryConfig!.Name.Should().Be(updatedName);
        updateResult.DirectoryConfig.Id.Should().Be(configId);
        updateResult.ErrorMessage.Should().BeNull();
    }

    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithEmptyId_ShouldReturnFailure()
    {
        // Arrange
        var configId = Guid.Empty;
        var newName = "Updated Name";

        // Act
        var result = await _service.UpdateDirectoryConfigAsync(configId, name: newName);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("Configuration ID cannot be empty.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithNonExistentId_ShouldReturnFailure()
    {
        // Arrange
        var configId = Guid.NewGuid();
        var newName = "Updated Name";

        // Act
        var result = await _service.UpdateDirectoryConfigAsync(configId, name: newName);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be($"Configuration with ID {configId} not found.");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithDuplicatePath_ShouldReturnFailure()
    {
        // Arrange
        var testDir1 = Path.Combine(_testDirectoryPath, "dir1");
        var testDir2 = Path.Combine(_testDirectoryPath, "dir2");
        Directory.CreateDirectory(testDir1);
        Directory.CreateDirectory(testDir2);

        var config1 = await _service.CreateDirectoryConfigAsync("Config 1", testDir1);
        var config2 = await _service.CreateDirectoryConfigAsync("Config 2", testDir2);

        // Act - Try to update config2 to use the same path as config1
        var result = await _service.UpdateDirectoryConfigAsync(config2.DirectoryConfig!.Id, path: testDir1);

        // Assert
        result.Should().NotBeNull();
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("already exists");
        result.DirectoryConfig.Should().BeNull();
    }

    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithNewIgnorePatterns_ShouldUpdateSuccessfully()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;
        var originalPatterns = new[] { "*.tmp" };
        var newPatterns = new[] { "*.tmp", "*.log", "*.bak" };

        var createResult = await _service.CreateDirectoryConfigAsync(name, path, originalPatterns);
        var configId = createResult.DirectoryConfig!.Id;

        // Act
        var updateResult = await _service.UpdateDirectoryConfigAsync(configId, ignorePatterns: newPatterns);

        // Assert
        updateResult.Should().NotBeNull();
        updateResult.Success.Should().BeTrue();
        updateResult.DirectoryConfig.Should().NotBeNull();
        updateResult.DirectoryConfig!.IgnorePatterns.Should().BeEquivalentTo(newPatterns);
    }

    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithActiveStatusChange_ShouldUpdateSuccessfully()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;

        var createResult = await _service.CreateDirectoryConfigAsync(name, path);
        var configId = createResult.DirectoryConfig!.Id;

        // Act
        var updateResult = await _service.UpdateDirectoryConfigAsync(configId, isActive: false);

        // Assert
        updateResult.Should().NotBeNull();
        updateResult.Success.Should().BeTrue();
        updateResult.DirectoryConfig.Should().NotBeNull();
        updateResult.DirectoryConfig!.IsActive.Should().BeFalse();
    }

    #endregion

    #region GetDirectoryConfigsAsync Tests

    [TestMethod]
    public async Task GetDirectoryConfigsAsync_WithNoConfigurations_ShouldReturnEmptyList()
    {
        // Act
        var configs = await _service.GetDirectoryConfigsAsync();

        // Assert
        configs.Should().NotBeNull();
        configs.Should().BeEmpty();
    }

    [TestMethod]
    public async Task GetDirectoryConfigsAsync_WithExistingConfigurations_ShouldReturnAllConfigurations()
    {
        // Arrange
        var testDir1 = Path.Combine(_testDirectoryPath, "dir1");
        var testDir2 = Path.Combine(_testDirectoryPath, "dir2");
        Directory.CreateDirectory(testDir1);
        Directory.CreateDirectory(testDir2);

        await _service.CreateDirectoryConfigAsync("Config 1", testDir1);
        await _service.CreateDirectoryConfigAsync("Config 2", testDir2);

        // Act
        var configs = await _service.GetDirectoryConfigsAsync();

        // Assert
        configs.Should().NotBeNull();
        configs.Should().HaveCount(2);
        configs.Select(c => c.Name).Should().Contain("Config 1", "Config 2");
    }

    #endregion

    #region GetActiveDirectoryConfigsAsync Tests

    [TestMethod]
    public async Task GetActiveDirectoryConfigsAsync_WithMixedActiveStatus_ShouldReturnOnlyActiveConfigurations()
    {
        // Arrange
        var testDir1 = Path.Combine(_testDirectoryPath, "dir1");
        var testDir2 = Path.Combine(_testDirectoryPath, "dir2");
        var testDir3 = Path.Combine(_testDirectoryPath, "dir3");
        Directory.CreateDirectory(testDir1);
        Directory.CreateDirectory(testDir2);
        Directory.CreateDirectory(testDir3);

        var config1 = await _service.CreateDirectoryConfigAsync("Active Config 1", testDir1);
        var config2 = await _service.CreateDirectoryConfigAsync("Inactive Config", testDir2);
        var config3 = await _service.CreateDirectoryConfigAsync("Active Config 2", testDir3);

        // Deactivate config2
        await _service.UpdateDirectoryConfigAsync(config2.DirectoryConfig!.Id, isActive: false);

        // Act
        var activeConfigs = await _service.GetActiveDirectoryConfigsAsync();

        // Assert
        activeConfigs.Should().NotBeNull();
        activeConfigs.Should().HaveCount(2);
        activeConfigs.All(c => c.IsActive).Should().BeTrue();
        activeConfigs.Select(c => c.Name).Should().Contain("Active Config 1", "Active Config 2");
    }

    #endregion

    #region GetDirectoryConfigAsync Tests

    [TestMethod]
    public async Task GetDirectoryConfigAsync_WithValidId_ShouldReturnConfiguration()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;

        var createResult = await _service.CreateDirectoryConfigAsync(name, path);
        var configId = createResult.DirectoryConfig!.Id;

        // Act
        var config = await _service.GetDirectoryConfigAsync(configId);

        // Assert
        config.Should().NotBeNull();
        config!.Id.Should().Be(configId);
        config.Name.Should().Be(name);
    }

    [TestMethod]
    public async Task GetDirectoryConfigAsync_WithEmptyId_ShouldReturnNull()
    {
        // Arrange
        var configId = Guid.Empty;

        // Act
        var config = await _service.GetDirectoryConfigAsync(configId);

        // Assert
        config.Should().BeNull();
    }

    [TestMethod]
    public async Task GetDirectoryConfigAsync_WithNonExistentId_ShouldReturnNull()
    {
        // Arrange
        var configId = Guid.NewGuid();

        // Act
        var config = await _service.GetDirectoryConfigAsync(configId);

        // Assert
        config.Should().BeNull();
    }

    #endregion

    #region GetDirectoryConfigByPathAsync Tests

    [TestMethod]
    public async Task GetDirectoryConfigByPathAsync_WithValidPath_ShouldReturnConfiguration()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;

        await _service.CreateDirectoryConfigAsync(name, path);

        // Act
        var config = await _service.GetDirectoryConfigByPathAsync(path);

        // Assert
        config.Should().NotBeNull();
        config!.Path.Should().Be(Path.GetFullPath(path));
        config.Name.Should().Be(name);
    }

    [TestMethod]
    public async Task GetDirectoryConfigByPathAsync_WithNullPath_ShouldReturnNull()
    {
        // Arrange
        string path = null!;

        // Act
        var config = await _service.GetDirectoryConfigByPathAsync(path);

        // Assert
        config.Should().BeNull();
    }

    [TestMethod]
    public async Task GetDirectoryConfigByPathAsync_WithEmptyPath_ShouldReturnNull()
    {
        // Arrange
        var path = "";

        // Act
        var config = await _service.GetDirectoryConfigByPathAsync(path);

        // Assert
        config.Should().BeNull();
    }

    [TestMethod]
    public async Task GetDirectoryConfigByPathAsync_WithNonExistentPath_ShouldReturnNull()
    {
        // Arrange
        var path = Path.Combine(_testDirectoryPath, "nonexistent");

        // Act
        var config = await _service.GetDirectoryConfigByPathAsync(path);

        // Assert
        config.Should().BeNull();
    }

    #endregion

    #region DeleteDirectoryConfigAsync Tests

    [TestMethod]
    public async Task DeleteDirectoryConfigAsync_WithValidId_ShouldDeleteSuccessfully()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;

        var createResult = await _service.CreateDirectoryConfigAsync(name, path);
        var configId = createResult.DirectoryConfig!.Id;

        // Act
        var deleteResult = await _service.DeleteDirectoryConfigAsync(configId);

        // Assert
        deleteResult.Should().BeTrue();

        // Verify configuration is deleted
        var config = await _service.GetDirectoryConfigAsync(configId);
        config.Should().BeNull();
    }

    [TestMethod]
    public async Task DeleteDirectoryConfigAsync_WithEmptyId_ShouldReturnFalse()
    {
        // Arrange
        var configId = Guid.Empty;

        // Act
        var result = await _service.DeleteDirectoryConfigAsync(configId);

        // Assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public async Task DeleteDirectoryConfigAsync_WithNonExistentId_ShouldReturnFalse()
    {
        // Arrange
        var configId = Guid.NewGuid();

        // Act
        var result = await _service.DeleteDirectoryConfigAsync(configId);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region ValidateDirectoryPathAsync Tests

    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithValidPath_ShouldReturnValid()
    {
        // Arrange
        var path = _testDirectoryPath;

        // Act
        var result = await _service.ValidateDirectoryPathAsync(path);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithNullPath_ShouldReturnInvalid()
    {
        // Arrange
        string path = null!;

        // Act
        var result = await _service.ValidateDirectoryPathAsync(path);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory path cannot be null or empty.");
    }

    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithEmptyPath_ShouldReturnInvalid()
    {
        // Arrange
        var path = "";

        // Act
        var result = await _service.ValidateDirectoryPathAsync(path);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory path cannot be null or empty.");
    }

    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithNonExistentPath_ShouldReturnInvalid()
    {
        // Arrange
        var path = Path.Combine(_testDirectoryPath, "nonexistent");

        // Act
        var result = await _service.ValidateDirectoryPathAsync(path);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("does not exist");
    }

    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithRelativePath_ShouldReturnInvalid()
    {
        // Arrange
        var path = "relative/path";

        // Act
        var result = await _service.ValidateDirectoryPathAsync(path);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Be("Directory path must be absolute.");
    }

    #endregion

    #region ValidateIgnorePatterns Tests

    [TestMethod]
    public void ValidateIgnorePatterns_WithValidPatterns_ShouldReturnValid()
    {
        // Arrange
        var patterns = new[] { "*.tmp", "*.log", "node_modules/**" };

        // Act
        var result = _service.ValidateIgnorePatterns(patterns);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [TestMethod]
    public void ValidateIgnorePatterns_WithNullPatterns_ShouldReturnValid()
    {
        // Arrange
        IEnumerable<string> patterns = null!;

        // Act
        var result = _service.ValidateIgnorePatterns(patterns);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
    }

    [TestMethod]
    public void ValidateIgnorePatterns_WithEmptyPatterns_ShouldReturnValid()
    {
        // Arrange
        var patterns = new string[0];

        // Act
        var result = _service.ValidateIgnorePatterns(patterns);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
    }

    [TestMethod]
    public void ValidateIgnorePatterns_WithEmptyStringPattern_ShouldReturnInvalid()
    {
        // Arrange
        var patterns = new[] { "", "*.tmp" };

        // Act
        var result = _service.ValidateIgnorePatterns(patterns);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("(empty pattern)");
    }

    [TestMethod]
    public void ValidateIgnorePatterns_WithWhitespacePattern_ShouldReturnInvalid()
    {
        // Arrange
        var patterns = new[] { "   ", "*.tmp" };

        // Act
        var result = _service.ValidateIgnorePatterns(patterns);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("(empty pattern)");
    }

    [TestMethod]
    public void ValidateIgnorePatterns_WithGlobalPattern_ShouldReturnValidWithWarning()
    {
        // Arrange
        var patterns = new[] { "*", "*.tmp" };

        // Act
        var result = _service.ValidateIgnorePatterns(patterns);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.Warnings.Should().NotBeEmpty();
        result.Warnings.Should().Contain(w => w.Contains("will ignore all files"));
    }

    #endregion

    #region SetDirectoryActiveStatusAsync Tests

    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithValidIdAndNewStatus_ShouldUpdateSuccessfully()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;

        var createResult = await _service.CreateDirectoryConfigAsync(name, path);
        var configId = createResult.DirectoryConfig!.Id;

        // Act
        var result = await _service.SetDirectoryActiveStatusAsync(configId, false);

        // Assert
        result.Should().BeTrue();

        // Verify status was updated
        var config = await _service.GetDirectoryConfigAsync(configId);
        config!.IsActive.Should().BeFalse();
    }

    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithEmptyId_ShouldReturnFalse()
    {
        // Arrange
        var configId = Guid.Empty;

        // Act
        var result = await _service.SetDirectoryActiveStatusAsync(configId, false);

        // Assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithNonExistentId_ShouldReturnFalse()
    {
        // Arrange
        var configId = Guid.NewGuid();

        // Act
        var result = await _service.SetDirectoryActiveStatusAsync(configId, false);

        // Assert
        result.Should().BeFalse();
    }

    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithSameStatus_ShouldReturnTrue()
    {
        // Arrange
        var name = "Test Directory";
        var path = _testDirectoryPath;

        var createResult = await _service.CreateDirectoryConfigAsync(name, path);
        var configId = createResult.DirectoryConfig!.Id;

        // Act - Set to the same status (true)
        var result = await _service.SetDirectoryActiveStatusAsync(configId, true);

        // Assert
        result.Should().BeTrue();
    }

    #endregion

    #region Dispose

    public void Dispose()
    {
        if (_disposed)
            return;

        _service?.Dispose();

        // Clean up test files
        var testRootDir = Path.GetDirectoryName(Path.GetDirectoryName(_testConfigFilePath));
        if (!string.IsNullOrEmpty(testRootDir) && Directory.Exists(testRootDir))
        {
            try
            {
                Directory.Delete(testRootDir, true);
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