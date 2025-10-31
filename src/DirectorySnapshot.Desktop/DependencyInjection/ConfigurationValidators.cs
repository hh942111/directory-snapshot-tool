using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Extensions.Options;
using DirectorySnapshot.Desktop.Configuration;

namespace DirectorySnapshot.Desktop.DependencyInjection;

/// <summary>
/// Validates application settings configuration to ensure proper application startup and runtime behavior.
/// </summary>
public class ApplicationSettingsValidator : IValidateOptions<ApplicationSettings>
{
    public ValidateOptionsResult Validate(string? name, ApplicationSettings options)
    {
        var failures = new List<string>();

        // Validate application name
        if (string.IsNullOrWhiteSpace(options.Name))
        {
            failures.Add("Application name cannot be null or empty.");
        }
        else if (options.Name.Length > 100)
        {
            failures.Add("Application name cannot exceed 100 characters.");
        }

        // Validate version format
        if (string.IsNullOrWhiteSpace(options.Version))
        {
            failures.Add("Application version cannot be null or empty.");
        }
        else if (!Version.TryParse(options.Version, out _))
        {
            failures.Add("Application version must be in valid version format (e.g., 1.0.0.0).");
        }

        // Validate max concurrent operations
        if (options.MaxConcurrentOperations <= 0)
        {
            failures.Add("MaxConcurrentOperations must be greater than 0.");
        }
        else if (options.MaxConcurrentOperations > Environment.ProcessorCount * 4)
        {
            failures.Add($"MaxConcurrentOperations ({options.MaxConcurrentOperations}) should not exceed {Environment.ProcessorCount * 4} (4x processor count) to avoid resource exhaustion.");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

/// <summary>
/// Validates snapshot settings to ensure proper snapshot management functionality.
/// </summary>
public class SnapshotSettingsValidator : IValidateOptions<SnapshotSettings>
{
    public ValidateOptionsResult Validate(string? name, SnapshotSettings options)
    {
        var failures = new List<string>();

        // Validate default snapshot path
        if (string.IsNullOrWhiteSpace(options.DefaultSnapshotPath))
        {
            failures.Add("DefaultSnapshotPath cannot be null or empty.");
        }
        else
        {
            try
            {
                if (!Path.IsPathFullyQualified(options.DefaultSnapshotPath))
                {
                    failures.Add("DefaultSnapshotPath must be an absolute path.");
                }

                // Try to create the directory to validate write permissions
                var directoryInfo = new DirectoryInfo(options.DefaultSnapshotPath);
                if (!directoryInfo.Exists)
                {
                    directoryInfo.Create();
                }

                // Test write access
                var testFile = Path.Combine(options.DefaultSnapshotPath, $"test_{Guid.NewGuid()}.tmp");
                File.WriteAllText(testFile, "test");
                File.Delete(testFile);
            }
            catch (Exception ex)
            {
                failures.Add($"DefaultSnapshotPath is not accessible or writable: {ex.Message}");
            }
        }

        // Validate max snapshots per directory
        if (options.MaxSnapshotsPerDirectory <= 0)
        {
            failures.Add("MaxSnapshotsPerDirectory must be greater than 0.");
        }
        else if (options.MaxSnapshotsPerDirectory > 10000)
        {
            failures.Add("MaxSnapshotsPerDirectory should not exceed 10000 for performance reasons.");
        }

        // Validate max snapshot size
        if (options.MaxSnapshotSizeBytes <= 0)
        {
            failures.Add("MaxSnapshotSizeBytes must be greater than 0.");
        }
        else if (options.MaxSnapshotSizeBytes < 1024 * 1024) // 1MB minimum
        {
            failures.Add("MaxSnapshotSizeBytes should be at least 1MB (1048576 bytes).");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

/// <summary>
/// Validates hotkey settings to ensure proper global hotkey functionality.
/// </summary>
public class HotkeySettingsValidator : IValidateOptions<HotkeySettings>
{
    private static readonly string[] ValidModifiers = { "Ctrl", "Alt", "Shift", "Win" };
    private static readonly string[] ValidKeys = {
        "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L", "M",
        "N", "O", "P", "Q", "R", "S", "T", "U", "V", "W", "X", "Y", "Z",
        "0", "1", "2", "3", "4", "5", "6", "7", "8", "9",
        "F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
        "Space", "Enter", "Escape", "Tab", "Delete", "Insert", "Home", "End",
        "PageUp", "PageDown", "Up", "Down", "Left", "Right"
    };

    public ValidateOptionsResult Validate(string? name, HotkeySettings options)
    {
        var failures = new List<string>();

        // Validate quick snapshot hotkey
        if (!string.IsNullOrWhiteSpace(options.QuickSnapshotHotkey))
        {
            var validationResult = ValidateHotkeyString(options.QuickSnapshotHotkey, "QuickSnapshotHotkey");
            if (!validationResult.IsValid)
            {
                failures.AddRange(validationResult.Errors);
            }
        }

        // Validate restore last snapshot hotkey
        if (!string.IsNullOrWhiteSpace(options.RestoreLastSnapshotHotkey))
        {
            var validationResult = ValidateHotkeyString(options.RestoreLastSnapshotHotkey, "RestoreLastSnapshotHotkey");
            if (!validationResult.IsValid)
            {
                failures.AddRange(validationResult.Errors);
            }
        }

        // Check for hotkey conflicts
        if (!string.IsNullOrWhiteSpace(options.QuickSnapshotHotkey) &&
            !string.IsNullOrWhiteSpace(options.RestoreLastSnapshotHotkey) &&
            options.QuickSnapshotHotkey.Equals(options.RestoreLastSnapshotHotkey, StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("QuickSnapshotHotkey and RestoreLastSnapshotHotkey cannot be the same.");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }

    private static (bool IsValid, List<string> Errors) ValidateHotkeyString(string hotkeyString, string settingName)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(hotkeyString))
        {
            return (true, errors); // Empty is valid (disabled)
        }

        var parts = hotkeyString.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 0)
        {
            errors.Add($"{settingName} cannot be empty when specified.");
            return (false, errors);
        }

        // Last part should be the key
        var key = parts.Last();
        var modifiers = parts.Take(parts.Length - 1).ToArray();

        // Validate key
        if (!ValidKeys.Contains(key, StringComparer.OrdinalIgnoreCase))
        {
            errors.Add($"{settingName} contains invalid key '{key}'. Valid keys are: {string.Join(", ", ValidKeys)}");
        }

        // Validate modifiers
        foreach (var modifier in modifiers)
        {
            if (!ValidModifiers.Contains(modifier, StringComparer.OrdinalIgnoreCase))
            {
                errors.Add($"{settingName} contains invalid modifier '{modifier}'. Valid modifiers are: {string.Join(", ", ValidModifiers)}");
            }
        }

        // Check for duplicate modifiers
        var duplicateModifiers = modifiers
            .GroupBy(m => m, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key);

        foreach (var duplicate in duplicateModifiers)
        {
            errors.Add($"{settingName} contains duplicate modifier '{duplicate}'.");
        }

        // Require at least one modifier for global hotkeys
        if (modifiers.Length == 0)
        {
            errors.Add($"{settingName} must include at least one modifier key (Ctrl, Alt, Shift, or Win) for global hotkeys.");
        }

        return (errors.Count == 0, errors);
    }
}

/// <summary>
/// Validates UI settings for proper user interface configuration.
/// </summary>
public class UISettingsValidator : IValidateOptions<UISettings>
{
    private static readonly string[] ValidThemes = { "Light", "Dark", "Auto" };
    private static readonly string[] ValidLanguages = { "en-US", "en-GB", "es-ES", "fr-FR", "de-DE", "zh-CN", "ja-JP" };

    public ValidateOptionsResult Validate(string? name, UISettings options)
    {
        var failures = new List<string>();

        // Validate theme
        if (string.IsNullOrWhiteSpace(options.Theme))
        {
            failures.Add("Theme cannot be null or empty.");
        }
        else if (!ValidThemes.Contains(options.Theme, StringComparer.OrdinalIgnoreCase))
        {
            failures.Add($"Theme '{options.Theme}' is not valid. Valid themes are: {string.Join(", ", ValidThemes)}");
        }

        // Validate language
        if (string.IsNullOrWhiteSpace(options.Language))
        {
            failures.Add("Language cannot be null or empty.");
        }
        else if (!ValidLanguages.Contains(options.Language, StringComparer.OrdinalIgnoreCase))
        {
            failures.Add($"Language '{options.Language}' is not supported. Supported languages are: {string.Join(", ", ValidLanguages)}");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

/// <summary>
/// Validates storage settings for proper data persistence configuration.
/// </summary>
public class StorageSettingsValidator : IValidateOptions<StorageSettings>
{
    public ValidateOptionsResult Validate(string? name, StorageSettings options)
    {
        var failures = new List<string>();

        // Validate database path
        if (string.IsNullOrWhiteSpace(options.DatabasePath))
        {
            failures.Add("DatabasePath cannot be null or empty.");
        }
        else
        {
            try
            {
                if (!Path.IsPathFullyQualified(options.DatabasePath))
                {
                    failures.Add("DatabasePath must be an absolute path.");
                }

                // Validate directory is writable
                var directory = Path.GetDirectoryName(options.DatabasePath);
                if (!string.IsNullOrEmpty(directory))
                {
                    var directoryInfo = new DirectoryInfo(directory);
                    if (!directoryInfo.Exists)
                    {
                        directoryInfo.Create();
                    }

                    // Test write access
                    var testFile = Path.Combine(directory, $"test_{Guid.NewGuid()}.tmp");
                    File.WriteAllText(testFile, "test");
                    File.Delete(testFile);
                }
            }
            catch (Exception ex)
            {
                failures.Add($"DatabasePath directory is not accessible or writable: {ex.Message}");
            }
        }

        // Validate backup retention days
        if (options.BackupRetentionDays < 0)
        {
            failures.Add("BackupRetentionDays cannot be negative.");
        }
        else if (options.BackupRetentionDays > 365)
        {
            failures.Add("BackupRetentionDays should not exceed 365 days for storage efficiency.");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}

/// <summary>
/// Validates performance settings for optimal application performance.
/// </summary>
public class PerformanceSettingsValidator : IValidateOptions<PerformanceSettings>
{
    public ValidateOptionsResult Validate(string? name, PerformanceSettings options)
    {
        var failures = new List<string>();

        // Validate IO buffer size
        if (options.IoBufferSize <= 0)
        {
            failures.Add("IoBufferSize must be greater than 0.");
        }
        else if (options.IoBufferSize < 4096) // 4KB minimum
        {
            failures.Add("IoBufferSize should be at least 4096 bytes (4KB) for optimal performance.");
        }
        else if (options.IoBufferSize > 1024 * 1024) // 1MB maximum
        {
            failures.Add("IoBufferSize should not exceed 1048576 bytes (1MB) to avoid excessive memory usage.");
        }
        else if ((options.IoBufferSize & (options.IoBufferSize - 1)) != 0) // Check if power of 2
        {
            failures.Add("IoBufferSize should be a power of 2 for optimal performance.");
        }

        // Validate max degree of parallelism
        if (options.MaxDegreeOfParallelism <= 0)
        {
            failures.Add("MaxDegreeOfParallelism must be greater than 0.");
        }
        else if (options.MaxDegreeOfParallelism > Environment.ProcessorCount * 2)
        {
            failures.Add($"MaxDegreeOfParallelism ({options.MaxDegreeOfParallelism}) should not exceed {Environment.ProcessorCount * 2} (2x processor count) for optimal performance.");
        }

        return failures.Any()
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }
}