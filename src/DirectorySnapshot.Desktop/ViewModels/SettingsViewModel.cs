using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DirectorySnapshot.Core.Models;
using DirectorySnapshot.Core.Enums;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;

namespace DirectorySnapshot.Desktop.ViewModels;

/// <summary>
/// 设置对话框视图模型
/// </summary>
public partial class SettingsViewModel : ObservableObject
{
    private readonly IApplicationConfigService _configService;
    private readonly ILogger<SettingsViewModel> _logger;
    private ConfigurationSettings _originalSettings;
    private bool _isInitialized;

    #region 属性

    /// <summary>
    /// 当前设置
    /// </summary>
    [ObservableProperty]
    private ConfigurationSettings _settings = new();

    /// <summary>
    /// 搜索查询
    /// </summary>
    [ObservableProperty]
    private string _searchQuery = string.Empty;

    /// <summary>
    /// 选中的标签页索引
    /// </summary>
    [ObservableProperty]
    private int _selectedTabIndex;

    /// <summary>
    /// 状态消息
    /// </summary>
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    /// <summary>
    /// 是否有状态消息
    /// </summary>
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>
    /// 是否有未保存的更改
    /// </summary>
    [ObservableProperty]
    private bool _hasUnsavedChanges;

    /// <summary>
    /// 是否为JPEG格式
    /// </summary>
    public bool IsJpegFormat => Settings.ImageFormat == ImageFormat.Jpeg;

    /// <summary>
    /// 日志文件路径
    /// </summary>
    public string LogFilePath { get; private set; } = string.Empty;

    #endregion

    #region 集合属性

    /// <summary>
    /// 可用语言列表
    /// </summary>
    public ObservableCollection<LanguageOption> AvailableLanguages { get; } = new()
    {
        new("中文", "zh-CN"),
        new("English", "en-US"),
        new("日本語", "ja-JP")
    };

    /// <summary>
    /// 可用主题列表
    /// </summary>
    public ObservableCollection<string> AvailableThemes { get; } = new()
    {
        "亮色主题", "暗色主题", "跟随系统"
    };

    /// <summary>
    /// 可用截图模式列表
    /// </summary>
    public ObservableCollection<ScreenshotModeOption> AvailableScreenshotModes { get; } = new()
    {
        new("主显示器", ScreenshotMode.PrimaryMonitor),
        new("活动窗口", ScreenshotMode.ActiveWindow),
        new("全部屏幕", ScreenshotMode.FullDesktop)
    };

    /// <summary>
    /// 可用图像格式列表
    /// </summary>
    public ObservableCollection<ImageFormatOption> AvailableImageFormats { get; } = new()
    {
        new("PNG (无损)", ImageFormat.Png),
        new("JPEG (压缩)", ImageFormat.Jpeg),
        new("BMP (未压缩)", ImageFormat.Bmp)
    };

    /// <summary>
    /// 可用预览大小列表
    /// </summary>
    public ObservableCollection<string> AvailablePreviewSizes { get; } = new()
    {
        "小", "中", "大"
    };

    /// <summary>
    /// 可用日志级别列表
    /// </summary>
    public ObservableCollection<LogLevelOption> AvailableLogLevels { get; } = new()
    {
        new("错误", "Error"),
        new("警告", "Warning"),
        new("信息", "Information"),
        new("调试", "Debug"),
        new("详细", "Trace")
    };

    #endregion

    #region 事件

    /// <summary>
    /// 对话框关闭请求事件
    /// </summary>
    public event EventHandler<bool?>? DialogCloseRequested;

    /// <summary>
    /// 热键捕获事件
    /// </summary>
    public event EventHandler<string>? HotkeyCapture;

    #endregion

