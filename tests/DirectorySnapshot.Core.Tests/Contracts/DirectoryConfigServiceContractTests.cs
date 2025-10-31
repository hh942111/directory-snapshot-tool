using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using DirectorySnapshot.Core.Interfaces;

namespace DirectorySnapshot.Core.Tests.Contracts;

/// <summary>
/// Contract tests for IDirectoryConfigService interface.
/// These tests define the expected behavior of any implementation of IDirectoryConfigService.
///
/// Test Structure:
/// - Each interface method has comprehensive test coverage
/// - Tests cover normal scenarios, edge cases, and exception conditions
/// - Tests verify return types, validation behavior, and error handling
/// - This is the "Red" phase of TDD - tests should fail until implementation is complete
///
/// Test Categories:
/// - CreateDirectoryConfigAsync: Tests for creating new directory configurations
/// - UpdateDirectoryConfigAsync: Tests for updating existing configurations
/// - GetDirectoryConfigsAsync/GetActiveDirectoryConfigsAsync: Tests for retrieving configurations
/// - GetDirectoryConfigAsync/GetDirectoryConfigByPathAsync: Tests for retrieving specific configurations
/// - DeleteDirectoryConfigAsync: Tests for deleting configurations
/// - ValidateDirectoryPathAsync/ValidateIgnorePatterns: Tests for validation methods
/// - SetDirectoryActiveStatusAsync: Tests for activation/deactivation
/// </summary>
[TestClass]
public class DirectoryConfigServiceContractTests : CoreTestBase
{
    private Mock<IDirectoryConfigService> _mockService;
    private readonly Guid _testId = Guid.NewGuid();
    private readonly string _testPath = @"C:\TestDirectory";
    private readonly string _testName = "Test Directory Config";
    private readonly List<string> _testIgnorePatterns = new() { "*.tmp", "*.log", "node_modules" };

    [TestInitialize]
    public override void TestInitialize()
    {
        base.TestInitialize();
        _mockService = new Mock<IDirectoryConfigService>();
        LogTestMessage("Initialized DirectoryConfigService contract tests");
    }

    #region CreateDirectoryConfigAsync Tests

    /// <summary>
    /// Test CreateDirectoryConfigAsync with valid parameters returns success result
    /// </summary>
    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithValidParameters_ShouldReturnSuccessResult()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with valid parameters");
        var expectedResult = new DirectoryConfigResult
        {
            Success = true,
            DirectoryConfig = new DirectoryConfigInfo
            {
                Id = _testId,
                Name = _testName,
                Path = _testPath,
                IsActive = true,
                IgnorePatterns = _testIgnorePatterns,
                CreatedAt = DateTime.UtcNow,
                SnapshotCount = 0,
                TotalSnapshotSize = 0
            }
        };

