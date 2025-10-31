using System;
using System.Threading.Tasks;

namespace DirectorySnapshot.Core.Interfaces;

/// <summary>
/// Interface for application configuration management
/// </summary>
public interface IApplicationConfigService
{
    /// <summary>
    /// Event raised when configuration changes
    /// </summary>
    event EventHandler<ConfigurationChangedEventArgs>? ConfigurationChanged;

    /// <summary>
    /// Load configuration from file
    /// </summary>
    Task<bool> LoadConfigurationAsync();

    /// <summary>
    /// Save configuration to file
    /// </summary>
    Task<bool> SaveConfigurationAsync();

    /// <summary>
    /// Validate current configuration
    /// </summary>
    Task<ConfigurationValidationResult> ValidateConfigurationAsync();

    /// <summary>
    /// Reset configuration to defaults
    /// </summary>
    Task ResetToDefaultsAsync();

    /// <summary>
    /// Get configuration value
    /// </summary>
    T GetValue<T>(string key, T defaultValue = default!);

    /// <summary>
    /// Set configuration value
    /// </summary>
    void SetValue<T>(string key, T value);

    /// <summary>
    /// Check if configuration key exists
    /// </summary>
    bool HasKey(string key);

    /// <summary>
    /// Remove configuration key
    /// </summary>
    bool RemoveKey(string key);

    /// <summary>
    /// Get all configuration keys
    /// </summary>
    string[] GetAllKeys();

    /// <summary>
    /// Configuration file path
    /// </summary>
    string ConfigurationFilePath { get; }

    /// <summary>
    /// Check if configuration is valid
    /// </summary>
    bool IsValid { get; }
}

/// <summary>
/// Event arguments for configuration changed events
/// </summary>
public class ConfigurationChangedEventArgs : EventArgs
{
    public string Key { get; }
    public object? OldValue { get; }
    public object? NewValue { get; }

    public ConfigurationChangedEventArgs(string key, object? oldValue, object? newValue)
    {
        Key = key;
        OldValue = oldValue;
        NewValue = newValue;
    }
}

/// <summary>
/// Result of configuration validation
/// </summary>
public class ConfigurationValidationResult
{
    public bool IsValid { get; }
    public string[] Errors { get; }
    public string[] Warnings { get; }

    public ConfigurationValidationResult(bool isValid, string[] errors, string[] warnings)
    {
        IsValid = isValid;
        Errors = errors ?? Array.Empty<string>();
        Warnings = warnings ?? Array.Empty<string>();
    }
}