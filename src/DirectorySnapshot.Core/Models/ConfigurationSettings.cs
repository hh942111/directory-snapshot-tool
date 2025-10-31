using System.ComponentModel;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using DirectorySnapshot.Core.Enums;

namespace DirectorySnapshot.Core.Models;

/// <summary>
/// Application-wide configuration and user preferences with validation and MVVM support
/// </summary>
[CLSCompliant(false)]
public partial class ConfigurationSettings : ObservableObject, INotifyPropertyChanged, IEquatable<ConfigurationSettings>
{
    private static readonly JsonSerializerOptions ExportJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private static readonly JsonSerializerOptions ImportJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private string _storageLocation = GetDefaultStorageLocation();
    private int _maxSnapshots = Constants.Defaults.MaxSnapshots;
    private int _maxRetentionDays = Constants.Defaults.MaxRetentionDays;
    private double _maxStorageGB = Constants.Defaults.MaxStorageGB;
    private string _hotkeysSave = Constants.Defaults.SaveHotkey;
    private string _hotkeysRestore = Constants.Defaults.RestoreHotkey;
    private string _hotkeysQuickSave = Constants.Defaults.QuickSaveHotkey;
    private string _hotkeysQuickRestore = Constants.Defaults.QuickRestoreHotkey;
    private string _gamepadHotkeysSave = "";
    private string _gamepadHotkeysRestore = "";
    private string _gamepadHotkeysQuickSave = "";
    private string _gamepadHotkeysQuickRestore = "";
    private bool _enableGamepadHotkeys = false;
    private ScreenshotMode _screenshotMode = ScreenshotMode.PrimaryMonitor;
    private bool _autoBackupBeforeRestore = true;
    private bool _showNotifications = true;
    private bool _enableDirtyDetection = true;
    private string _imageFormat = "PNG";
    private string _defaultSnapshotPath = GetDefaultStorageLocation();

