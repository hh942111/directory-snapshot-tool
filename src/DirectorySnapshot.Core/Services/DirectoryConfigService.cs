// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License.

using System.Text.Json;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Core.Models;
using Microsoft.Extensions.FileSystemGlobbing;
using Microsoft.Extensions.Logging;
using InterfaceValidationResult = DirectorySnapshot.Core.Interfaces.ValidationResult;

namespace DirectorySnapshot.Core.Services;

/// <summary>
/// Service for managing directory configurations with JSON persistence and comprehensive validation.
/// Implements the complete IDirectoryConfigService contract with robust error handling and logging.
/// </summary>
public sealed class DirectoryConfigService : IDirectoryConfigService, IDisposable
{
    private readonly ILogger<DirectoryConfigService> _logger;
    private readonly string _configFilePath;
    private readonly SemaphoreSlim _fileLock;
    private readonly JsonSerializerOptions _jsonOptions;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of the <see cref="DirectoryConfigService"/> class.
    /// </summary>
    /// <param name="logger">The logger instance for recording service operations.</param>
    /// <param name="configFilePath">Optional custom path for the configuration file. If null, uses default location.</param>
    /// <exception cref="ArgumentNullException">Thrown when logger is null.</exception>
    public DirectoryConfigService(ILogger<DirectoryConfigService> logger, string? configFilePath = null)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configFilePath = configFilePath ?? GetDefaultConfigFilePath();
        _fileLock = new SemaphoreSlim(1, 1);

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        _logger.LogInformation("DirectoryConfigService initialized with config file: {ConfigFile}", _configFilePath);
        EnsureConfigDirectoryExists();
    }

    /// <summary>
    /// Creates a new directory configuration with comprehensive validation and persistence.
    /// </summary>
    /// <param name="name">User-friendly name for the directory configuration.</param>
    /// <param name="path">Directory path to monitor. Must be accessible and absolute.</param>
    /// <param name="ignorePatterns">Optional collection of file/folder patterns to ignore during snapshots.</param>
    /// <returns>A task representing the asynchronous operation with the creation result.</returns>
    public async Task<DirectoryConfigResult> CreateDirectoryConfigAsync(
        string name,
        string path,
        IEnumerable<string>? ignorePatterns = null)
    {
        _logger.LogInformation("Creating directory configuration: Name='{Name}', Path='{Path}'", name, path);

        try
        {
            // Validate input parameters
            if (string.IsNullOrWhiteSpace(name))
            {
                return CreateFailureResult("Directory name cannot be null or empty.");
            }

            if (string.IsNullOrWhiteSpace(path))
            {
                return CreateFailureResult("Directory path cannot be null or empty.");
            }

            // Validate directory path
            var pathValidation = await ValidateDirectoryPathAsync(path);
            if (!pathValidation.IsValid)
            {
                return CreateFailureResult($"Invalid directory path: {pathValidation.ErrorMessage}");
            }

            // Validate ignore patterns if provided
            var patterns = ignorePatterns?.ToList() ?? new List<string>();
            if (patterns.Any())
            {
                var patternValidation = ValidateIgnorePatterns(patterns);
                if (!patternValidation.IsValid)
                {
                    return CreateFailureResult($"Invalid ignore patterns: {patternValidation.ErrorMessage}");
                }
            }

            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();

                // Check for duplicate path
                var normalizedPath = NormalizePath(path);
                if (configurations.Any(c => string.Equals(c.Path, normalizedPath, StringComparison.OrdinalIgnoreCase)))
                {
                    return CreateFailureResult($"A configuration for path '{normalizedPath}' already exists.");
                }

                // Create new configuration
                var newConfig = new DirectoryConfiguration(name.Trim(), normalizedPath, true, patterns);
                configurations.Add(newConfig);

                await SaveConfigurationsAsync(configurations);

                var configInfo = MapToConfigInfo(newConfig);
                _logger.LogInformation("Successfully created directory configuration with ID: {Id}", newConfig.Id);

                return new DirectoryConfigResult
                {
                    Success = true,
                    DirectoryConfig = configInfo
                };
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating directory configuration for path: {Path}", path);
            return CreateFailureResult($"An error occurred while creating the configuration: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Updates an existing directory configuration with support for partial updates.
    /// </summary>
    /// <param name="id">Unique identifier of the configuration to update.</param>
    /// <param name="name">New name for the configuration (optional).</param>
    /// <param name="path">New path for the configuration (optional).</param>
    /// <param name="ignorePatterns">New ignore patterns collection (optional).</param>
    /// <param name="isActive">New active status (optional).</param>
    /// <returns>A task representing the asynchronous operation with the update result.</returns>
    public async Task<DirectoryConfigResult> UpdateDirectoryConfigAsync(
        Guid id,
        string? name = null,
        string? path = null,
        IEnumerable<string>? ignorePatterns = null,
        bool? isActive = null)
    {
        _logger.LogInformation("Updating directory configuration: ID={Id}", id);

        try
        {
            if (id == Guid.Empty)
            {
                return CreateFailureResult("Configuration ID cannot be empty.");
            }

            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                var existingConfig = configurations.FirstOrDefault(c => c.Id == id);

                if (existingConfig == null)
                {
                    return CreateFailureResult($"Configuration with ID {id} not found.");
                }

                // Validate new path if provided
                if (!string.IsNullOrWhiteSpace(path))
                {
                    var pathValidation = await ValidateDirectoryPathAsync(path);
                    if (!pathValidation.IsValid)
                    {
                        return CreateFailureResult($"Invalid directory path: {pathValidation.ErrorMessage}");
                    }

                    var normalizedPath = NormalizePath(path);

                    // Check for duplicate path (excluding current configuration)
                    if (configurations.Any(c => c.Id != id &&
                        string.Equals(c.Path, normalizedPath, StringComparison.OrdinalIgnoreCase)))
                    {
                        return CreateFailureResult($"A configuration for path '{normalizedPath}' already exists.");
                    }

                    existingConfig.Path = normalizedPath;
                }

                // Validate ignore patterns if provided
                if (ignorePatterns != null)
                {
                    var patterns = ignorePatterns.ToList();
                    if (patterns.Any())
                    {
                        var patternValidation = ValidateIgnorePatterns(patterns);
                        if (!patternValidation.IsValid)
                        {
                            return CreateFailureResult($"Invalid ignore patterns: {patternValidation.ErrorMessage}");
                        }
                    }

                    existingConfig.IgnorePatterns = patterns;
                }

                // Update other properties if provided
                if (!string.IsNullOrWhiteSpace(name))
                {
                    existingConfig.Name = name.Trim();
                }

                if (isActive.HasValue)
                {
                    existingConfig.IsActive = isActive.Value;
                }

                await SaveConfigurationsAsync(configurations);

                var configInfo = MapToConfigInfo(existingConfig);
                _logger.LogInformation("Successfully updated directory configuration with ID: {Id}", id);

                return new DirectoryConfigResult
                {
                    Success = true,
                    DirectoryConfig = configInfo
                };
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating directory configuration with ID: {Id}", id);
            return CreateFailureResult($"An error occurred while updating the configuration: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Retrieves all directory configurations from storage.
    /// </summary>
    /// <returns>A task representing the asynchronous operation with all directory configurations.</returns>
    public async Task<IEnumerable<DirectoryConfigInfo>> GetDirectoryConfigsAsync()
    {
        _logger.LogDebug("Retrieving all directory configurations");

        try
        {
            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                return configurations.Select(MapToConfigInfo).ToList();
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving directory configurations");
            return Enumerable.Empty<DirectoryConfigInfo>();
        }
    }

    /// <summary>
    /// Retrieves only active directory configurations from storage.
    /// </summary>
    /// <returns>A task representing the asynchronous operation with active directory configurations.</returns>
    public async Task<IEnumerable<DirectoryConfigInfo>> GetActiveDirectoryConfigsAsync()
    {
        _logger.LogDebug("Retrieving active directory configurations");

        try
        {
            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                return configurations
                    .Where(c => c.IsActive)
                    .Select(MapToConfigInfo)
                    .ToList();
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving active directory configurations");
            return Enumerable.Empty<DirectoryConfigInfo>();
        }
    }

    /// <summary>
    /// Retrieves a specific directory configuration by its unique identifier.
    /// </summary>
    /// <param name="id">The unique identifier of the configuration to retrieve.</param>
    /// <returns>A task representing the asynchronous operation with the configuration or null if not found.</returns>
    public async Task<DirectoryConfigInfo?> GetDirectoryConfigAsync(Guid id)
    {
        _logger.LogDebug("Retrieving directory configuration by ID: {Id}", id);

        try
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                var config = configurations.FirstOrDefault(c => c.Id == id);
                return config != null ? MapToConfigInfo(config) : null;
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving directory configuration by ID: {Id}", id);
            return null;
        }
    }

    /// <summary>
    /// Retrieves a directory configuration by its monitored path.
    /// </summary>
    /// <param name="path">The directory path to search for.</param>
    /// <returns>A task representing the asynchronous operation with the configuration or null if not found.</returns>
    public async Task<DirectoryConfigInfo?> GetDirectoryConfigByPathAsync(string path)
    {
        _logger.LogDebug("Retrieving directory configuration by path: {Path}", path);

        try
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            var normalizedPath = NormalizePath(path);

            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                var config = configurations.FirstOrDefault(c =>
                    string.Equals(c.Path, normalizedPath, StringComparison.OrdinalIgnoreCase));
                return config != null ? MapToConfigInfo(config) : null;
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving directory configuration by path: {Path}", path);
            return null;
        }
    }

    /// <summary>
    /// Deletes a directory configuration after checking for snapshot dependencies.
    /// </summary>
    /// <param name="id">The unique identifier of the configuration to delete.</param>
    /// <returns>A task representing the asynchronous operation with deletion success status.</returns>
    public async Task<bool> DeleteDirectoryConfigAsync(Guid id)
    {
        _logger.LogInformation("Deleting directory configuration: ID={Id}", id);

        try
        {
            if (id == Guid.Empty)
            {
                _logger.LogWarning("Cannot delete configuration with empty ID");
                return false;
            }

            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                var configToDelete = configurations.FirstOrDefault(c => c.Id == id);

                if (configToDelete == null)
                {
                    _logger.LogWarning("Configuration with ID {Id} not found for deletion", id);
                    return false;
                }

                // Check for snapshot dependencies
                if (configToDelete.HasSnapshots)
                {
                    _logger.LogWarning("Cannot delete configuration {Id} with existing snapshots. Path: {Path}",
                        id, configToDelete.Path);

                    // In a full implementation, you might want to provide an option to force delete
                    // or delete associated snapshots. For now, we prevent deletion.
                    return false;
                }

                configurations.Remove(configToDelete);
                await SaveConfigurationsAsync(configurations);

                _logger.LogInformation("Successfully deleted directory configuration with ID: {Id}", id);
                return true;
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting directory configuration with ID: {Id}", id);
            return false;
        }
    }

    /// <summary>
    /// Validates whether a directory path is accessible and suitable for configuration.
    /// </summary>
    /// <param name="path">The directory path to validate.</param>
    /// <returns>A task representing the asynchronous operation with validation results.</returns>
    public async Task<InterfaceValidationResult> ValidateDirectoryPathAsync(string path)
    {
        return await Task.Run(() =>
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return new InterfaceValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Directory path cannot be null or empty."
                };
            }

            try
            {
                var normalizedPath = NormalizePath(path);

                // Check if path is absolute
                if (!Path.IsPathRooted(normalizedPath))
                {
                    return new InterfaceValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Directory path must be absolute."
                    };
                }

                // Check if directory exists
                if (!Directory.Exists(normalizedPath))
                {
                    return new InterfaceValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = $"Directory '{normalizedPath}' does not exist."
                    };
                }

                // Test directory accessibility
                try
                {
                    _ = Directory.EnumerateFileSystemEntries(normalizedPath).Take(1).ToList();
                }
                catch (UnauthorizedAccessException)
                {
                    return new InterfaceValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = $"Access to directory '{normalizedPath}' is denied."
                    };
                }
                catch (DirectoryNotFoundException)
                {
                    return new InterfaceValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = $"Directory '{normalizedPath}' was not found."
                    };
                }

                var warnings = new List<string>();

                // Check for potential issues
                if (IsSystemDirectory(normalizedPath))
                {
                    warnings.Add("This appears to be a system directory. Monitoring may impact performance.");
                }

                if (IsNetworkPath(normalizedPath))
                {
                    warnings.Add("Network paths may have slower access times and connectivity issues.");
                }

                return new InterfaceValidationResult
                {
                    IsValid = true,
                    Warnings = warnings
                };
            }
            catch (Exception ex)
            {
                return new InterfaceValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Error validating directory path: {ex.Message}"
                };
            }
        });
    }

    /// <summary>
    /// Validates ignore patterns for syntax correctness and usability.
    /// </summary>
    /// <param name="patterns">The collection of patterns to validate.</param>
    /// <returns>Validation results with detailed error information.</returns>
    public InterfaceValidationResult ValidateIgnorePatterns(IEnumerable<string> patterns)
    {
        if (patterns == null)
        {
            return new InterfaceValidationResult { IsValid = true };
        }

        var patternList = patterns.ToList();
        var invalidPatterns = new List<string>();
        var warnings = new List<string>();

        foreach (var pattern in patternList)
        {
            if (string.IsNullOrWhiteSpace(pattern))
            {
                invalidPatterns.Add("(empty pattern)");
                continue;
            }

            var trimmedPattern = pattern.Trim();

            // Validate as glob pattern
            if (!IsValidGlobPattern(trimmedPattern))
            {
                invalidPatterns.Add(trimmedPattern);
                continue;
            }

            // Check for potentially problematic patterns
            if (trimmedPattern == "*" || trimmedPattern == "**")
            {
                warnings.Add($"Pattern '{trimmedPattern}' will ignore all files.");
            }

            if (trimmedPattern.Contains("..", StringComparison.Ordinal))
            {
                warnings.Add($"Pattern '{trimmedPattern}' contains parent directory references.");
            }
        }

        if (invalidPatterns.Count > 0)
        {
            var errorMessage = invalidPatterns.Count == 1
                ? $"Invalid pattern: '{invalidPatterns[0]}'"
                : $"Invalid patterns: {string.Join(", ", invalidPatterns.Select(p => $"'{p}'"))}";

            return new InterfaceValidationResult
            {
                IsValid = false,
                ErrorMessage = errorMessage,
                Warnings = warnings
            };
        }

        return new InterfaceValidationResult
        {
            IsValid = true,
            Warnings = warnings
        };
    }

    /// <summary>
    /// Sets the active status of a directory configuration.
    /// </summary>
    /// <param name="id">The unique identifier of the configuration to update.</param>
    /// <param name="isActive">The new active status.</param>
    /// <returns>A task representing the asynchronous operation with success status.</returns>
    public async Task<bool> SetDirectoryActiveStatusAsync(Guid id, bool isActive)
    {
        _logger.LogInformation("Setting directory configuration active status: ID={Id}, Active={IsActive}", id, isActive);

        try
        {
            if (id == Guid.Empty)
            {
                return false;
            }

            await _fileLock.WaitAsync();
            try
            {
                var configurations = await LoadConfigurationsAsync();
                var config = configurations.FirstOrDefault(c => c.Id == id);

                if (config == null)
                {
                    _logger.LogWarning("Configuration with ID {Id} not found for status update", id);
                    return false;
                }

                if (config.IsActive == isActive)
                {
                    // Status is already set to the desired value
                    return true;
                }

                config.IsActive = isActive;
                await SaveConfigurationsAsync(configurations);

                _logger.LogInformation("Successfully updated active status for configuration ID: {Id}", id);
                return true;
            }
            finally
            {
                _fileLock.Release();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting active status for configuration ID: {Id}", id);
            return false;
        }
    }

    /// <summary>
    /// Releases all resources used by the DirectoryConfigService.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _fileLock?.Dispose();
            _disposed = true;
        }
    }

    // Private Helper Methods

    /// <summary>
    /// Gets the default configuration file path in the user's application data directory.
    /// </summary>
    /// <returns>The default configuration file path.</returns>
    private static string GetDefaultConfigFilePath()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var appDirectory = Path.Combine(appDataPath, "DirectorySnapshot");
        return Path.Combine(appDirectory, "directory-configs.json");
    }

    /// <summary>
    /// Ensures the configuration directory exists.
    /// </summary>
    private void EnsureConfigDirectoryExists()
    {
        var directory = Path.GetDirectoryName(_configFilePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            _logger.LogInformation("Created configuration directory: {Directory}", directory);
        }
    }

    /// <summary>
    /// Loads directory configurations from the JSON file.
    /// </summary>
    /// <returns>A task representing the asynchronous operation with the loaded configurations.</returns>
    private async Task<List<DirectoryConfiguration>> LoadConfigurationsAsync()
    {
        if (!File.Exists(_configFilePath))
        {
            _logger.LogDebug("Configuration file does not exist, returning empty list");
            return new List<DirectoryConfiguration>();
        }

        try
        {
            var json = await File.ReadAllTextAsync(_configFilePath);
            var configurations = JsonSerializer.Deserialize<List<DirectoryConfiguration>>(json, _jsonOptions);
            return configurations ?? new List<DirectoryConfiguration>();
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing configuration file: {ConfigFile}", _configFilePath);
            throw new InvalidOperationException($"Configuration file is corrupted: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Saves directory configurations to the JSON file.
    /// </summary>
    /// <param name="configurations">The configurations to save.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    private async Task SaveConfigurationsAsync(List<DirectoryConfiguration> configurations)
    {
        try
        {
            var json = JsonSerializer.Serialize(configurations, _jsonOptions);
            await File.WriteAllTextAsync(_configFilePath, json);
            _logger.LogDebug("Saved {Count} configurations to file: {ConfigFile}", configurations.Count, _configFilePath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving configurations to file: {ConfigFile}", _configFilePath);
            throw;
        }
    }

    /// <summary>
    /// Maps a DirectoryConfiguration model to DirectoryConfigInfo.
    /// </summary>
    /// <param name="config">The configuration model to map.</param>
    /// <returns>The mapped configuration info.</returns>
    private static DirectoryConfigInfo MapToConfigInfo(DirectoryConfiguration config)
    {
        return new DirectoryConfigInfo
        {
            Id = config.Id,
            Name = config.Name,
            Path = config.Path,
            IsActive = config.IsActive,
            IgnorePatterns = config.IgnorePatterns,
            CreatedAt = config.CreatedAt,
            LastSnapshotAt = config.LastSnapshotAt,
            SnapshotCount = 0, // TODO: Implement snapshot counting when snapshot service is available
            TotalSnapshotSize = 0, // TODO: Implement size calculation when snapshot service is available
        };
    }

    /// <summary>
    /// Creates a failure result with the specified error message.
    /// </summary>
    /// <param name="errorMessage">The error message.</param>
    /// <param name="exception">Optional exception that caused the failure.</param>
    /// <returns>A DirectoryConfigResult indicating failure.</returns>
    private static DirectoryConfigResult CreateFailureResult(string errorMessage, Exception? exception = null)
    {
        return new DirectoryConfigResult
        {
            Success = false,
            ErrorMessage = errorMessage,
            Exception = exception,
        };
    }

    /// <summary>
    /// Normalizes a directory path to ensure consistent comparison.
    /// </summary>
    /// <param name="path">The path to normalize.</param>
    /// <returns>The normalized path.</returns>
    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFullPath(path.Trim());
        }
        catch
        {
            return path.Trim();
        }
    }

    /// <summary>
    /// Validates whether a pattern is a valid glob pattern.
    /// </summary>
    /// <param name="pattern">The pattern to validate.</param>
    /// <returns>True if the pattern is valid; otherwise, false.</returns>
    private static bool IsValidGlobPattern(string pattern)
    {
        try
        {
            var matcher = new Matcher();
            matcher.AddInclude(pattern);
            _ = matcher.Match("test/file.txt");
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Determines whether the specified path is a system directory.
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <returns>True if the path is a system directory; otherwise, false.</returns>
    private static bool IsSystemDirectory(string path)
    {
        var systemPaths = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.System),
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        };

        return systemPaths.Any(systemPath =>
            !string.IsNullOrEmpty(systemPath) &&
            path.StartsWith(systemPath, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Determines whether the specified path is a network path.
    /// </summary>
    /// <param name="path">The path to check.</param>
    /// <returns>True if the path is a network path; otherwise, false.</returns>
    private static bool IsNetworkPath(string path)
    {
        return path.StartsWith(@"\\", StringComparison.OrdinalIgnoreCase) ||
               path.StartsWith("//", StringComparison.OrdinalIgnoreCase);
    }
}