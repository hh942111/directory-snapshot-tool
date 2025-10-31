using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Services;

/// <summary>
/// Implementation of application configuration service
/// </summary>
public class ApplicationConfigService : IApplicationConfigService
{
    private readonly ILogger<ApplicationConfigService> _logger;
    private readonly Dictionary<string, object> _configuration;
    private readonly string _configurationFilePath;
    private bool _isValid;

    public event EventHandler<ConfigurationChangedEventArgs>? ConfigurationChanged;

    public string ConfigurationFilePath => _configurationFilePath;
    public bool IsValid => _isValid;

    public ApplicationConfigService(ILogger<ApplicationConfigService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _configuration = new Dictionary<string, object>();

        var appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DirectorySnapshot");
        Directory.CreateDirectory(appDataPath);
        _configurationFilePath = Path.Combine(appDataPath, "config.json");
    }

    public async Task<bool> LoadConfigurationAsync()
    {
        try
        {
            if (!File.Exists(_configurationFilePath))
            {
                _logger.LogInformation("Configuration file not found, creating default configuration");
                await CreateDefaultConfigurationAsync();
                return true;
            }

            var jsonString = await File.ReadAllTextAsync(_configurationFilePath);
            var configData = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonString);

            _configuration.Clear();
            if (configData != null)
            {
                foreach (var kvp in configData)
                {
                    _configuration[kvp.Key] = ConvertJsonElement(kvp.Value);
                }
            }

            _isValid = true;
            _logger.LogInformation("Configuration loaded successfully from: {ConfigPath}", _configurationFilePath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load configuration from: {ConfigPath}", _configurationFilePath);
            _isValid = false;
            return false;
        }
    }