    /// <summary>
    /// Gets the default storage location based on AppData
    /// </summary>
    /// <returns>Default storage location path</returns>
    private static string GetDefaultStorageLocation()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appDataPath, Constants.Application.AppDataFolderName);
    }

    /// <summary>
    /// Base path for snapshot storage
    /// </summary>
    [Required(ErrorMessage = "Storage location is required")]
    [DirectoryPath(ErrorMessage = "Storage location must be a valid directory path")]
    public string StorageLocation
    {
        get => _storageLocation;
        set
        {
            if (SetProperty(ref _storageLocation, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Maximum number of snapshots per directory
    /// </summary>
    [Range(1, 1000, ErrorMessage = "Maximum snapshots must be between 1 and 1000")]
    public int MaxSnapshots
    {
        get => _maxSnapshots;
        set
        {
            if (SetProperty(ref _maxSnapshots, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Maximum retention period in days
    /// </summary>
    [Range(1, 3650, ErrorMessage = "Maximum retention days must be between 1 and 3650 (10 years)")]
    public int MaxRetentionDays
    {
        get => _maxRetentionDays;
        set
        {
            if (SetProperty(ref _maxRetentionDays, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Maximum storage usage in gigabytes
    /// </summary>
    [Range(0.1, 10000.0, ErrorMessage = "Maximum storage must be between 0.1 GB and 10,000 GB")]
    public double MaxStorageGB
    {
        get => _maxStorageGB;
        set
        {
            if (SetProperty(ref _maxStorageGB, value))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Save hotkey combination (e.g., "Ctrl+Alt+S")
    /// </summary>
    [Required(ErrorMessage = "Save hotkey is required")]
    [HotkeyFormat(ErrorMessage = "Save hotkey must be in valid format (e.g., 'Ctrl+Alt+S')")]
    public string HotkeysSave
    {
        get => _hotkeysSave;
        set
        {
            if (SetProperty(ref _hotkeysSave, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Restore hotkey combination
    /// </summary>
    [Required(ErrorMessage = "Restore hotkey is required")]
    [HotkeyFormat(ErrorMessage = "Restore hotkey must be in valid format (e.g., 'Ctrl+Alt+R')")]
    public string HotkeysRestore
    {
        get => _hotkeysRestore;
        set
        {
            if (SetProperty(ref _hotkeysRestore, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Quick save hotkey combination
    /// </summary>
    [Required(ErrorMessage = "Quick save hotkey is required")]
    [HotkeyFormat(ErrorMessage = "Quick save hotkey must be in valid format (e.g., 'Ctrl+Alt+Shift+S')")]
    public string HotkeysQuickSave
    {
        get => _hotkeysQuickSave;
        set
        {
            if (SetProperty(ref _hotkeysQuickSave, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Quick restore hotkey combination
    /// </summary>
    [Required(ErrorMessage = "Quick restore hotkey is required")]
    [HotkeyFormat(ErrorMessage = "Quick restore hotkey must be in valid format (e.g., 'Ctrl+Alt+Shift+R')")]
    public string HotkeysQuickRestore
    {
        get => _hotkeysQuickRestore;
        set
        {
            if (SetProperty(ref _hotkeysQuickRestore, value ?? string.Empty))
            {
                OnPropertyChanged(nameof(IsValid));
            }
        }
    }

    /// <summary>
    /// Gamepad save hotkey combination (e.g., "LB+A")
    /// </summary>
    public string GamepadHotkeysSave
    {
        get => _gamepadHotkeysSave;
        set => SetProperty(ref _gamepadHotkeysSave, value ?? string.Empty);
    }

    /// <summary>
    /// Gamepad restore hotkey combination
    /// </summary>
    public string GamepadHotkeysRestore
    {
        get => _gamepadHotkeysRestore;
        set => SetProperty(ref _gamepadHotkeysRestore, value ?? string.Empty);
    }

    /// <summary>
    /// Gamepad quick save hotkey combination
    /// </summary>
    public string GamepadHotkeysQuickSave
    {
        get => _gamepadHotkeysQuickSave;
        set => SetProperty(ref _gamepadHotkeysQuickSave, value ?? string.Empty);
    }

    /// <summary>
    /// Gamepad quick restore hotkey combination
    /// </summary>
    public string GamepadHotkeysQuickRestore
    {
        get => _gamepadHotkeysQuickRestore;
        set => SetProperty(ref _gamepadHotkeysQuickRestore, value ?? string.Empty);
    }

    /// <summary>
    /// Enable gamepad hotkey support
    /// </summary>
    public bool EnableGamepadHotkeys
    {
        get => _enableGamepadHotkeys;
        set => SetProperty(ref _enableGamepadHotkeys, value);
    }

    /// <summary>
    /// Screenshot capture mode
    /// </summary>
    public ScreenshotMode ScreenshotMode
    {
        get => _screenshotMode;
        set => SetProperty(ref _screenshotMode, value);
    }

    /// <summary>
    /// Default backup setting before restore operations
    /// </summary>
    public bool AutoBackupBeforeRestore
    {
        get => _autoBackupBeforeRestore;
        set => SetProperty(ref _autoBackupBeforeRestore, value);
    }

    /// <summary>
    /// Show system notifications
    /// </summary>
    public bool ShowNotifications
    {
        get => _showNotifications;
        set => SetProperty(ref _showNotifications, value);
    }

    /// <summary>
    /// Enable unsaved changes detection
    /// </summary>
    public bool EnableDirtyDetection
    {
        get => _enableDirtyDetection;
        set => SetProperty(ref _enableDirtyDetection, value);
    }

    /// <summary>
    /// Image format for screenshots (PNG, JPEG, etc.)
    /// </summary>
    public string ImageFormat
    {
        get => _imageFormat;
        set => SetProperty(ref _imageFormat, value ?? "PNG");
    }

    /// <summary>
    /// Default snapshot path for new snapshots
    /// </summary>
    public string DefaultSnapshotPath
    {
        get => _defaultSnapshotPath;
        set => SetProperty(ref _defaultSnapshotPath, value ?? GetDefaultStorageLocation());
    }

    /// <summary>
    /// Gets whether the current configuration is valid
    /// </summary>
    [JsonIgnore]
    public bool IsValid => GetValidationErrors().Count == 0;

    /// <summary>
    /// Gets validation errors for the current configuration
    /// </summary>
    /// <returns>List of validation error messages</returns>
    public List<string> GetValidationErrors()
    {
        var errors = new List<string>();
        var validationContext = new ValidationContext(this);
        var validationResults = new List<ValidationResult>();

        if (!Validator.TryValidateObject(this, validationContext, validationResults, true))
        {
            errors.AddRange(validationResults.Select(vr => vr.ErrorMessage ?? "Unknown validation error"));
        }

        // Additional custom validation
        if (!string.IsNullOrEmpty(StorageLocation) && !IsValidDirectoryPath(StorageLocation))
        {
            errors.Add("Storage location must be a valid directory path");
        }

        // Check for duplicate hotkeys
        var hotkeys = new[] { HotkeysSave, HotkeysRestore, HotkeysQuickSave, HotkeysQuickRestore };
        var duplicates = hotkeys.GroupBy(h => h).Where(g => g.Count() > 1).Select(g => g.Key);
        foreach (var duplicate in duplicates)
        {
            errors.Add($"Hotkey '{duplicate}' is assigned to multiple actions");
        }

        return errors;
    }

    /// <summary>
    /// Validates and fixes invalid settings automatically
    /// </summary>
    /// <returns>List of fixes that were applied</returns>
    public List<string> ValidateAndFix()
    {
        var fixes = new List<string>();

        // Fix numeric values
        if (MaxSnapshots < 1)
        {
            MaxSnapshots = Constants.Defaults.MaxSnapshots;
            fixes.Add($"Fixed MaxSnapshots to default value: {MaxSnapshots}");
        }

        if (MaxSnapshots > 1000)
        {
            MaxSnapshots = 1000;
            fixes.Add("Fixed MaxSnapshots to maximum allowed value: 1000");
        }

        if (MaxRetentionDays < 1)
        {
            MaxRetentionDays = Constants.Defaults.MaxRetentionDays;
            fixes.Add($"Fixed MaxRetentionDays to default value: {MaxRetentionDays}");
        }

        if (MaxRetentionDays > 3650)
        {
            MaxRetentionDays = 3650;
            fixes.Add("Fixed MaxRetentionDays to maximum allowed value: 3650");
        }

        if (MaxStorageGB < 0.1)
        {
            MaxStorageGB = Constants.Defaults.MaxStorageGB;
            fixes.Add($"Fixed MaxStorageGB to default value: {MaxStorageGB}");
        }

        if (MaxStorageGB > 10000.0)
        {
            MaxStorageGB = 10000.0;
            fixes.Add("Fixed MaxStorageGB to maximum allowed value: 10000");
        }

        // Fix storage location
        if (string.IsNullOrWhiteSpace(StorageLocation) || !IsValidDirectoryPath(StorageLocation))
        {
            StorageLocation = GetDefaultStorageLocation();
            fixes.Add($"Fixed StorageLocation to default value: {StorageLocation}");
        }

        // Fix hotkeys
        if (string.IsNullOrWhiteSpace(HotkeysSave) || !IsValidHotkey(HotkeysSave))
        {
            HotkeysSave = Constants.Defaults.SaveHotkey;
            fixes.Add($"Fixed HotkeysSave to default value: {HotkeysSave}");
        }

        if (string.IsNullOrWhiteSpace(HotkeysRestore) || !IsValidHotkey(HotkeysRestore))
        {
            HotkeysRestore = Constants.Defaults.RestoreHotkey;
            fixes.Add($"Fixed HotkeysRestore to default value: {HotkeysRestore}");
        }

        if (string.IsNullOrWhiteSpace(HotkeysQuickSave) || !IsValidHotkey(HotkeysQuickSave))
        {
            HotkeysQuickSave = Constants.Defaults.QuickSaveHotkey;
            fixes.Add($"Fixed HotkeysQuickSave to default value: {HotkeysQuickSave}");
        }

        if (string.IsNullOrWhiteSpace(HotkeysQuickRestore) || !IsValidHotkey(HotkeysQuickRestore))
        {
            HotkeysQuickRestore = Constants.Defaults.QuickRestoreHotkey;
            fixes.Add($"Fixed HotkeysQuickRestore to default value: {HotkeysQuickRestore}");
        }

        // Fix enum values
        if (!Enum.IsDefined(typeof(ScreenshotMode), ScreenshotMode))
        {
            ScreenshotMode = ScreenshotMode.PrimaryMonitor;
            fixes.Add("Fixed ScreenshotMode to default value: PrimaryMonitor");
        }

        return fixes;
    }

    /// <summary>
    /// Restores all settings to their default values
    /// </summary>
    public void RestoreDefaults()
    {
        StorageLocation = GetDefaultStorageLocation();
        MaxSnapshots = Constants.Defaults.MaxSnapshots;
        MaxRetentionDays = Constants.Defaults.MaxRetentionDays;
        MaxStorageGB = Constants.Defaults.MaxStorageGB;
        HotkeysSave = Constants.Defaults.SaveHotkey;
        HotkeysRestore = Constants.Defaults.RestoreHotkey;
        HotkeysQuickSave = Constants.Defaults.QuickSaveHotkey;
        HotkeysQuickRestore = Constants.Defaults.QuickRestoreHotkey;
        ScreenshotMode = ScreenshotMode.PrimaryMonitor;
        AutoBackupBeforeRestore = true;
        ShowNotifications = true;
        EnableDirtyDetection = true;
    }

    /// <summary>
    /// Creates a deep copy of the current configuration
    /// </summary>
    /// <returns>A new ConfigurationSettings instance with the same values</returns>
    public ConfigurationSettings Clone()
    {
        return new ConfigurationSettings
        {
            StorageLocation = StorageLocation,
            MaxSnapshots = MaxSnapshots,
            MaxRetentionDays = MaxRetentionDays,
            MaxStorageGB = MaxStorageGB,
            HotkeysSave = HotkeysSave,
            HotkeysRestore = HotkeysRestore,
            HotkeysQuickSave = HotkeysQuickSave,
            HotkeysQuickRestore = HotkeysQuickRestore,
            GamepadHotkeysSave = GamepadHotkeysSave,
            GamepadHotkeysRestore = GamepadHotkeysRestore,
            GamepadHotkeysQuickSave = GamepadHotkeysQuickSave,
            GamepadHotkeysQuickRestore = GamepadHotkeysQuickRestore,
            EnableGamepadHotkeys = EnableGamepadHotkeys,
            ScreenshotMode = ScreenshotMode,
            AutoBackupBeforeRestore = AutoBackupBeforeRestore,
            ShowNotifications = ShowNotifications,
            EnableDirtyDetection = EnableDirtyDetection,
        };
    }

    /// <summary>
    /// Exports the configuration to JSON format
    /// </summary>
    /// <returns>JSON string representation of the configuration</returns>
    public string ExportToJson()
    {
        return JsonSerializer.Serialize(this, ExportJsonOptions);
    }

    /// <summary>
    /// Imports configuration from JSON format
    /// </summary>
    /// <param name="json">JSON string containing configuration data</param>
    /// <returns>ConfigurationSettings instance or null if parsing failed</returns>
    public static ConfigurationSettings? ImportFromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            var settings = JsonSerializer.Deserialize<ConfigurationSettings>(json, ImportJsonOptions);
            settings?.ValidateAndFix(); // Auto-fix any invalid values
            return settings;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Validates if a directory path is valid and accessible
    /// </summary>
    /// <param name="path">Directory path to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    private static bool IsValidDirectoryPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            // Check if path format is valid
            _ = Path.GetFullPath(path);

            // Check if path is absolute
            if (!Path.IsPathRooted(path))
            {
                return false;
            }

            // Check for invalid characters
            var invalidChars = Path.GetInvalidPathChars();
            if (path.Any(c => invalidChars.Contains(c)))
            {
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Validates if a hotkey string is in valid format
    /// </summary>
    /// <param name="hotkey">Hotkey string to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    private static bool IsValidHotkey(string hotkey)
    {
        if (string.IsNullOrWhiteSpace(hotkey))
        {
            return false;
        }

        // Basic validation for hotkey format (modifiers + key)
        var pattern = @"^((Ctrl|Alt|Shift|Win)\+)*[A-Za-z0-9]$";
        return Regex.IsMatch(hotkey, pattern);
    }

    /// <summary>
    /// Returns a string representation of the configuration
    /// </summary>
    /// <returns>String representation</returns>
    public override string ToString()
    {
        return $"ConfigurationSettings: Storage={StorageLocation}, MaxSnapshots={MaxSnapshots}, " +
               $"MaxRetentionDays={MaxRetentionDays}, MaxStorageGB={MaxStorageGB}, " +
               $"ScreenshotMode={ScreenshotMode}, Valid={IsValid}";
    }

    /// <summary>
    /// Determines whether the specified object is equal to the current object
    /// </summary>
    /// <param name="obj">The object to compare with the current object</param>
    /// <returns>True if equal, false otherwise</returns>
    public override bool Equals(object? obj)
    {
        return Equals(obj as ConfigurationSettings);
    }

    /// <summary>
    /// Determines whether the specified ConfigurationSettings is equal to the current instance
    /// </summary>
    /// <param name="other">The ConfigurationSettings to compare with the current instance</param>
    /// <returns>True if equal, false otherwise</returns>
    public bool Equals(ConfigurationSettings? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return StorageLocation == other.StorageLocation &&
               MaxSnapshots == other.MaxSnapshots &&
               MaxRetentionDays == other.MaxRetentionDays &&
               Math.Abs(MaxStorageGB - other.MaxStorageGB) < 0.001 &&
               HotkeysSave == other.HotkeysSave &&
               HotkeysRestore == other.HotkeysRestore &&
               HotkeysQuickSave == other.HotkeysQuickSave &&
               HotkeysQuickRestore == other.HotkeysQuickRestore &&
               GamepadHotkeysSave == other.GamepadHotkeysSave &&
               GamepadHotkeysRestore == other.GamepadHotkeysRestore &&
               GamepadHotkeysQuickSave == other.GamepadHotkeysQuickSave &&
               GamepadHotkeysQuickRestore == other.GamepadHotkeysQuickRestore &&
               EnableGamepadHotkeys == other.EnableGamepadHotkeys &&
               ScreenshotMode == other.ScreenshotMode &&
               AutoBackupBeforeRestore == other.AutoBackupBeforeRestore &&
               ShowNotifications == other.ShowNotifications &&
               EnableDirtyDetection == other.EnableDirtyDetection;
    }

    /// <summary>
    /// Serves as the default hash function
    /// </summary>
    /// <returns>A hash code for the current object</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(StorageLocation);
        hash.Add(MaxSnapshots);
        hash.Add(MaxRetentionDays);
        hash.Add(MaxStorageGB);
        hash.Add(HotkeysSave);
        hash.Add(HotkeysRestore);
        hash.Add(HotkeysQuickSave);
        hash.Add(HotkeysQuickRestore);
        hash.Add(GamepadHotkeysSave);
        hash.Add(GamepadHotkeysRestore);
        hash.Add(GamepadHotkeysQuickSave);
        hash.Add(GamepadHotkeysQuickRestore);
        hash.Add(EnableGamepadHotkeys);
        hash.Add(ScreenshotMode);
        hash.Add(AutoBackupBeforeRestore);
        hash.Add(ShowNotifications);
        hash.Add(EnableDirtyDetection);
        return hash.ToHashCode();
    }

    /// <summary>
    /// Equality operator
    /// </summary>
    /// <param name="left">Left operand</param>
    /// <param name="right">Right operand</param>
    /// <returns>True if equal, false otherwise</returns>
    public static bool operator ==(ConfigurationSettings? left, ConfigurationSettings? right)
    {
        return EqualityComparer<ConfigurationSettings>.Default.Equals(left, right);
    }

    /// <summary>
    /// Inequality operator
    /// </summary>
    /// <param name="left">Left operand</param>
    /// <param name="right">Right operand</param>
    /// <returns>True if not equal, false otherwise</returns>
    public static bool operator !=(ConfigurationSettings? left, ConfigurationSettings? right)
    {
        return !(left == right);
    }
}

/// <summary>
/// Custom validation attribute for directory paths
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class DirectoryPathAttribute : ValidationAttribute
{
    /// <summary>
    /// Validates the directory path
    /// </summary>
    /// <param name="value">Value to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    public override bool IsValid(object? value)
    {
        if (value is not string path)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            // Check if path format is valid
            _ = Path.GetFullPath(path);

            // Check if path is absolute
            if (!Path.IsPathRooted(path))
            {
                return false;
            }

            // Check for invalid characters
            var invalidChars = Path.GetInvalidPathChars();
            if (path.Any(c => invalidChars.Contains(c)))
            {
                return false;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Custom validation attribute for hotkey format
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public class HotkeyFormatAttribute : ValidationAttribute
{
    /// <summary>
    /// Validates the hotkey format
    /// </summary>
    /// <param name="value">Value to validate</param>
    /// <returns>True if valid, false otherwise</returns>
    public override bool IsValid(object? value)
    {
        if (value is not string hotkey)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(hotkey))
        {
            return false;
        }

        // Basic validation for hotkey format (modifiers + key)
        var pattern = @"^((Ctrl|Alt|Shift|Win)\+)*[A-Za-z0-9]$";
        return Regex.IsMatch(hotkey, pattern);
    }
}
