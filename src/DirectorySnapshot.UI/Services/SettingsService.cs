using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using DirectorySnapshot.UI.Models;

namespace DirectorySnapshot.UI.Services
{
    /// <summary>
    /// Service for managing application settings persistence
    /// </summary>
    public class SettingsService : ISettingsService
    {
        private readonly string _settingsFilePath;
        private readonly string _backupFilePath;
        private SettingsModel? _cachedSettings;

        public SettingsService()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            var appFolder = Path.Combine(appDataPath, "DirectorySnapshot");

            _settingsFilePath = Path.Combine(appFolder, "settings.json");
            _backupFilePath = Path.Combine(appFolder, "settings.backup.json");

            // Ensure the directory exists
            Directory.CreateDirectory(appFolder);
        }

        public SettingsService(string settingsFilePath)
        {
            _settingsFilePath = settingsFilePath;
            _backupFilePath = Path.ChangeExtension(settingsFilePath, ".backup.json");

            // Ensure the directory exists
            var directory = Path.GetDirectoryName(_settingsFilePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }
        }

        /// <summary>
        /// Loads settings from file, returns default settings if file doesn't exist
        /// </summary>
        public async Task<SettingsModel> LoadSettingsAsync()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    var json = await File.ReadAllTextAsync(_settingsFilePath);
                    var settings = JsonSerializer.Deserialize<SettingsModel>(json, SettingsModel.GetJsonOptions());

                    if (settings != null)
                    {
                        _cachedSettings = settings;
                        return settings;
                    }
                }
            }
            catch (Exception ex)
            {
                // Try to load from backup
                var backupSettings = await TryLoadFromBackupAsync();
                if (backupSettings != null)
                {
                    _cachedSettings = backupSettings;
                    return backupSettings;
                }

                // Log the error (in a real app, use proper logging)
                Console.WriteLine($"Failed to load settings: {ex.Message}");
            }

            // Return default settings if loading fails
            _cachedSettings = new SettingsModel();
            return _cachedSettings;
        }

        /// <summary>
        /// Saves settings to file with backup
        /// </summary>
        public async Task<bool> SaveSettingsAsync(SettingsModel settings)
        {
            try
            {
                // Validate settings before saving
                var validation = settings.Validate();
                if (!validation.IsValid)
                {
                    throw new InvalidOperationException($"Settings validation failed: {string.Join(", ", validation.Errors.Select(e => e.Message))}");
                }

                // Create backup of current settings if file exists
                if (File.Exists(_settingsFilePath))
                {
                    File.Copy(_settingsFilePath, _backupFilePath, overwrite: true);
                }

                // Serialize and save
                var json = JsonSerializer.Serialize(settings, SettingsModel.GetJsonOptions());
                await File.WriteAllTextAsync(_settingsFilePath, json);

                _cachedSettings = settings.Clone();
                return true;
            }
            catch (Exception ex)
            {
                // Log the error (in a real app, use proper logging)
                Console.WriteLine($"Failed to save settings: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Gets the current cached settings or loads them if not cached
        /// </summary>
        public async Task<SettingsModel> GetSettingsAsync()
        {
            if (_cachedSettings == null)
            {
                _cachedSettings = await LoadSettingsAsync();
            }

            return _cachedSettings.Clone();
        }

        /// <summary>
        /// Exports settings to a specified file
        /// </summary>
        public async Task<bool> ExportSettingsAsync(string filePath, SettingsModel settings)
        {
            try
            {
                var json = JsonSerializer.Serialize(settings, SettingsModel.GetJsonOptions());
                await File.WriteAllTextAsync(filePath, json);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to export settings: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Imports settings from a specified file
        /// </summary>
        public async Task<SettingsModel?> ImportSettingsAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath))
                {
                    return null;
                }

                var json = await File.ReadAllTextAsync(filePath);
                var settings = JsonSerializer.Deserialize<SettingsModel>(json, SettingsModel.GetJsonOptions());

                // Validate imported settings
                if (settings != null)
                {
                    var validation = settings.Validate();
                    if (!validation.IsValid)
                    {
                        throw new InvalidOperationException($"Imported settings validation failed: {string.Join(", ", validation.Errors.Select(e => e.Message))}");
                    }
                }

                return settings;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to import settings: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Resets settings to default values and saves them
        /// </summary>
        public async Task<bool> ResetToDefaultsAsync()
        {
            try
            {
                var defaultSettings = new SettingsModel();
                defaultSettings.ResetToDefaults();

                return await SaveSettingsAsync(defaultSettings);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to reset settings to defaults: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Backs up current settings
        /// </summary>
        public async Task<bool> BackupSettingsAsync()
        {
            try
            {
                if (File.Exists(_settingsFilePath))
                {
                    var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    var backupPath = Path.ChangeExtension(_settingsFilePath, $".backup_{timestamp}.json");

                    var content = await File.ReadAllTextAsync(_settingsFilePath);
                    await File.WriteAllTextAsync(backupPath, content);

                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to backup settings: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Gets the settings file path
        /// </summary>
        public string GetSettingsFilePath() => _settingsFilePath;

        /// <summary>
        /// Checks if settings file exists
        /// </summary>
        public bool SettingsFileExists() => File.Exists(_settingsFilePath);

        private async Task<SettingsModel?> TryLoadFromBackupAsync()
        {
            try
            {
                if (File.Exists(_backupFilePath))
                {
                    var json = await File.ReadAllTextAsync(_backupFilePath);
                    var settings = JsonSerializer.Deserialize<SettingsModel>(json, SettingsModel.GetJsonOptions());

                    if (settings != null)
                    {
                        var validation = settings.Validate();
                        if (validation.IsValid)
                        {
                            return settings;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to load backup settings: {ex.Message}");
            }

            return null;
        }
    }

    /// <summary>
    /// Interface for settings service
    /// </summary>
    public interface ISettingsService
    {
        Task<SettingsModel> LoadSettingsAsync();
        Task<bool> SaveSettingsAsync(SettingsModel settings);
        Task<SettingsModel> GetSettingsAsync();
        Task<bool> ExportSettingsAsync(string filePath, SettingsModel settings);
        Task<SettingsModel?> ImportSettingsAsync(string filePath);
        Task<bool> ResetToDefaultsAsync();
        Task<bool> BackupSettingsAsync();
        string GetSettingsFilePath();
        bool SettingsFileExists();
    }
}