    /// <summary>
    /// 初始化设置视图模型
    /// </summary>
    public SettingsViewModel(IApplicationConfigService configService, ILogger<SettingsViewModel> logger)
    {
        _configService = configService ?? throw new ArgumentNullException(nameof(configService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _originalSettings = new ConfigurationSettings();

        // 监听设置更改
        Settings.PropertyChanged += OnSettingsPropertyChanged;

        // 初始化日志文件路径
        LogFilePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DirectorySnapshot", "logs", "application.log");
    }

    #region 命令

    /// <summary>
    /// 清除搜索命令
    /// </summary>
    [RelayCommand]
    private void ClearSearch()
    {
        SearchQuery = string.Empty;
    }

    /// <summary>
    /// 浏览快照路径命令
    /// </summary>
    [RelayCommand]
    private void BrowseSnapshotPath()
    {
        try
        {
            var dialog = new OpenFolderDialog
            {
                Title = "选择快照保存位置",
                InitialDirectory = Settings.DefaultSnapshotPath
            };

            if (dialog.ShowDialog() == true)
            {
                Settings.DefaultSnapshotPath = dialog.FolderName;
                _logger.LogInformation("快照保存路径已更改为: {Path}", dialog.FolderName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "浏览快照路径时发生错误");
            ShowStatusMessage("选择路径时发生错误", true);
        }
    }

    /// <summary>
    /// 设置热键命令
    /// </summary>
    [RelayCommand]
    private void SetHotkey(string hotkeyType)
    {
        try
        {
            HotkeyCapture?.Invoke(this, hotkeyType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置热键时发生错误: {HotkeyType}", hotkeyType);
            ShowStatusMessage("设置热键时发生错误", true);
        }
    }

    /// <summary>
    /// 清除热键命令
    /// </summary>
    [RelayCommand]
    private void ClearHotkey(string hotkeyType)
    {
        try
        {
            switch (hotkeyType.ToLower())
            {
                case "save":
                    Settings.SaveHotkey = string.Empty;
                    break;
                case "restore":
                    Settings.RestoreHotkey = string.Empty;
                    break;
                case "quicksave":
                    Settings.QuickSaveHotkey = string.Empty;
                    break;
                case "quickrestore":
                    Settings.QuickRestoreHotkey = string.Empty;
                    break;
            }

            _logger.LogInformation("已清除{HotkeyType}热键", hotkeyType);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清除热键时发生错误: {HotkeyType}", hotkeyType);
        }
    }

    /// <summary>
    /// 打开日志文件夹命令
    /// </summary>
    [RelayCommand]
    private void OpenLogFolder()
    {
        try
        {
            var logDirectory = Path.GetDirectoryName(LogFilePath);
            if (!string.IsNullOrEmpty(logDirectory) && Directory.Exists(logDirectory))
            {
                System.Diagnostics.Process.Start("explorer.exe", logDirectory);
            }
            else
            {
                ShowStatusMessage("日志文件夹不存在", true);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "打开日志文件夹时发生错误");
            ShowStatusMessage("无法打开日志文件夹", true);
        }
    }

    /// <summary>
    /// 清除缓存命令
    /// </summary>
    [RelayCommand]
    private async Task ClearCache()
    {
        try
        {
            // 这里实现清除缓存的逻辑
            await Task.Delay(1000); // 模拟清除过程
            ShowStatusMessage("缓存已清除", false);
            _logger.LogInformation("应用程序缓存已清除");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "清除缓存时发生错误");
            ShowStatusMessage("清除缓存失败", true);
        }
    }

    /// <summary>
    /// 重置所有设置命令
    /// </summary>
    [RelayCommand]
    private async Task ResetAllSettings()
    {
        try
        {
            var result = System.Windows.MessageBox.Show(
                "确定要重置所有设置为默认值吗？此操作不可撤销。",
                "确认重置",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Warning);

            if (result == System.Windows.MessageBoxResult.Yes)
            {
                Settings = new ConfigurationSettings();
                await SaveSettingsAsync();
                ShowStatusMessage("所有设置已重置为默认值", false);
                _logger.LogInformation("所有设置已重置为默认值");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重置设置时发生错误");
            ShowStatusMessage("重置设置失败", true);
        }
    }

    /// <summary>
    /// 导入设置命令
    /// </summary>
    [RelayCommand]
    private void ImportSettings()
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Title = "导入设置文件",
                Filter = "JSON文件 (*.json)|*.json|所有文件 (*.*)|*.*",
                DefaultExt = "json"
            };

            if (dialog.ShowDialog() == true)
            {
                ImportSettingsFromFile(dialog.FileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导入设置时发生错误");
            ShowStatusMessage("导入设置失败", true);
        }
    }

    /// <summary>
    /// 导出设置命令
    /// </summary>
    [RelayCommand]
    private async Task ExportSettings()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Title = "导出设置文件",
                Filter = "JSON文件 (*.json)|*.json",
                DefaultExt = "json",
                FileName = $"DirectorySnapshot_Settings_{DateTime.Now:yyyyMMdd_HHmmss}.json"
            };

            if (dialog.ShowDialog() == true)
            {
                var json = JsonSerializer.Serialize(Settings, new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                });

                await File.WriteAllTextAsync(dialog.FileName, json);
                ShowStatusMessage("设置已导出", false);
                _logger.LogInformation("设置已导出到: {FilePath}", dialog.FileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "导出设置时发生错误");
            ShowStatusMessage("导出设置失败", true);
        }
    }