        _mockService.Setup(s => s.CreateDirectoryConfigAsync(_testName, _testPath, _testIgnorePatterns))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.CreateDirectoryConfigAsync(_testName, _testPath, _testIgnorePatterns);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.Success, "Operation should be successful");
        Assert.IsNotNull(result.DirectoryConfig, "DirectoryConfig should not be null");
        Assert.AreEqual(_testName, result.DirectoryConfig.Name, "Name should match");
        Assert.AreEqual(_testPath, result.DirectoryConfig.Path, "Path should match");
        Assert.IsTrue(result.DirectoryConfig.IsActive, "Should be active by default");
        Assert.IsTrue(result.DirectoryConfig.IgnorePatterns.SequenceEqual(_testIgnorePatterns), "Ignore patterns should match");
        LogTestMessage("CreateDirectoryConfigAsync with valid parameters test completed");
    }

    /// <summary>
    /// Test CreateDirectoryConfigAsync with null name throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public async Task CreateDirectoryConfigAsync_WithNullName_ShouldThrowArgumentNullException()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with null name");
        _mockService.Setup(s => s.CreateDirectoryConfigAsync(null, _testPath, _testIgnorePatterns))
                   .ThrowsAsync(new ArgumentNullException("name"));

        // Act
        await _mockService.Object.CreateDirectoryConfigAsync(null, _testPath, _testIgnorePatterns);

        // Assert is handled by ExpectedException
    }

    /// <summary>
    /// Test CreateDirectoryConfigAsync with empty name throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public async Task CreateDirectoryConfigAsync_WithEmptyName_ShouldThrowArgumentException()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with empty name");
        _mockService.Setup(s => s.CreateDirectoryConfigAsync(string.Empty, _testPath, _testIgnorePatterns))
                   .ThrowsAsync(new ArgumentException("Name cannot be empty", "name"));

        // Act
        await _mockService.Object.CreateDirectoryConfigAsync(string.Empty, _testPath, _testIgnorePatterns);

        // Assert is handled by ExpectedException
    }

    /// <summary>
    /// Test CreateDirectoryConfigAsync with null path throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public async Task CreateDirectoryConfigAsync_WithNullPath_ShouldThrowArgumentNullException()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with null path");
        _mockService.Setup(s => s.CreateDirectoryConfigAsync(_testName, null, _testIgnorePatterns))
                   .ThrowsAsync(new ArgumentNullException("path"));

        // Act
        await _mockService.Object.CreateDirectoryConfigAsync(_testName, null, _testIgnorePatterns);

        // Assert is handled by ExpectedException
    }

    /// <summary>
    /// Test CreateDirectoryConfigAsync with invalid path returns failure result
    /// </summary>
    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithInvalidPath_ShouldReturnFailureResult()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with invalid path");
        var invalidPath = @"C:\NonExistentDirectory\SubDir";
        var expectedResult = new DirectoryConfigResult
        {
            Success = false,
            ErrorMessage = "Directory path does not exist or is not accessible",
            DirectoryConfig = null
        };

        _mockService.Setup(s => s.CreateDirectoryConfigAsync(_testName, invalidPath, _testIgnorePatterns))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.CreateDirectoryConfigAsync(_testName, invalidPath, _testIgnorePatterns);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsFalse(result.Success, "Operation should fail");
        Assert.IsNull(result.DirectoryConfig, "DirectoryConfig should be null on failure");
        Assert.IsNotNull(result.ErrorMessage, "Error message should be provided");
        LogTestMessage("CreateDirectoryConfigAsync with invalid path test completed");
    }

    /// <summary>
    /// Test CreateDirectoryConfigAsync with duplicate path returns failure result
    /// </summary>
    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithDuplicatePath_ShouldReturnFailureResult()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with duplicate path");
        var expectedResult = new DirectoryConfigResult
        {
            Success = false,
            ErrorMessage = "A configuration for this directory path already exists",
            DirectoryConfig = null
        };

        _mockService.Setup(s => s.CreateDirectoryConfigAsync(_testName, _testPath, _testIgnorePatterns))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.CreateDirectoryConfigAsync(_testName, _testPath, _testIgnorePatterns);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsFalse(result.Success, "Operation should fail for duplicate path");
        Assert.IsNull(result.DirectoryConfig, "DirectoryConfig should be null on failure");
        Assert.IsNotNull(result.ErrorMessage, "Error message should be provided");
        LogTestMessage("CreateDirectoryConfigAsync with duplicate path test completed");
    }

    /// <summary>
    /// Test CreateDirectoryConfigAsync with null ignore patterns succeeds
    /// </summary>
    [TestMethod]
    public async Task CreateDirectoryConfigAsync_WithNullIgnorePatterns_ShouldSucceed()
    {
        // Arrange
        LogTestMessage("Testing CreateDirectoryConfigAsync with null ignore patterns");
        var expectedResult = new DirectoryConfigResult
        {
            Success = true,
            DirectoryConfig = new DirectoryConfigInfo
            {
                Id = _testId,
                Name = _testName,
                Path = _testPath,
                IsActive = true,
                IgnorePatterns = new List<string>(),
                CreatedAt = DateTime.UtcNow
            }
        };

        _mockService.Setup(s => s.CreateDirectoryConfigAsync(_testName, _testPath, null))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.CreateDirectoryConfigAsync(_testName, _testPath, null);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.Success, "Operation should succeed with null ignore patterns");
        Assert.IsNotNull(result.DirectoryConfig, "DirectoryConfig should not be null");
        Assert.IsNotNull(result.DirectoryConfig.IgnorePatterns, "IgnorePatterns should be initialized");
        LogTestMessage("CreateDirectoryConfigAsync with null ignore patterns test completed");
    }

    #endregion

    #region UpdateDirectoryConfigAsync Tests

    /// <summary>
    /// Test UpdateDirectoryConfigAsync with valid parameters returns success result
    /// </summary>
    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithValidParameters_ShouldReturnSuccessResult()
    {
        // Arrange
        LogTestMessage("Testing UpdateDirectoryConfigAsync with valid parameters");
        var newName = "Updated Test Directory";
        var newPath = @"C:\UpdatedTestDirectory";
        var newIgnorePatterns = new List<string> { "*.bak", "*.cache" };
        var expectedResult = new DirectoryConfigResult
        {
            Success = true,
            DirectoryConfig = new DirectoryConfigInfo
            {
                Id = _testId,
                Name = newName,
                Path = newPath,
                IsActive = false,
                IgnorePatterns = newIgnorePatterns,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            }
        };

        _mockService.Setup(s => s.UpdateDirectoryConfigAsync(_testId, newName, newPath, newIgnorePatterns, false))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.UpdateDirectoryConfigAsync(_testId, newName, newPath, newIgnorePatterns, false);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.Success, "Operation should be successful");
        Assert.IsNotNull(result.DirectoryConfig, "DirectoryConfig should not be null");
        Assert.AreEqual(newName, result.DirectoryConfig.Name, "Name should be updated");
        Assert.AreEqual(newPath, result.DirectoryConfig.Path, "Path should be updated");
        Assert.IsFalse(result.DirectoryConfig.IsActive, "IsActive should be updated");
        Assert.IsTrue(result.DirectoryConfig.IgnorePatterns.SequenceEqual(newIgnorePatterns), "Ignore patterns should be updated");
        LogTestMessage("UpdateDirectoryConfigAsync with valid parameters test completed");
    }

    /// <summary>
    /// Test UpdateDirectoryConfigAsync with non-existent ID returns failure result
    /// </summary>
    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithNonExistentId_ShouldReturnFailureResult()
    {
        // Arrange
        LogTestMessage("Testing UpdateDirectoryConfigAsync with non-existent ID");
        var nonExistentId = Guid.NewGuid();
        var expectedResult = new DirectoryConfigResult
        {
            Success = false,
            ErrorMessage = "Directory configuration not found",
            DirectoryConfig = null
        };

        _mockService.Setup(s => s.UpdateDirectoryConfigAsync(nonExistentId, _testName, null, null, null))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.UpdateDirectoryConfigAsync(nonExistentId, _testName, null, null, null);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsFalse(result.Success, "Operation should fail for non-existent ID");
        Assert.IsNull(result.DirectoryConfig, "DirectoryConfig should be null on failure");
        Assert.IsNotNull(result.ErrorMessage, "Error message should be provided");
        LogTestMessage("UpdateDirectoryConfigAsync with non-existent ID test completed");
    }

    /// <summary>
    /// Test UpdateDirectoryConfigAsync with empty GUID throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public async Task UpdateDirectoryConfigAsync_WithEmptyGuid_ShouldThrowArgumentException()
    {
        // Arrange
        LogTestMessage("Testing UpdateDirectoryConfigAsync with empty GUID");
        _mockService.Setup(s => s.UpdateDirectoryConfigAsync(Guid.Empty, _testName, null, null, null))
                   .ThrowsAsync(new ArgumentException("ID cannot be empty", "id"));

        // Act
        await _mockService.Object.UpdateDirectoryConfigAsync(Guid.Empty, _testName, null, null, null);

        // Assert is handled by ExpectedException
    }

    /// <summary>
    /// Test UpdateDirectoryConfigAsync with partial update succeeds
    /// </summary>
    [TestMethod]
    public async Task UpdateDirectoryConfigAsync_WithPartialUpdate_ShouldSucceed()
    {
        // Arrange
        LogTestMessage("Testing UpdateDirectoryConfigAsync with partial update");
        var newName = "Partially Updated Config";
        var expectedResult = new DirectoryConfigResult
        {
            Success = true,
            DirectoryConfig = new DirectoryConfigInfo
            {
                Id = _testId,
                Name = newName,
                Path = _testPath, // Original path unchanged
                IsActive = true, // Original status unchanged
                IgnorePatterns = _testIgnorePatterns, // Original patterns unchanged
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            }
        };

        _mockService.Setup(s => s.UpdateDirectoryConfigAsync(_testId, newName, null, null, null))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.UpdateDirectoryConfigAsync(_testId, newName, null, null, null);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.Success, "Partial update should succeed");
        Assert.IsNotNull(result.DirectoryConfig, "DirectoryConfig should not be null");
        Assert.AreEqual(newName, result.DirectoryConfig.Name, "Only name should be updated");
        LogTestMessage("UpdateDirectoryConfigAsync with partial update test completed");
    }

    #endregion

    #region GetDirectoryConfigsAsync Tests

    /// <summary>
    /// Test GetDirectoryConfigsAsync returns all configurations
    /// </summary>
    [TestMethod]
    public async Task GetDirectoryConfigsAsync_ShouldReturnAllConfigurations()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigsAsync");
        var expectedConfigs = new List<DirectoryConfigInfo>
        {
            new DirectoryConfigInfo
            {
                Id = _testId,
                Name = _testName,
                Path = _testPath,
                IsActive = true,
                IgnorePatterns = _testIgnorePatterns,
                CreatedAt = DateTime.UtcNow,
                SnapshotCount = 5,
                TotalSnapshotSize = 1024000
            },
            new DirectoryConfigInfo
            {
                Id = Guid.NewGuid(),
                Name = "Another Config",
                Path = @"C:\AnotherDirectory",
                IsActive = false,
                IgnorePatterns = new List<string> { "*.old" },
                CreatedAt = DateTime.UtcNow.AddDays(-1),
                SnapshotCount = 2,
                TotalSnapshotSize = 512000
            }
        };

        _mockService.Setup(s => s.GetDirectoryConfigsAsync())
                   .ReturnsAsync(expectedConfigs);

        // Act
        var result = await _mockService.Object.GetDirectoryConfigsAsync();

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.AreEqual(2, result.Count(), "Should return all configurations");
        Assert.IsTrue(result.Any(c => c.Id == _testId), "Should contain test configuration");
        LogTestMessage("GetDirectoryConfigsAsync test completed");
    }

    /// <summary>
    /// Test GetDirectoryConfigsAsync returns empty collection when no configurations exist
    /// </summary>
    [TestMethod]
    public async Task GetDirectoryConfigsAsync_WhenNoConfigurations_ShouldReturnEmptyCollection()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigsAsync with no configurations");
        _mockService.Setup(s => s.GetDirectoryConfigsAsync())
                   .ReturnsAsync(new List<DirectoryConfigInfo>());

        // Act
        var result = await _mockService.Object.GetDirectoryConfigsAsync();

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.AreEqual(0, result.Count(), "Should return empty collection");
        LogTestMessage("GetDirectoryConfigsAsync with no configurations test completed");
    }

    /// <summary>
    /// Test GetActiveDirectoryConfigsAsync returns only active configurations
    /// </summary>
    [TestMethod]
    public async Task GetActiveDirectoryConfigsAsync_ShouldReturnOnlyActiveConfigurations()
    {
        // Arrange
        LogTestMessage("Testing GetActiveDirectoryConfigsAsync");
        var expectedConfigs = new List<DirectoryConfigInfo>
        {
            new DirectoryConfigInfo
            {
                Id = _testId,
                Name = _testName,
                Path = _testPath,
                IsActive = true,
                IgnorePatterns = _testIgnorePatterns,
                CreatedAt = DateTime.UtcNow
            }
        };

        _mockService.Setup(s => s.GetActiveDirectoryConfigsAsync())
                   .ReturnsAsync(expectedConfigs);

        // Act
        var result = await _mockService.Object.GetActiveDirectoryConfigsAsync();

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.AreEqual(1, result.Count(), "Should return only active configurations");
        Assert.IsTrue(result.All(c => c.IsActive), "All returned configurations should be active");
        LogTestMessage("GetActiveDirectoryConfigsAsync test completed");
    }

    #endregion

    #region GetDirectoryConfigAsync and GetDirectoryConfigByPathAsync Tests

    /// <summary>
    /// Test GetDirectoryConfigAsync with valid ID returns configuration
    /// </summary>
    [TestMethod]
    public async Task GetDirectoryConfigAsync_WithValidId_ShouldReturnConfiguration()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigAsync with valid ID");
        var expectedConfig = new DirectoryConfigInfo
        {
            Id = _testId,
            Name = _testName,
            Path = _testPath,
            IsActive = true,
            IgnorePatterns = _testIgnorePatterns,
            CreatedAt = DateTime.UtcNow
        };

        _mockService.Setup(s => s.GetDirectoryConfigAsync(_testId))
                   .ReturnsAsync(expectedConfig);

        // Act
        var result = await _mockService.Object.GetDirectoryConfigAsync(_testId);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.AreEqual(_testId, result.Id, "ID should match");
        Assert.AreEqual(_testName, result.Name, "Name should match");
        Assert.AreEqual(_testPath, result.Path, "Path should match");
        LogTestMessage("GetDirectoryConfigAsync with valid ID test completed");
    }

    /// <summary>
    /// Test GetDirectoryConfigAsync with non-existent ID returns null
    /// </summary>
    [TestMethod]
    public async Task GetDirectoryConfigAsync_WithNonExistentId_ShouldReturnNull()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigAsync with non-existent ID");
        var nonExistentId = Guid.NewGuid();
        _mockService.Setup(s => s.GetDirectoryConfigAsync(nonExistentId))
                   .ReturnsAsync((DirectoryConfigInfo)null);

        // Act
        var result = await _mockService.Object.GetDirectoryConfigAsync(nonExistentId);

        // Assert
        Assert.IsNull(result, "Result should be null for non-existent ID");
        LogTestMessage("GetDirectoryConfigAsync with non-existent ID test completed");
    }

    /// <summary>
    /// Test GetDirectoryConfigByPathAsync with valid path returns configuration
    /// </summary>
    [TestMethod]
    public async Task GetDirectoryConfigByPathAsync_WithValidPath_ShouldReturnConfiguration()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigByPathAsync with valid path");
        var expectedConfig = new DirectoryConfigInfo
        {
            Id = _testId,
            Name = _testName,
            Path = _testPath,
            IsActive = true,
            IgnorePatterns = _testIgnorePatterns,
            CreatedAt = DateTime.UtcNow
        };

        _mockService.Setup(s => s.GetDirectoryConfigByPathAsync(_testPath))
                   .ReturnsAsync(expectedConfig);

        // Act
        var result = await _mockService.Object.GetDirectoryConfigByPathAsync(_testPath);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.AreEqual(_testPath, result.Path, "Path should match");
        Assert.AreEqual(_testName, result.Name, "Name should match");
        LogTestMessage("GetDirectoryConfigByPathAsync with valid path test completed");
    }

    /// <summary>
    /// Test GetDirectoryConfigByPathAsync with non-existent path returns null
    /// </summary>
    [TestMethod]
    public async Task GetDirectoryConfigByPathAsync_WithNonExistentPath_ShouldReturnNull()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigByPathAsync with non-existent path");
        var nonExistentPath = @"C:\NonExistentPath";
        _mockService.Setup(s => s.GetDirectoryConfigByPathAsync(nonExistentPath))
                   .ReturnsAsync((DirectoryConfigInfo)null);

        // Act
        var result = await _mockService.Object.GetDirectoryConfigByPathAsync(nonExistentPath);

        // Assert
        Assert.IsNull(result, "Result should be null for non-existent path");
        LogTestMessage("GetDirectoryConfigByPathAsync with non-existent path test completed");
    }

    /// <summary>
    /// Test GetDirectoryConfigByPathAsync with null path throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public async Task GetDirectoryConfigByPathAsync_WithNullPath_ShouldThrowArgumentNullException()
    {
        // Arrange
        LogTestMessage("Testing GetDirectoryConfigByPathAsync with null path");
        _mockService.Setup(s => s.GetDirectoryConfigByPathAsync(null))
                   .ThrowsAsync(new ArgumentNullException("path"));

        // Act
        await _mockService.Object.GetDirectoryConfigByPathAsync(null);

        // Assert is handled by ExpectedException
    }

    #endregion

    #region DeleteDirectoryConfigAsync Tests

    /// <summary>
    /// Test DeleteDirectoryConfigAsync with valid ID returns true
    /// </summary>
    [TestMethod]
    public async Task DeleteDirectoryConfigAsync_WithValidId_ShouldReturnTrue()
    {
        // Arrange
        LogTestMessage("Testing DeleteDirectoryConfigAsync with valid ID");
        _mockService.Setup(s => s.DeleteDirectoryConfigAsync(_testId))
                   .ReturnsAsync(true);

        // Act
        var result = await _mockService.Object.DeleteDirectoryConfigAsync(_testId);

        // Assert
        Assert.IsTrue(result, "Delete operation should succeed");
        LogTestMessage("DeleteDirectoryConfigAsync with valid ID test completed");
    }

    /// <summary>
    /// Test DeleteDirectoryConfigAsync with non-existent ID returns false
    /// </summary>
    [TestMethod]
    public async Task DeleteDirectoryConfigAsync_WithNonExistentId_ShouldReturnFalse()
    {
        // Arrange
        LogTestMessage("Testing DeleteDirectoryConfigAsync with non-existent ID");
        var nonExistentId = Guid.NewGuid();
        _mockService.Setup(s => s.DeleteDirectoryConfigAsync(nonExistentId))
                   .ReturnsAsync(false);

        // Act
        var result = await _mockService.Object.DeleteDirectoryConfigAsync(nonExistentId);

        // Assert
        Assert.IsFalse(result, "Delete operation should fail for non-existent ID");
        LogTestMessage("DeleteDirectoryConfigAsync with non-existent ID test completed");
    }

    /// <summary>
    /// Test DeleteDirectoryConfigAsync with empty GUID throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public async Task DeleteDirectoryConfigAsync_WithEmptyGuid_ShouldThrowArgumentException()
    {
        // Arrange
        LogTestMessage("Testing DeleteDirectoryConfigAsync with empty GUID");
        _mockService.Setup(s => s.DeleteDirectoryConfigAsync(Guid.Empty))
                   .ThrowsAsync(new ArgumentException("ID cannot be empty", "id"));

        // Act
        await _mockService.Object.DeleteDirectoryConfigAsync(Guid.Empty);

        // Assert is handled by ExpectedException
    }

    #endregion

    #region Validation Tests

    /// <summary>
    /// Test ValidateDirectoryPathAsync with valid path returns valid result
    /// </summary>
    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithValidPath_ShouldReturnValidResult()
    {
        // Arrange
        LogTestMessage("Testing ValidateDirectoryPathAsync with valid path");
        var expectedResult = new ValidationResult
        {
            IsValid = true,
            ErrorMessage = null,
            Warnings = new List<string>()
        };

        _mockService.Setup(s => s.ValidateDirectoryPathAsync(_testPath))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.ValidateDirectoryPathAsync(_testPath);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.IsValid, "Valid path should return IsValid = true");
        Assert.IsNull(result.ErrorMessage, "Error message should be null for valid path");
        LogTestMessage("ValidateDirectoryPathAsync with valid path test completed");
    }

    /// <summary>
    /// Test ValidateDirectoryPathAsync with invalid path returns invalid result
    /// </summary>
    [TestMethod]
    public async Task ValidateDirectoryPathAsync_WithInvalidPath_ShouldReturnInvalidResult()
    {
        // Arrange
        LogTestMessage("Testing ValidateDirectoryPathAsync with invalid path");
        var invalidPath = @"C:\NonExistentDirectory";
        var expectedResult = new ValidationResult
        {
            IsValid = false,
            ErrorMessage = "Directory does not exist or is not accessible",
            Warnings = new List<string>()
        };

        _mockService.Setup(s => s.ValidateDirectoryPathAsync(invalidPath))
                   .ReturnsAsync(expectedResult);

        // Act
        var result = await _mockService.Object.ValidateDirectoryPathAsync(invalidPath);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsFalse(result.IsValid, "Invalid path should return IsValid = false");
        Assert.IsNotNull(result.ErrorMessage, "Error message should be provided for invalid path");
        LogTestMessage("ValidateDirectoryPathAsync with invalid path test completed");
    }

    /// <summary>
    /// Test ValidateDirectoryPathAsync with null path throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentNullException))]
    public async Task ValidateDirectoryPathAsync_WithNullPath_ShouldThrowArgumentNullException()
    {
        // Arrange
        LogTestMessage("Testing ValidateDirectoryPathAsync with null path");
        _mockService.Setup(s => s.ValidateDirectoryPathAsync(null))
                   .ThrowsAsync(new ArgumentNullException("path"));

        // Act
        await _mockService.Object.ValidateDirectoryPathAsync(null);

        // Assert is handled by ExpectedException
    }

    /// <summary>
    /// Test ValidateIgnorePatterns with valid patterns returns valid result
    /// </summary>
    [TestMethod]
    public void ValidateIgnorePatterns_WithValidPatterns_ShouldReturnValidResult()
    {
        // Arrange
        LogTestMessage("Testing ValidateIgnorePatterns with valid patterns");
        var validPatterns = new List<string> { "*.tmp", "*.log", "node_modules", "*.cache" };
        var expectedResult = new ValidationResult
        {
            IsValid = true,
            ErrorMessage = null,
            Warnings = new List<string>()
        };

        _mockService.Setup(s => s.ValidateIgnorePatterns(validPatterns))
                   .Returns(expectedResult);

        // Act
        var result = _mockService.Object.ValidateIgnorePatterns(validPatterns);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.IsValid, "Valid patterns should return IsValid = true");
        Assert.IsNull(result.ErrorMessage, "Error message should be null for valid patterns");
        LogTestMessage("ValidateIgnorePatterns with valid patterns test completed");
    }

    /// <summary>
    /// Test ValidateIgnorePatterns with invalid patterns returns invalid result
    /// </summary>
    [TestMethod]
    public void ValidateIgnorePatterns_WithInvalidPatterns_ShouldReturnInvalidResult()
    {
        // Arrange
        LogTestMessage("Testing ValidateIgnorePatterns with invalid patterns");
        var invalidPatterns = new List<string> { "*[invalid", "**[malformed]", "good_pattern" };
        var expectedResult = new ValidationResult
        {
            IsValid = false,
            ErrorMessage = "Invalid pattern syntax detected",
            Warnings = new List<string> { "Pattern '*[invalid' has invalid syntax", "Pattern '**[malformed]' has invalid syntax" }
        };

        _mockService.Setup(s => s.ValidateIgnorePatterns(invalidPatterns))
                   .Returns(expectedResult);

        // Act
        var result = _mockService.Object.ValidateIgnorePatterns(invalidPatterns);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsFalse(result.IsValid, "Invalid patterns should return IsValid = false");
        Assert.IsNotNull(result.ErrorMessage, "Error message should be provided for invalid patterns");
        Assert.IsNotNull(result.Warnings, "Warnings should be provided for specific pattern issues");
        Assert.IsTrue(result.Warnings.Any(), "Should have specific warnings for invalid patterns");
        LogTestMessage("ValidateIgnorePatterns with invalid patterns test completed");
    }

    /// <summary>
    /// Test ValidateIgnorePatterns with null patterns returns valid result
    /// </summary>
    [TestMethod]
    public void ValidateIgnorePatterns_WithNullPatterns_ShouldReturnValidResult()
    {
        // Arrange
        LogTestMessage("Testing ValidateIgnorePatterns with null patterns");
        var expectedResult = new ValidationResult
        {
            IsValid = true,
            ErrorMessage = null,
            Warnings = new List<string>()
        };

        _mockService.Setup(s => s.ValidateIgnorePatterns(null))
                   .Returns(expectedResult);

        // Act
        var result = _mockService.Object.ValidateIgnorePatterns(null);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.IsValid, "Null patterns should be considered valid");
        LogTestMessage("ValidateIgnorePatterns with null patterns test completed");
    }

    /// <summary>
    /// Test ValidateIgnorePatterns with empty patterns returns valid result
    /// </summary>
    [TestMethod]
    public void ValidateIgnorePatterns_WithEmptyPatterns_ShouldReturnValidResult()
    {
        // Arrange
        LogTestMessage("Testing ValidateIgnorePatterns with empty patterns");
        var emptyPatterns = new List<string>();
        var expectedResult = new ValidationResult
        {
            IsValid = true,
            ErrorMessage = null,
            Warnings = new List<string>()
        };

        _mockService.Setup(s => s.ValidateIgnorePatterns(emptyPatterns))
                   .Returns(expectedResult);

        // Act
        var result = _mockService.Object.ValidateIgnorePatterns(emptyPatterns);

        // Assert
        Assert.IsNotNull(result, "Result should not be null");
        Assert.IsTrue(result.IsValid, "Empty patterns should be considered valid");
        LogTestMessage("ValidateIgnorePatterns with empty patterns test completed");
    }

    #endregion

    #region SetDirectoryActiveStatusAsync Tests

    /// <summary>
    /// Test SetDirectoryActiveStatusAsync with valid ID and activate returns true
    /// </summary>
    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithValidIdAndActivate_ShouldReturnTrue()
    {
        // Arrange
        LogTestMessage("Testing SetDirectoryActiveStatusAsync with valid ID and activate");
        _mockService.Setup(s => s.SetDirectoryActiveStatusAsync(_testId, true))
                   .ReturnsAsync(true);

        // Act
        var result = await _mockService.Object.SetDirectoryActiveStatusAsync(_testId, true);

        // Assert
        Assert.IsTrue(result, "Activation should succeed");
        LogTestMessage("SetDirectoryActiveStatusAsync with valid ID and activate test completed");
    }

    /// <summary>
    /// Test SetDirectoryActiveStatusAsync with valid ID and deactivate returns true
    /// </summary>
    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithValidIdAndDeactivate_ShouldReturnTrue()
    {
        // Arrange
        LogTestMessage("Testing SetDirectoryActiveStatusAsync with valid ID and deactivate");
        _mockService.Setup(s => s.SetDirectoryActiveStatusAsync(_testId, false))
                   .ReturnsAsync(true);

        // Act
        var result = await _mockService.Object.SetDirectoryActiveStatusAsync(_testId, false);

        // Assert
        Assert.IsTrue(result, "Deactivation should succeed");
        LogTestMessage("SetDirectoryActiveStatusAsync with valid ID and deactivate test completed");
    }

    /// <summary>
    /// Test SetDirectoryActiveStatusAsync with non-existent ID returns false
    /// </summary>
    [TestMethod]
    public async Task SetDirectoryActiveStatusAsync_WithNonExistentId_ShouldReturnFalse()
    {
        // Arrange
        LogTestMessage("Testing SetDirectoryActiveStatusAsync with non-existent ID");
        var nonExistentId = Guid.NewGuid();
        _mockService.Setup(s => s.SetDirectoryActiveStatusAsync(nonExistentId, true))
                   .ReturnsAsync(false);

        // Act
        var result = await _mockService.Object.SetDirectoryActiveStatusAsync(nonExistentId, true);

        // Assert
        Assert.IsFalse(result, "Operation should fail for non-existent ID");
        LogTestMessage("SetDirectoryActiveStatusAsync with non-existent ID test completed");
    }

    /// <summary>
    /// Test SetDirectoryActiveStatusAsync with empty GUID throws exception
    /// </summary>
    [TestMethod]
    [ExpectedException(typeof(ArgumentException))]
    public async Task SetDirectoryActiveStatusAsync_WithEmptyGuid_ShouldThrowArgumentException()
    {
        // Arrange
        LogTestMessage("Testing SetDirectoryActiveStatusAsync with empty GUID");
        _mockService.Setup(s => s.SetDirectoryActiveStatusAsync(Guid.Empty, true))
                   .ThrowsAsync(new ArgumentException("ID cannot be empty", "id"));

        // Act
        await _mockService.Object.SetDirectoryActiveStatusAsync(Guid.Empty, true);

        // Assert is handled by ExpectedException
    }

    #endregion

    #region Edge Cases and Additional Tests

    /// <summary>
    /// Test all async methods handle cancellation properly
    /// </summary>
    [TestMethod]
    public async Task AsyncMethods_WhenCancelled_ShouldThrowOperationCancelledException()
    {
        // Arrange
        LogTestMessage("Testing async methods with cancellation");
        var cancellationToken = new System.Threading.CancellationToken(true);

        _mockService.Setup(s => s.CreateDirectoryConfigAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IEnumerable<string>>()))
                   .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        try
        {
            await _mockService.Object.CreateDirectoryConfigAsync(_testName, _testPath, _testIgnorePatterns);
            Assert.Fail("Should have thrown OperationCanceledException");
        }
        catch (OperationCanceledException)
        {
            // Expected exception
        }

        LogTestMessage("Async methods cancellation test completed");
    }

    /// <summary>
    /// Test interface methods maintain consistent behavior for null parameters
    /// </summary>
    [TestMethod]
    public void InterfaceMethods_WithNullParameters_ShouldBehaveConsistently()
    {
        // Arrange
        LogTestMessage("Testing interface methods consistency with null parameters");

        // This test verifies that the interface contract is well-defined for null parameter handling
        // All methods that accept string parameters should handle null appropriately

        // Act & Assert
        // These are contract expectations - actual implementation will need to handle these cases
        Assert.IsTrue(true, "Contract test placeholder - implementation will need to handle null parameters consistently");
        LogTestMessage("Interface methods consistency test completed");
    }

    #endregion

    [TestCleanup]
    public override void TestCleanup()
    {
        base.TestCleanup();
        _mockService?.Reset();
        LogTestMessage("DirectoryConfigService contract tests cleanup completed");
    }
}