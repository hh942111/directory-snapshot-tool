using System;
using System.ComponentModel;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DirectorySnapshot.UI.Models
{
    /// <summary>
    /// Model class representing application settings
    /// </summary>
    public class SettingsModel : INotifyPropertyChanged
    {
        #region General Settings

        private bool _autoStart = false;
        [JsonPropertyName("autoStart")]
        public bool AutoStart
        {
            get => _autoStart;
            set => SetProperty(ref _autoStart, value);
        }

        private bool _minimizeToTray = true;
        [JsonPropertyName("minimizeToTray")]
        public bool MinimizeToTray
        {
            get => _minimizeToTray;
            set => SetProperty(ref _minimizeToTray, value);
        }

        private string _selectedLanguage = "English";
        [JsonPropertyName("selectedLanguage")]
        public string SelectedLanguage
        {
            get => _selectedLanguage;
            set => SetProperty(ref _selectedLanguage, value ?? "English");
        }

        #endregion

        #region Snapshot Settings

        private string _defaultSavePath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        [JsonPropertyName("defaultSavePath")]
        public string DefaultSavePath
        {
            get => _defaultSavePath;
            set => SetProperty(ref _defaultSavePath, value ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));
        }

        private int _maxRetainCount = 100;
        [JsonPropertyName("maxRetainCount")]
        public int MaxRetainCount
        {
            get => _maxRetainCount;
            set => SetProperty(ref _maxRetainCount, Math.Max(1, Math.Min(1000, value)));
        }

        private int _storageLimit = 1024; // MB
        [JsonPropertyName("storageLimit")]
        public int StorageLimit
        {
            get => _storageLimit;
            set => SetProperty(ref _storageLimit, Math.Max(100, Math.Min(10240, value)));
        }

        #endregion

        #region Hotkey Settings

        private string _saveHotkey = "Ctrl+S";
        [JsonPropertyName("saveHotkey")]
        public string SaveHotkey
        {
            get => _saveHotkey;
            set => SetProperty(ref _saveHotkey, value ?? "Ctrl+S");
        }

        private string _restoreHotkey = "Ctrl+R";
        [JsonPropertyName("restoreHotkey")]
        public string RestoreHotkey
        {
            get => _restoreHotkey;
            set => SetProperty(ref _restoreHotkey, value ?? "Ctrl+R");
        }

        private string _quickActionHotkey = "Ctrl+Q";
        [JsonPropertyName("quickActionHotkey")]
        public string QuickActionHotkey
        {
            get => _quickActionHotkey;
            set => SetProperty(ref _quickActionHotkey, value ?? "Ctrl+Q");
        }

        #endregion

        #region Screenshot Settings

        private string _screenshotMode = "Window";
        [JsonPropertyName("screenshotMode")]
        public string ScreenshotMode
        {
            get => _screenshotMode;
            set => SetProperty(ref _screenshotMode, value ?? "Window");
        }

        private int _imageQuality = 90;
        [JsonPropertyName("imageQuality")]
        public int ImageQuality
        {
            get => _imageQuality;
            set => SetProperty(ref _imageQuality, Math.Max(10, Math.Min(100, value)));
        }

        private int _thumbnailSize = 128;
        [JsonPropertyName("thumbnailSize")]
        public int ThumbnailSize
        {
            get => _thumbnailSize;
            set => SetProperty(ref _thumbnailSize, Math.Max(64, Math.Min(512, value)));
        }

        #endregion

        #region Advanced Settings

        private string _logLevel = "Information";
        [JsonPropertyName("logLevel")]
        public string LogLevel
        {
            get => _logLevel;
            set => SetProperty(ref _logLevel, value ?? "Information");
        }

        private bool _enablePerformanceOptimization = true;
        [JsonPropertyName("enablePerformanceOptimization")]
        public bool EnablePerformanceOptimization
        {
            get => _enablePerformanceOptimization;
            set => SetProperty(ref _enablePerformanceOptimization, value);
        }

        private bool _enableExperimentalFeatures = false;
        [JsonPropertyName("enableExperimentalFeatures")]
        public bool EnableExperimentalFeatures
        {
            get => _enableExperimentalFeatures;
            set => SetProperty(ref _enableExperimentalFeatures, value);
        }

        #endregion

        #region Methods

        /// <summary>
        /// Creates a deep copy of the settings model
        /// </summary>
        public SettingsModel Clone()
        {
            var json = JsonSerializer.Serialize(this, GetJsonOptions());
            return JsonSerializer.Deserialize<SettingsModel>(json, GetJsonOptions()) ?? new SettingsModel();
        }

        /// <summary>
        /// Validates all settings and returns validation results
        /// </summary>
        public SettingsValidationResult Validate()
        {
            var result = new SettingsValidationResult();

            // Validate MaxRetainCount
            if (MaxRetainCount < 1 || MaxRetainCount > 1000)
            {
                result.AddError(nameof(MaxRetainCount), "Max Retain Count must be between 1 and 1000.");
            }

            // Validate StorageLimit
            if (StorageLimit < 100 || StorageLimit > 10240)
            {
                result.AddError(nameof(StorageLimit), "Storage Limit must be between 100 MB and 10240 MB.");
            }

            // Validate ImageQuality
            if (ImageQuality < 10 || ImageQuality > 100)
            {
                result.AddError(nameof(ImageQuality), "Image Quality must be between 10% and 100%.");
            }

            // Validate ThumbnailSize
            if (ThumbnailSize < 64 || ThumbnailSize > 512)
            {
                result.AddError(nameof(ThumbnailSize), "Thumbnail Size must be between 64 and 512 pixels.");
            }

            // Validate DefaultSavePath
            if (!Directory.Exists(DefaultSavePath))
            {
                result.AddWarning(nameof(DefaultSavePath), "The specified default save path does not exist.");
            }

            // Validate hotkeys format (basic validation)
            if (!IsValidHotkey(SaveHotkey))
            {
                result.AddError(nameof(SaveHotkey), "Save hotkey format is invalid.");
            }

            if (!IsValidHotkey(RestoreHotkey))
            {
                result.AddError(nameof(RestoreHotkey), "Restore hotkey format is invalid.");
            }

            if (!IsValidHotkey(QuickActionHotkey))
            {
                result.AddError(nameof(QuickActionHotkey), "Quick action hotkey format is invalid.");
            }

            return result;
        }

        /// <summary>
        /// Resets all settings to their default values
        /// </summary>
        public void ResetToDefaults()
        {
            AutoStart = false;
            MinimizeToTray = true;
            SelectedLanguage = "English";
            DefaultSavePath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            MaxRetainCount = 100;
            StorageLimit = 1024;
            SaveHotkey = "Ctrl+S";
            RestoreHotkey = "Ctrl+R";
            QuickActionHotkey = "Ctrl+Q";
            ScreenshotMode = "Window";
            ImageQuality = 90;
            ThumbnailSize = 128;
            LogLevel = "Information";
            EnablePerformanceOptimization = true;
            EnableExperimentalFeatures = false;
        }

        private bool IsValidHotkey(string hotkey)
        {
            // Basic hotkey validation - in a real app, this would be more sophisticated
            if (string.IsNullOrWhiteSpace(hotkey))
                return false;

            return hotkey.Contains('+') || hotkey.Length == 1;
        }

        public static JsonSerializerOptions GetJsonOptions()
        {
            return new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual bool SetProperty<T>(ref T backingStore, T value, [System.Runtime.CompilerServices.CallerMemberName] string propertyName = "")
        {
            if (System.Collections.Generic.EqualityComparer<T>.Default.Equals(backingStore, value))
                return false;

            backingStore = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        protected virtual void OnPropertyChanged([System.Runtime.CompilerServices.CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    /// <summary>
    /// Contains validation results for settings
    /// </summary>
    public class SettingsValidationResult
    {
        public List<ValidationMessage> Errors { get; } = new();
        public List<ValidationMessage> Warnings { get; } = new();

        public bool IsValid => Errors.Count == 0;
        public bool HasWarnings => Warnings.Count > 0;

        public void AddError(string property, string message)
        {
            Errors.Add(new ValidationMessage(property, message));
        }

        public void AddWarning(string property, string message)
        {
            Warnings.Add(new ValidationMessage(property, message));
        }
    }

    /// <summary>
    /// Represents a validation message
    /// </summary>
    public class ValidationMessage
    {
        public string Property { get; }
        public string Message { get; }

        public ValidationMessage(string property, string message)
        {
            Property = property;
            Message = message;
        }
    }
}