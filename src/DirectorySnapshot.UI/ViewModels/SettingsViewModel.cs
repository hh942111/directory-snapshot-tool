using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace DirectorySnapshot.UI.ViewModels
{
    public class SettingsViewModel : INotifyPropertyChanged
    {
        private readonly string _settingsFilePath;
        private bool _hasUnsavedChanges;
        private string _searchText = string.Empty;
        private int _selectedTabIndex;

        public SettingsViewModel()
        {
            _settingsFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DirectorySnapshot", "settings.json");

            InitializeCommands();
            InitializeSettings();
            LoadSettings();
        }

        #region Properties

        // General Settings
        private bool _autoStart;
        public bool AutoStart
        {
            get => _autoStart;
            set => SetProperty(ref _autoStart, value);
        }

        private bool _minimizeToTray;
        public bool MinimizeToTray
        {
            get => _minimizeToTray;
            set => SetProperty(ref _minimizeToTray, value);
        }

        private string _selectedLanguage = "English";
        public string SelectedLanguage
        {
            get => _selectedLanguage;
            set => SetProperty(ref _selectedLanguage, value);
        }

        public ObservableCollection<string> AvailableLanguages { get; } = new()
        {
            "English", "中文", "Español", "Français", "Deutsch", "日本語"
        };

        // Snapshot Settings
        private string _defaultSavePath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        public string DefaultSavePath
        {
            get => _defaultSavePath;
            set => SetProperty(ref _defaultSavePath, value);
        }

        private int _maxRetainCount = 100;
        public int MaxRetainCount
        {
            get => _maxRetainCount;
            set => SetProperty(ref _maxRetainCount, Math.Max(1, Math.Min(1000, value)));
        }

        private int _storageLimit = 1024; // MB
        public int StorageLimit
        {
            get => _storageLimit;
            set => SetProperty(ref _storageLimit, Math.Max(100, Math.Min(10240, value)));
        }

        // Hotkey Settings
        private string _saveHotkey = "Ctrl+S";
        public string SaveHotkey
        {
            get => _saveHotkey;
            set => SetProperty(ref _saveHotkey, value);
        }

        private string _restoreHotkey = "Ctrl+R";
        public string RestoreHotkey
        {
            get => _restoreHotkey;
            set => SetProperty(ref _restoreHotkey, value);
        }

        private string _quickActionHotkey = "Ctrl+Q";
        public string QuickActionHotkey
        {
            get => _quickActionHotkey;
            set => SetProperty(ref _quickActionHotkey, value);
        }

        // Screenshot Settings
        private string _screenshotMode = "Window";
        public string ScreenshotMode
        {
            get => _screenshotMode;
            set => SetProperty(ref _screenshotMode, value);
        }

        public ObservableCollection<string> ScreenshotModes { get; } = new()
        {
            "Window", "Full Screen", "Selection", "Auto"
        };

        private int _imageQuality = 90;
        public int ImageQuality
        {
            get => _imageQuality;
            set => SetProperty(ref _imageQuality, Math.Max(10, Math.Min(100, value)));
        }

        private int _thumbnailSize = 128;
        public int ThumbnailSize
        {
            get => _thumbnailSize;
            set => SetProperty(ref _thumbnailSize, Math.Max(64, Math.Min(512, value)));
        }

        // Advanced Settings
        private string _logLevel = "Information";
        public string LogLevel
        {
            get => _logLevel;
            set => SetProperty(ref _logLevel, value);
        }

        public ObservableCollection<string> LogLevels { get; } = new()
        {
            "Trace", "Debug", "Information", "Warning", "Error", "Critical"
        };

        private bool _enablePerformanceOptimization = true;
        public bool EnablePerformanceOptimization
        {
            get => _enablePerformanceOptimization;
            set => SetProperty(ref _enablePerformanceOptimization, value);
        }

        private bool _enableExperimentalFeatures;
        public bool EnableExperimentalFeatures
        {
            get => _enableExperimentalFeatures;
            set => SetProperty(ref _enableExperimentalFeatures, value);
        }

        // UI State
        public bool HasUnsavedChanges
        {
            get => _hasUnsavedChanges;
            set => SetProperty(ref _hasUnsavedChanges, value);
        }

        public string SearchText
        {
            get => _searchText;
            set
            {
                SetProperty(ref _searchText, value);
                OnPropertyChanged(nameof(FilteredSettings));
            }
        }

        public int SelectedTabIndex
        {
            get => _selectedTabIndex;
            set => SetProperty(ref _selectedTabIndex, value);
        }

        public ObservableCollection<SettingItem> FilteredSettings =>
            new(AllSettings.Where(s => string.IsNullOrEmpty(SearchText) ||
                s.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                s.Description.Contains(SearchText, StringComparison.OrdinalIgnoreCase)));

        public ObservableCollection<SettingItem> AllSettings { get; private set; } = new();

        #endregion

        #region Commands

        public ICommand ApplyCommand { get; private set; }
        public ICommand CancelCommand { get; private set; }
        public ICommand ResetToDefaultCommand { get; private set; }
        public ICommand ImportSettingsCommand { get; private set; }
        public ICommand ExportSettingsCommand { get; private set; }
        public ICommand BrowseFolderCommand { get; private set; }
        public ICommand RecordHotkeyCommand { get; private set; }
        public ICommand ClearSearchCommand { get; private set; }

        private void InitializeCommands()
        {
            ApplyCommand = new RelayCommand(ApplySettings, () => HasUnsavedChanges);
            CancelCommand = new RelayCommand(CancelChanges);
            ResetToDefaultCommand = new RelayCommand(ResetToDefault);
            ImportSettingsCommand = new RelayCommand(ImportSettings);
            ExportSettingsCommand = new RelayCommand(ExportSettings);
            BrowseFolderCommand = new RelayCommand(BrowseFolder);
            RecordHotkeyCommand = new RelayCommand<string>(RecordHotkey);
            ClearSearchCommand = new RelayCommand(() => SearchText = string.Empty);
        }

        #endregion

        #region Methods

        private void InitializeSettings()
        {
            AllSettings = new ObservableCollection<SettingItem>
            {
                // General Settings
                new("AutoStart", "Auto Start", "Start application automatically when Windows starts", "General"),
                new("MinimizeToTray", "Minimize to Tray", "Minimize to system tray instead of taskbar", "General"),
                new("SelectedLanguage", "Language", "Application display language", "General"),

                // Snapshot Settings
                new("DefaultSavePath", "Default Save Path", "Default location to save snapshots", "Snapshot"),
                new("MaxRetainCount", "Max Retain Count", "Maximum number of snapshots to keep", "Snapshot"),
                new("StorageLimit", "Storage Limit (MB)", "Maximum storage space for snapshots", "Snapshot"),

                // Hotkey Settings
                new("SaveHotkey", "Save Hotkey", "Keyboard shortcut to save snapshot", "Hotkeys"),
                new("RestoreHotkey", "Restore Hotkey", "Keyboard shortcut to restore snapshot", "Hotkeys"),
                new("QuickActionHotkey", "Quick Action Hotkey", "Keyboard shortcut for quick actions", "Hotkeys"),

                // Screenshot Settings
                new("ScreenshotMode", "Screenshot Mode", "How screenshots are captured", "Screenshot"),
                new("ImageQuality", "Image Quality", "Quality of screenshot images (10-100)", "Screenshot"),
                new("ThumbnailSize", "Thumbnail Size", "Size of thumbnail images in pixels", "Screenshot"),

                // Advanced Settings
                new("LogLevel", "Log Level", "Level of detail in application logs", "Advanced"),
                new("EnablePerformanceOptimization", "Performance Optimization", "Enable performance optimizations", "Advanced"),
                new("EnableExperimentalFeatures", "Experimental Features", "Enable experimental features", "Advanced")
            };
        }

        private void LoadSettings()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    var json = File.ReadAllText(_settingsFilePath);
                    var settings = JsonSerializer.Deserialize<Dictionary<string, object>>(json);

                    if (settings != null)
                    {
                        ApplySettingsFromDictionary(settings);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load settings: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            HasUnsavedChanges = false;
        }

        private void ApplySettingsFromDictionary(Dictionary<string, object> settings)
        {
            if (settings.TryGetValue("AutoStart", out var autoStart))
                AutoStart = Convert.ToBoolean(autoStart);
            if (settings.TryGetValue("MinimizeToTray", out var minimizeToTray))
                MinimizeToTray = Convert.ToBoolean(minimizeToTray);
            if (settings.TryGetValue("SelectedLanguage", out var language))
                SelectedLanguage = language.ToString() ?? "English";
            if (settings.TryGetValue("DefaultSavePath", out var savePath))
                DefaultSavePath = savePath.ToString() ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            if (settings.TryGetValue("MaxRetainCount", out var maxRetain))
                MaxRetainCount = Convert.ToInt32(maxRetain);
            if (settings.TryGetValue("StorageLimit", out var storageLimit))
                StorageLimit = Convert.ToInt32(storageLimit);
            if (settings.TryGetValue("SaveHotkey", out var saveHotkey))
                SaveHotkey = saveHotkey.ToString() ?? "Ctrl+S";
            if (settings.TryGetValue("RestoreHotkey", out var restoreHotkey))
                RestoreHotkey = restoreHotkey.ToString() ?? "Ctrl+R";
            if (settings.TryGetValue("QuickActionHotkey", out var quickHotkey))
                QuickActionHotkey = quickHotkey.ToString() ?? "Ctrl+Q";
            if (settings.TryGetValue("ScreenshotMode", out var screenshotMode))
                ScreenshotMode = screenshotMode.ToString() ?? "Window";
            if (settings.TryGetValue("ImageQuality", out var imageQuality))
                ImageQuality = Convert.ToInt32(imageQuality);
            if (settings.TryGetValue("ThumbnailSize", out var thumbnailSize))
                ThumbnailSize = Convert.ToInt32(thumbnailSize);
            if (settings.TryGetValue("LogLevel", out var logLevel))
                LogLevel = logLevel.ToString() ?? "Information";
            if (settings.TryGetValue("EnablePerformanceOptimization", out var perfOpt))
                EnablePerformanceOptimization = Convert.ToBoolean(perfOpt);
            if (settings.TryGetValue("EnableExperimentalFeatures", out var expFeatures))
                EnableExperimentalFeatures = Convert.ToBoolean(expFeatures);
        }

        private void ApplySettings()
        {
            try
            {
                var settings = new Dictionary<string, object>
                {
                    ["AutoStart"] = AutoStart,
                    ["MinimizeToTray"] = MinimizeToTray,
                    ["SelectedLanguage"] = SelectedLanguage,
                    ["DefaultSavePath"] = DefaultSavePath,
                    ["MaxRetainCount"] = MaxRetainCount,
                    ["StorageLimit"] = StorageLimit,
                    ["SaveHotkey"] = SaveHotkey,
                    ["RestoreHotkey"] = RestoreHotkey,
                    ["QuickActionHotkey"] = QuickActionHotkey,
                    ["ScreenshotMode"] = ScreenshotMode,
                    ["ImageQuality"] = ImageQuality,
                    ["ThumbnailSize"] = ThumbnailSize,
                    ["LogLevel"] = LogLevel,
                    ["EnablePerformanceOptimization"] = EnablePerformanceOptimization,
                    ["EnableExperimentalFeatures"] = EnableExperimentalFeatures
                };

                Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath)!);
                var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_settingsFilePath, json);

                HasUnsavedChanges = false;
                MessageBox.Show("Settings saved successfully!", "Success",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save settings: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CancelChanges()
        {
            if (HasUnsavedChanges)
            {
                var result = MessageBox.Show("You have unsaved changes. Do you want to discard them?",
                    "Confirm", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    LoadSettings();
                }
            }
        }

        private void ResetToDefault()
        {
            var result = MessageBox.Show("Are you sure you want to reset all settings to default values?",
                "Confirm Reset", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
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
        }

        private void ImportSettings()
        {
            var openFileDialog = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Import Settings"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    var json = File.ReadAllText(openFileDialog.FileName);
                    var settings = JsonSerializer.Deserialize<Dictionary<string, object>>(json);

                    if (settings != null)
                    {
                        ApplySettingsFromDictionary(settings);
                        MessageBox.Show("Settings imported successfully!", "Success",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to import settings: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ExportSettings()
        {
            var saveFileDialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "JSON files (*.json)|*.json|All files (*.*)|*.*",
                Title = "Export Settings",
                FileName = "DirectorySnapshot_Settings.json"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    var settings = new Dictionary<string, object>
                    {
                        ["AutoStart"] = AutoStart,
                        ["MinimizeToTray"] = MinimizeToTray,
                        ["SelectedLanguage"] = SelectedLanguage,
                        ["DefaultSavePath"] = DefaultSavePath,
                        ["MaxRetainCount"] = MaxRetainCount,
                        ["StorageLimit"] = StorageLimit,
                        ["SaveHotkey"] = SaveHotkey,
                        ["RestoreHotkey"] = RestoreHotkey,
                        ["QuickActionHotkey"] = QuickActionHotkey,
                        ["ScreenshotMode"] = ScreenshotMode,
                        ["ImageQuality"] = ImageQuality,
                        ["ThumbnailSize"] = ThumbnailSize,
                        ["LogLevel"] = LogLevel,
                        ["EnablePerformanceOptimization"] = EnablePerformanceOptimization,
                        ["EnableExperimentalFeatures"] = EnableExperimentalFeatures
                    };

                    var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
                    File.WriteAllText(saveFileDialog.FileName, json);

                    MessageBox.Show("Settings exported successfully!", "Success",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to export settings: {ex.Message}", "Error",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BrowseFolder()
        {
            var folderDialog = new System.Windows.Forms.FolderBrowserDialog
            {
                Description = "Select default save folder",
                SelectedPath = DefaultSavePath
            };

            if (folderDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                DefaultSavePath = folderDialog.SelectedPath;
            }
        }

        private void RecordHotkey(string hotkeyType)
        {
            // This would open a hotkey recording dialog
            MessageBox.Show($"Hotkey recording for {hotkeyType} would be implemented here", "Info",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        protected virtual bool SetProperty<T>(ref T backingStore, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(backingStore, value))
                return false;

            backingStore = value;
            HasUnsavedChanges = true;
            OnPropertyChanged(propertyName);
            return true;
        }

        #endregion

        #region INotifyPropertyChanged

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        #endregion
    }

    public class SettingItem
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }

        public SettingItem(string key, string name, string description, string category)
        {
            Key = key;
            Name = name;
            Description = description;
            Category = category;
        }
    }

}