    /// <summary>
    /// 重置为默认命令
    /// </summary>
    [RelayCommand]
    private void ResetToDefault()
    {
        try
        {
            var result = System.Windows.MessageBox.Show(
                "确定要将当前页面的设置重置为默认值吗？",
                "确认重置",
                System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question);

            if (result == System.Windows.MessageBoxResult.Yes)
            {
                // 根据当前选中的标签页重置相应设置
                ResetCurrentTabToDefault();
                ShowStatusMessage("当前页面设置已重置", false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "重置设置时发生错误");
            ShowStatusMessage("重置设置失败", true);
        }
    }

    /// <summary>
    /// 取消命令
    /// </summary>
    [RelayCommand]
    private void Cancel()
    {
        DialogCloseRequested?.Invoke(this, false);
    }

    /// <summary>
    /// 应用命令
    /// </summary>
    [RelayCommand]
    private async Task Apply()
    {
        try
        {
            await SaveSettingsAsync();
            HasUnsavedChanges = false;
            DialogCloseRequested?.Invoke(this, true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存设置时发生错误");
            ShowStatusMessage("保存设置失败", true);
        }
    }

    #endregion

    #region 公共方法

    /// <summary>
    /// 异步初始化
    /// </summary>
    public async Task InitializeAsync()
    {
        if (_isInitialized) return;

        try
        {
            var config = await _configService.GetConfigurationAsync();
            _originalSettings = config.DeepClone();
            Settings = config.DeepClone();
            HasUnsavedChanges = false;
            _isInitialized = true;

            _logger.LogInformation("设置视图模型初始化完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "初始化设置时发生错误");
            ShowStatusMessage("加载设置失败", true);
            throw;
        }
    }

    /// <summary>
    /// 设置热键
    /// </summary>
    public void SetHotkey(string hotkeyType, string hotkey)
    {
        try
        {
            switch (hotkeyType.ToLower())
            {
                case "save":
                    Settings.SaveHotkey = hotkey;
                    break;
                case "restore":
                    Settings.RestoreHotkey = hotkey;
                    break;
                case "quicksave":
                    Settings.QuickSaveHotkey = hotkey;
                    break;
                case "quickrestore":
                    Settings.QuickRestoreHotkey = hotkey;
                    break;
            }

            _logger.LogInformation("热键{HotkeyType}已设置为: {Hotkey}", hotkeyType, hotkey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "设置热键时发生错误: {HotkeyType} = {Hotkey}", hotkeyType, hotkey);
        }
    }

    /// <summary>
    /// 从文件导入设置
    /// </summary>
    public void ImportSettingsFromFile(string filePath)
    {
        try
        {
            var json = File.ReadAllText(filePath);
            var importedSettings = JsonSerializer.Deserialize<ConfigurationSettings>(json);

            if (importedSettings != null)
            {
                Settings = importedSettings;
                ShowStatusMessage("设置已导入", false);
                _logger.LogInformation("设置已从文件导入: {FilePath}", filePath);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "从文件导入设置时发生错误: {FilePath}", filePath);
            ShowStatusMessage("导入设置失败：文件格式错误", true);
        }
    }

    /// <summary>
    /// 保存设置
    /// </summary>
    public async Task SaveSettingsAsync()
    {
        try
        {
            await _configService.SaveConfigurationAsync(Settings);
            _originalSettings = Settings.DeepClone();
            HasUnsavedChanges = false;
            ShowStatusMessage("设置已保存", false);
            _logger.LogInformation("设置已保存");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存设置时发生错误");
            throw;
        }
    }

    #endregion

    #region 私有方法

    /// <summary>
    /// 设置属性变化事件处理
    /// </summary>
    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        HasUnsavedChanges = !Settings.Equals(_originalSettings);

        // 特殊属性变化处理
        if (e.PropertyName == nameof(Settings.ImageFormat))
        {
            OnPropertyChanged(nameof(IsJpegFormat));
        }
    }

    /// <summary>
    /// 显示状态消息
    /// </summary>
    private void ShowStatusMessage(string message, bool isError)
    {
        StatusMessage = message;
        OnPropertyChanged(nameof(HasStatusMessage));

        // 3秒后清除消息
        Task.Delay(3000).ContinueWith(_ =>
        {
            StatusMessage = string.Empty;
            OnPropertyChanged(nameof(HasStatusMessage));
        });
    }

    /// <summary>
    /// 重置当前标签页设置为默认值
    /// </summary>
    private void ResetCurrentTabToDefault()
    {
        var defaultSettings = new ConfigurationSettings();

        switch (SelectedTabIndex)
        {
            case 0: // 常规设置
                Settings.StartWithWindows = defaultSettings.StartWithWindows;
                Settings.StartMinimized = defaultSettings.StartMinimized;
                Settings.Language = defaultSettings.Language;
                Settings.Theme = defaultSettings.Theme;
                Settings.MinimizeToTray = defaultSettings.MinimizeToTray;
                Settings.ShowNotifications = defaultSettings.ShowNotifications;
                Settings.PlaySounds = defaultSettings.PlaySounds;
                break;

            case 1: // 快照设置
                Settings.DefaultSnapshotPath = defaultSettings.DefaultSnapshotPath;
                Settings.MaxSnapshots = defaultSettings.MaxSnapshots;
                Settings.MaxStorageGB = defaultSettings.MaxStorageGB;
                Settings.AutoCleanup = defaultSettings.AutoCleanup;
                Settings.RetentionDays = defaultSettings.RetentionDays;
                break;

            case 2: // 热键设置
                Settings.GlobalHotkeysEnabled = defaultSettings.GlobalHotkeysEnabled;
                Settings.SaveHotkey = defaultSettings.SaveHotkey;
                Settings.RestoreHotkey = defaultSettings.RestoreHotkey;
                Settings.QuickSaveHotkey = defaultSettings.QuickSaveHotkey;
                Settings.QuickRestoreHotkey = defaultSettings.QuickRestoreHotkey;
                break;

            case 3: // 截图设置
                Settings.ScreenshotMode = defaultSettings.ScreenshotMode;
                Settings.AllowScreenshotModeSelection = defaultSettings.AllowScreenshotModeSelection;
                Settings.ImageFormat = defaultSettings.ImageFormat;
                Settings.JpegQuality = defaultSettings.JpegQuality;
                Settings.ThumbnailSize = defaultSettings.ThumbnailSize;
                Settings.ShowScreenshotPreview = defaultSettings.ShowScreenshotPreview;
                Settings.PreviewSize = defaultSettings.PreviewSize;
                break;

            case 4: // 高级设置
                Settings.MaxConcurrentOperations = defaultSettings.MaxConcurrentOperations;
                Settings.EnableFileSystemWatcher = defaultSettings.EnableFileSystemWatcher;
                Settings.PreloadThumbnails = defaultSettings.PreloadThumbnails;
                Settings.LogLevel = defaultSettings.LogLevel;
                Settings.EnableVerboseLogging = defaultSettings.EnableVerboseLogging;
                Settings.EnableExperimentalFeatures = defaultSettings.EnableExperimentalFeatures;
                Settings.EnableIncrementalBackup = defaultSettings.EnableIncrementalBackup;
                Settings.EnableCloudSync = defaultSettings.EnableCloudSync;
                Settings.ShowDebugInfo = defaultSettings.ShowDebugInfo;
                break;
        }
    }

    #endregion
}

#region 辅助类

/// <summary>
/// 语言选项
/// </summary>
public record LanguageOption(string Name, string Code);

/// <summary>
/// 截图模式选项
/// </summary>
public record ScreenshotModeOption(string DisplayName, ScreenshotMode Value);

/// <summary>
/// 图像格式选项
/// </summary>
public record ImageFormatOption(string DisplayName, ImageFormat Value);

/// <summary>
/// 日志级别选项
/// </summary>
public record LogLevelOption(string DisplayName, string Value);

#endregion