    public async Task<bool> SaveConfigurationAsync()
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };

            var jsonString = JsonSerializer.Serialize(_configuration, options);
            await File.WriteAllTextAsync(_configurationFilePath, jsonString);

            _logger.LogDebug("Configuration saved successfully to: {ConfigPath}", _configurationFilePath);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to save configuration to: {ConfigPath}", _configurationFilePath);
            return false;
        }
    }

    public async Task<ConfigurationValidationResult> ValidateConfigurationAsync()
    {
        await Task.CompletedTask;

        var errors = new List<string>();
        var warnings = new List<string>();

        try
        {
            // Validate required settings
            if (!HasKey("ApplicationVersion"))
            {
                warnings.Add("ApplicationVersion not set");
            }

            // Validate hotkey settings
            if (HasKey("GlobalHotkeys"))
            {
                var hotkeys = GetValue<Dictionary<string, object>>("GlobalHotkeys");
                if (hotkeys == null)
                {
                    warnings.Add("GlobalHotkeys configuration is invalid");
                }
            }

            // Validate logging settings
            if (HasKey("LogLevel"))
            {
                var logLevel = GetValue<string>("LogLevel");
                if (!Enum.TryParse(typeof(Microsoft.Extensions.Logging.LogLevel), logLevel, true, out _))
                {
                    errors.Add($"Invalid LogLevel: {logLevel}");
                }
            }

            // Validate paths
            if (HasKey("TempDirectory"))
            {
                var tempDir = GetValue<string>("TempDirectory");
                if (!string.IsNullOrEmpty(tempDir) && !Directory.Exists(Path.GetDirectoryName(tempDir)))
                {
                    warnings.Add($"TempDirectory parent path does not exist: {tempDir}");
                }
            }

            _isValid = errors.Count == 0;
            return new ConfigurationValidationResult(_isValid, errors.ToArray(), warnings.ToArray());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during configuration validation");
            errors.Add($"Validation error: {ex.Message}");
            _isValid = false;
            return new ConfigurationValidationResult(false, errors.ToArray(), warnings.ToArray());
        }
    }

    public async Task ResetToDefaultsAsync()
    {
        try
        {
            _configuration.Clear();
            await CreateDefaultConfigurationAsync();
            await SaveConfigurationAsync();

            _logger.LogInformation("Configuration reset to defaults");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reset configuration to defaults");
            throw;
        }
    }

    public T GetValue<T>(string key, T defaultValue = default!)
    {
        if (!_configuration.TryGetValue(key, out var value))
        {
            return defaultValue;
        }

        try
        {
            if (value is JsonElement jsonElement)
            {
                return JsonSerializer.Deserialize<T>(jsonElement.GetRawText()) ?? defaultValue;
            }

            if (value is T directValue)
            {
                return directValue;
            }

            // Try to convert
            if (typeof(T) == typeof(string))
            {
                return (T)(object)value.ToString()!;
            }

            return (T)Convert.ChangeType(value, typeof(T));
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to convert configuration value for key: {Key}", key);
            return defaultValue;
        }
    }

    public void SetValue<T>(string key, T value)
    {
        var oldValue = _configuration.TryGetValue(key, out var existing) ? existing : null;
        _configuration[key] = value!;

        ConfigurationChanged?.Invoke(this, new ConfigurationChangedEventArgs(key, oldValue, value));
        _logger.LogDebug("Configuration value changed: {Key} = {Value}", key, value);
    }

    public bool HasKey(string key)
    {
        return _configuration.ContainsKey(key);
    }

    public bool RemoveKey(string key)
    {
        var removed = _configuration.Remove(key);
        if (removed)
        {
            ConfigurationChanged?.Invoke(this, new ConfigurationChangedEventArgs(key, null, null));
            _logger.LogDebug("Configuration key removed: {Key}", key);
        }
        return removed;
    }

    public string[] GetAllKeys()
    {
        return _configuration.Keys.ToArray();
    }

    private async Task CreateDefaultConfigurationAsync()
    {
        var defaultConfig = new Dictionary<string, object>
        {
            ["ApplicationVersion"] = "1.0.0",
            ["StartMinimized"] = false,
            ["ShowTrayIcon"] = true,
            ["CheckForUpdates"] = true,
            ["LogLevel"] = "Information",
            ["TempDirectory"] = Path.Combine(Path.GetTempPath(), "DirectorySnapshot"),
            ["MaxLogFiles"] = 7,
            ["AutoSaveInterval"] = 30000, // 30 seconds
            ["Theme"] = "Light",
            ["Language"] = "en-US",
            ["GlobalHotkeys"] = new Dictionary<string, object>
            {
                ["ShowHide"] = new Dictionary<string, object>
                {
                    ["ModifierKeys"] = "Control,Alt",
                    ["Key"] = "S",
                    ["Enabled"] = true
                }
            },
            ["PerformanceMonitoring"] = new Dictionary<string, object>
            {
                ["Enabled"] = true,
                ["SampleInterval"] = 5000, // 5 seconds
                ["MaxSamples"] = 100
            },
            ["Notifications"] = new Dictionary<string, object>
            {
                ["ShowBalloonNotifications"] = true,
                ["NotificationTimeout"] = 3000
            },
            ["WindowSettings"] = new Dictionary<string, object>
            {
                ["RememberPosition"] = true,
                ["RememberSize"] = true,
                ["DefaultWidth"] = 1200,
                ["DefaultHeight"] = 800
            }
        };

        foreach (var kvp in defaultConfig)
        {
            _configuration[kvp.Key] = kvp.Value;
        }

        _isValid = true;
        await Task.CompletedTask;
    }

    private static object ConvertJsonElement(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString()!,
            JsonValueKind.Number => element.TryGetInt32(out var intValue) ? intValue : element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            JsonValueKind.Array => element.EnumerateArray().Select(ConvertJsonElement).ToArray(),
            JsonValueKind.Object => element.EnumerateObject().ToDictionary(p => p.Name, p => ConvertJsonElement(p.Value)),
            JsonValueKind.Null => null!,
            _ => element.ToString()
        };
    }
}