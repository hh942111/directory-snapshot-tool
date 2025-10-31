using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using DirectorySnapshot.App.Models;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App;

public class SnapshotDisplayItem
{
    public string SnapshotName { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int FileCount { get; set; }
    public string SizeDisplay { get; set; } = "";
    public string TimeDisplay { get; set; } = "";
    public DateTime CreationTime { get; set; }
    public string SourcePath { get; set; } = "";
    public System.Windows.Media.Imaging.BitmapImage? Thumbnail { get; set; }
    public bool IsPrioritySnapshot { get; set; }
}

public class ManagedDirectoryInfo
{
    public string Path { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public DateTime AddedTime { get; set; }
}

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly GlobalHotkeyService _hotkeyService;
    private readonly LowLevelKeyboardHookService _lowLevelHotkeyService;
    private readonly KeyboardRemapService _keyboardRemapService;
    private readonly SystemTrayService _trayService;
    private readonly ScreenshotService _screenshotService;
    private readonly Infrastructure.Gamepads.XInputGamepadService? _gamepadService;
    private readonly List<ManagedDirectoryInfo> _managedDirectories = new();
    private List<SnapshotDisplayItem> _allSnapshots = new();
    private List<SnapshotDisplayItem> _filteredSnapshots = new();
    private AppConfig _appConfig;

    // 静态属性供其他窗口访问服务
    public static KeyboardRemapService? KeyRemapService { get; private set; }

    // 保存快捷键触发时的前台窗口句柄，用于后续恢复
    private IntPtr _previousForegroundWindowFromHotkey = IntPtr.Zero;

    // 跟踪对话框是否已打开，防止重复弹出
    private bool _isSaveSnapshotDialogOpen = false;
    private bool _isRestoreSnapshotDialogOpen = false;
    private Window? _currentSaveSnapshotDialog = null;
    private Window? _currentRestoreSnapshotDialog = null;

    public MainWindow()
    {
        InitializeComponent();

        // 初始化配置
        _appConfig = AppConfig.Load();

        // 验证音频文件配置
        ValidateAudioFiles();

        // 初始化服务
        _hotkeyService = new GlobalHotkeyService();
        _lowLevelHotkeyService = new LowLevelKeyboardHookService();
        _keyboardRemapService = new KeyboardRemapService();
        KeyRemapService = _keyboardRemapService;  // 设置静态属性
        _trayService = new SystemTrayService(this);
        _screenshotService = new ScreenshotService();

        // 初始化手柄服务（如果启用）
        if (_appConfig.EnableGamepadHotkeys)
        {
            try
            {
                // 创建一个简单的logger
                var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
                var typedLogger = new Services.LoggerAdapter<Infrastructure.Gamepads.XInputGamepadService>(logger);
                _gamepadService = new Infrastructure.Gamepads.XInputGamepadService(typedLogger);

                // 订阅手柄连接事件
                _gamepadService.GamepadConnected += (s, e) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        UpdateStatus($"手柄 {e.GamepadIndex + 1} 已连接");
                    });
                };

                _gamepadService.GamepadDisconnected += (s, e) =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        UpdateStatus($"手柄 {e.GamepadIndex + 1} 已断开");
                    });
                };
            }
            catch (Exception ex)
            {
                UpdateStatus($"手柄服务初始化失败: {ex.Message}");
            }
        }

        // 注册扩展点
        RegisterExtensionPoints();

        // 设置版本信息
        SetVersionInfo();

        UpdateStatus("Application loaded successfully");

        // 加载默认源目录
        LoadDefaultSourceDirectory();

        // 设置事件处理器
        // Note: BrowseDirectoryButton and AddDirectoryButton removed from UI
        // BrowseDirectoryButton.Click += BrowseDirectoryButton_Click;
        // AddDirectoryButton.Click += AddDirectoryButton_Click;
        SaveSnapshotButton.Click += SaveSnapshotButton_Click;
        RestoreSnapshotButton.Click += RestoreSnapshotButton_Click;
        ManageSnapshotsButton.Click += ManageSnapshotsButton_Click;
        SettingsButton.Click += SettingsButton_Click;
        RecentSnapshotsListBox.SelectionChanged += RecentSnapshotsListBox_SelectionChanged;
        // Note: DirectoriesListBox removed from UI
        // DirectoriesListBox.SelectionChanged += DirectoriesListBox_SelectionChanged;

        // 搜索和过滤事件 - 重新启用代码绑定，确保事件正常工作
        SearchTextBox.TextChanged += SearchTextBox_TextChanged;
        DateFilterComboBox.SelectionChanged += DateFilterComboBox_SelectionChanged;
        ClearFilterButton.Click += ClearFilterButton_Click;

        // 删除功能事件
        DeleteSnapshotMenuItem.Click += DeleteSnapshotMenuItem_Click;
        DeleteSelectedSnapshotsMenuItem.Click += DeleteSelectedSnapshotsMenuItem_Click;
        SelectAllSnapshotsMenuItem.Click += SelectAllSnapshotsMenuItem_Click;
        RecentSnapshotsListBox.KeyDown += RecentSnapshotsListBox_KeyDown;

        // 窗口事件
        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        StateChanged += MainWindow_StateChanged;
        KeyDown += MainWindow_KeyDown;
    }

    private void UpdateStatus(string message)
    {
        if (StatusTextBlock != null)
        {
            StatusTextBlock.Text = message;
        }
    }

    private void SetVersionInfo()
    {
        try
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version?.ToString() ?? "1.0.0";
            var buildTime = GetBuildTime();

            if (VersionTextBlock != null)
            {
                VersionTextBlock.Text = $"v{version} ({buildTime:yyyy-MM-dd HH:mm})";
            }
        }
        catch (Exception ex)
        {
            if (VersionTextBlock != null)
            {
                VersionTextBlock.Text = $"v1.0.0 (Build: {DateTime.Now:MM-dd HH:mm})";
            }
        }
    }

    private DateTime GetBuildTime()
    {
        try
        {
            var assembly = System.Reflection.Assembly.GetExecutingAssembly();
            var location = assembly.Location;
            if (File.Exists(location))
            {
                return File.GetLastWriteTime(location);
            }
        }
        catch
        {
            // 如果无法获取文件时间，返回当前时间
        }
        return DateTime.Now;
    }

    /// <summary>
    /// 验证配置中的音频文件是否有效，无效时自动修复
    /// </summary>
    private void ValidateAudioFiles()
    {
        var issues = new List<string>();
        bool needSave = false;

        // 检查保存成功语音
        if (_appConfig.PlaySaveSuccessSound &&
            !string.IsNullOrEmpty(_appConfig.SaveSuccessSoundPath) &&
            _appConfig.SaveSuccessSoundPath != "DISABLED")
        {
            if (!File.Exists(_appConfig.SaveSuccessSoundPath))
            {
                issues.Add($"• 保存成功语音文件缺失：\n  {_appConfig.SaveSuccessSoundPath}");
                _appConfig.SaveSuccessSoundPath = ""; // 回退到系统默认
                needSave = true;
            }
            else if (!AppConfig.IsAudioFileValid(_appConfig.SaveSuccessSoundPath))
            {
                issues.Add($"• 保存成功语音文件格式不支持：\n  {_appConfig.SaveSuccessSoundPath}");
                _appConfig.SaveSuccessSoundPath = ""; // 回退到系统默认
                needSave = true;
            }
        }

        // 检查恢复成功语音
        if (_appConfig.PlayRestoreSuccessSound &&
            !string.IsNullOrEmpty(_appConfig.RestoreSuccessSoundPath) &&
            _appConfig.RestoreSuccessSoundPath != "DISABLED")
        {
            if (!File.Exists(_appConfig.RestoreSuccessSoundPath))
            {
                issues.Add($"• 恢复成功语音文件缺失：\n  {_appConfig.RestoreSuccessSoundPath}");
                _appConfig.RestoreSuccessSoundPath = ""; // 回退到系统默认
                needSave = true;
            }
            else if (!AppConfig.IsAudioFileValid(_appConfig.RestoreSuccessSoundPath))
            {
                issues.Add($"• 恢复成功语音文件格式不支持：\n  {_appConfig.RestoreSuccessSoundPath}");
                _appConfig.RestoreSuccessSoundPath = ""; // 回退到系统默认
                needSave = true;
            }
        }

        // 如果有问题，提示用户并保存修复后的配置
        if (issues.Any())
        {
            var message = "检测到以下语音配置问题：\n\n" +
                          string.Join("\n\n", issues) +
                          "\n\n已自动回退到系统默认声音。\n" +
                          "您可以在设置中重新配置语音文件。";

            System.Windows.MessageBox.Show(
                message,
                "语音配置警告",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            if (needSave)
            {
                _appConfig.Save();
            }
        }
    }

    /// <summary>
    /// 获取源目录（用于保存快照）
    /// </summary>
    private ManagedDirectoryInfo? GetSourceDirectory()
    {
        string? directoryPath = null;

        // 优先使用 CurrentSourceDirectory（保存快照的源目录）
        if (!string.IsNullOrWhiteSpace(_appConfig.CurrentSourceDirectory) &&
            Directory.Exists(_appConfig.CurrentSourceDirectory))
        {
            directoryPath = _appConfig.CurrentSourceDirectory;
        }
        else if (!string.IsNullOrWhiteSpace(_appConfig.CurrentTargetDirectory) &&
                 Directory.Exists(_appConfig.CurrentTargetDirectory))
        {
            // 如果源目录未配置，回退到目标目录
            directoryPath = _appConfig.CurrentTargetDirectory;
        }

        if (directoryPath != null)
        {
            return new ManagedDirectoryInfo
            {
                Path = directoryPath,
                DisplayName = Path.GetFileName(directoryPath) ?? directoryPath,
                AddedTime = DateTime.Now
            };
        }

        return _managedDirectories.FirstOrDefault();
    }

    /// <summary>
    /// 获取目标目录（用于恢复快照）
    /// </summary>
    private ManagedDirectoryInfo? GetTargetDirectory()
    {
        string? directoryPath = null;

        // 优先使用 CurrentTargetDirectory（恢复快照的目标目录）
        if (!string.IsNullOrWhiteSpace(_appConfig.CurrentTargetDirectory) &&
            Directory.Exists(_appConfig.CurrentTargetDirectory))
        {
            directoryPath = _appConfig.CurrentTargetDirectory;
        }
        else if (!string.IsNullOrWhiteSpace(_appConfig.CurrentSourceDirectory) &&
                 Directory.Exists(_appConfig.CurrentSourceDirectory))
        {
            // 如果目标目录未配置，回退到源目录
            directoryPath = _appConfig.CurrentSourceDirectory;
        }

        if (directoryPath != null)
        {
            return new ManagedDirectoryInfo
            {
                Path = directoryPath,
                DisplayName = Path.GetFileName(directoryPath) ?? directoryPath,
                AddedTime = DateTime.Now
            };
        }

        return _managedDirectories.FirstOrDefault();
    }

    // Note: BrowseDirectoryButton removed from UI - method commented out
    /*
    private void BrowseDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new System.Windows.Forms.FolderBrowserDialog();
        dialog.Description = "选择要添加的目录";
        dialog.ShowNewFolderButton = true;

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            NewDirectoryPathTextBox.Text = dialog.SelectedPath;
            UpdateStatus($"已选择目录: {dialog.SelectedPath}");
        }
    }
    */

    // Note: AddDirectoryButton and NewDirectoryPathTextBox removed from UI - method commented out
    /*
    private void AddDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var path = NewDirectoryPathTextBox.Text.Trim();
        if (string.IsNullOrEmpty(path))
        {
            System.Windows.MessageBox.Show("请输入或选择目录路径！", "输入错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!Directory.Exists(path))
        {
            System.Windows.MessageBox.Show("指定的目录不存在！", "路径错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // 检查是否已经添加过这个目录
        if (_managedDirectories.Any(d => string.Equals(d.Path, path, StringComparison.OrdinalIgnoreCase)))
        {
            System.Windows.MessageBox.Show("该目录已经在管理列表中！", "重复添加", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        // 添加新目录
        var directoryInfo = new ManagedDirectoryInfo
        {
            Path = path,
            DisplayName = System.IO.Path.GetFileName(path) ?? path,
            AddedTime = DateTime.Now
        };

        _managedDirectories.Add(directoryInfo);
        // Note: RefreshDirectoriesList() commented out as DirectoriesListBox removed from UI
        // RefreshDirectoriesList();
        SaveDirectoriesConfig();

        // 清空输入框
        NewDirectoryPathTextBox.Text = "";
        UpdateStatus($"已添加目录: {directoryInfo.DisplayName}");
    }
    */

    private void LoadDefaultSourceDirectory()
    {
        // 如果配置了默认源目录，自动添加到管理列表中
        if (!string.IsNullOrWhiteSpace(_appConfig.CurrentSourceDirectory) &&
            Directory.Exists(_appConfig.CurrentSourceDirectory))
        {
            // 检查是否已经在列表中
            var existingDirectory = _managedDirectories.FirstOrDefault(d =>
                string.Equals(d.Path, _appConfig.CurrentSourceDirectory, StringComparison.OrdinalIgnoreCase));

            if (existingDirectory == null)
            {
                var directoryInfo = new ManagedDirectoryInfo
                {
                    Path = _appConfig.CurrentSourceDirectory,
                    DisplayName = $"[默认] {System.IO.Path.GetFileName(_appConfig.CurrentSourceDirectory)}",
                    AddedTime = DateTime.Now
                };

                _managedDirectories.Insert(0, directoryInfo); // 插入到列表顶部
                // Note: RefreshDirectoriesList() commented out as DirectoriesListBox removed from UI
                // RefreshDirectoriesList();

                // 自动选择默认目录
                // Note: DirectoriesListBox removed from UI
                // DirectoriesListBox.SelectedIndex = 0;
            }
        }
    }

    // Note: DirectoriesListBox removed from UI - method commented out
    /*
    private void DirectoriesListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // 当选择目录时，应用过滤显示该目录的快照
        if (DirectoriesListBox.SelectedItem is ManagedDirectoryInfo selectedDirectory)
        {
            ApplySearchAndFilter();
            UpdateStatus($"已选择目录: {selectedDirectory.DisplayName}");
        }
        else
        {
            ApplySearchAndFilter(); // 显示所有快照
            UpdateStatus("显示所有快照");
        }
    }
    */

    private void SaveSnapshotButton_Click(object sender, RoutedEventArgs e)
    {
        // 防止重复弹出对话框 - 如果已打开，则激活现有窗口
        if (_isSaveSnapshotDialogOpen && _currentSaveSnapshotDialog != null)
        {
            try
            {
                // 将已打开的对话框窗口切换到前台
                Helpers.WindowHelper.ForceActivateWindow(_currentSaveSnapshotDialog);
                UpdateStatus("已将保存快照对话框切换到前台");
            }
            catch (Exception ex)
            {
                UpdateStatus($"激活对话框窗口失败: {ex.Message}");
            }
            return;
        }

        // 检查是否选择了目录
        // Note: DirectoriesListBox removed from UI - use default directory from config
        var selectedDirectory = GetSourceDirectory();
        if (selectedDirectory == null)
        {
            System.Windows.MessageBox.Show("请先在设置中配置默认目录。", "未配置目录",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var targetPath = selectedDirectory.Path;
        if (!Directory.Exists(targetPath))
        {
            System.Windows.MessageBox.Show($"选择的目录不存在：{targetPath}", "目录不存在",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // 使用快捷键触发时保存的前台窗口句柄
        // 如果没有（比如从UI按钮触发），则获取当前的前台窗口句柄
        var previousForegroundWindow = _previousForegroundWindowFromHotkey != IntPtr.Zero
            ? _previousForegroundWindowFromHotkey
            : Helpers.WindowHelper.GetCurrentForegroundWindow();

        Services.DiagnosticLogger.Log($"SaveSnapshotButton_Click - 前台窗口句柄: 0x{previousForegroundWindow:X}");

        // 先创建临时截图用于对话框显示
        string tempScreenshotPath = "";
        try
        {
            tempScreenshotPath = Path.Combine(Path.GetTempPath(), $"temp_screenshot_{Guid.NewGuid()}.png");

            Services.DiagnosticLogger.Log("开始截图");
            Services.DiagnosticLogger.LogWindowState("截图前", previousForegroundWindow);

            _screenshotService.CaptureScreenshot(tempScreenshotPath);

            Services.DiagnosticLogger.Log($"截图完成: {Path.GetFileName(tempScreenshotPath)}");
        }
        catch (Exception ex)
        {
            Services.DiagnosticLogger.Log($"截图失败: {ex.Message}");
            UpdateStatus($"截图失败: {ex.Message}");
        }

        try
        {
            // 清空保存的句柄，避免下次误用
            _previousForegroundWindowFromHotkey = IntPtr.Zero;

            Services.DiagnosticLogger.Log($"准备创建保存对话框 - PrevWindow: 0x{previousForegroundWindow:X}");

            // 修复：传递 MainWindow 引用，确保对话框始终能访问主窗口进行保存操作
            var saveDialog = new SaveSnapshotDialog(this, targetPath, tempScreenshotPath, previousForegroundWindow, _gamepadService);

            // 只有当主窗口可见且不是最小化状态时才设置Owner
            // 从快捷键调用时主窗口通常是隐藏的，所以不会设置Owner，避免主窗口被显示
            if (this.IsVisible && this.WindowState != WindowState.Minimized)
            {
                saveDialog.Owner = this;
            }
            else
            {
                // 确保对话框在屏幕中央显示
                saveDialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            // SaveSnapshotDialog现在自己处理保存操作和进度显示
            _isSaveSnapshotDialogOpen = true;
            _currentSaveSnapshotDialog = saveDialog;
            try
            {
                saveDialog.ShowDialog();
            }
            finally
            {
                _isSaveSnapshotDialogOpen = false;
                _currentSaveSnapshotDialog = null;
            }
        }
        finally
        {
            // 清理临时截图
            if (!string.IsNullOrEmpty(tempScreenshotPath) && File.Exists(tempScreenshotPath))
            {
                try { File.Delete(tempScreenshotPath); } catch { }
            }
        }
    }


    private async void RestoreSnapshotButton_Click(object sender, RoutedEventArgs e)
    {
        // 防止重复弹出对话框 - 如果已打开，则激活现有窗口
        if (_isRestoreSnapshotDialogOpen && _currentRestoreSnapshotDialog != null)
        {
            try
            {
                // 将已打开的对话框窗口切换到前台
                Helpers.WindowHelper.ForceActivateWindow(_currentRestoreSnapshotDialog);
                UpdateStatus("已将恢复快照对话框切换到前台");
            }
            catch (Exception ex)
            {
                UpdateStatus($"激活对话框窗口失败: {ex.Message}");
            }
            return;
        }

        try
        {
            var dialog = new RestoreSnapshotDialog(_gamepadService);

            // 只有当主窗口可见且不是最小化状态时才设置Owner
            // 从快捷键调用时主窗口通常是隐藏的，所以不会设置Owner，避免主窗口被显示
            if (this.IsVisible && this.WindowState != WindowState.Minimized)
            {
                dialog.Owner = this;
            }
            else
            {
                // 确保对话框在屏幕中央显示
                dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }

            _isRestoreSnapshotDialogOpen = true;
            _currentRestoreSnapshotDialog = dialog;
            try
            {
                if (dialog.ShowDialog() == true && dialog.SelectedSnapshot != null)
                {
                    // 执行扩展点：快照恢复前
                    // 此时前台窗口已经通过 RestoreSnapshotDialog 恢复为原窗口（游戏窗口等）
                    try
                    {
                        UpdateStatus("执行扩展点脚本...");

                        var extensionPointManager = ExtensionPointManager.Instance;
                        var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_before_restore");

                        if (!result.Success)
                        {
                            // 扩展点脚本执行失败，根据配置的错误处理策略自动处理
                            // 如果返回Success=false，说明配置为StopOnError，停止流程
                            LogService.Error($"[MainWindow] 扩展点脚本执行失败，停止流程: {result.ErrorMessage}");
                            UpdateStatus("扩展点脚本执行失败，快照恢复已取消");
                            System.Windows.MessageBox.Show(
                                $"扩展点脚本执行失败：\n{result.ErrorMessage}\n\n快照恢复已取消。",
                                "扩展点执行失败",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                            return;
                        }
                        else
                        {
                            LogService.Info("[MainWindow] 扩展点脚本执行成功");
                        }
                    }
                    catch (Exception ex)
                    {
                        // 扩展点执行异常，记录错误并停止流程
                        LogService.Error("[MainWindow] 执行扩展点异常，停止流程", ex);
                        UpdateStatus("扩展点脚本执行异常，快照恢复已取消");
                        System.Windows.MessageBox.Show(
                            $"扩展点脚本执行异常：\n{ex.Message}\n\n快照恢复已取消。",
                            "扩展点执行异常",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                        return;
                    }

                    UpdateStatus("正在恢复快照...");

                    var success = await RestoreSnapshotWithOptions(dialog.SelectedSnapshot, dialog.Options);

                    if (success)
                    {
                        UpdateStatus("快照恢复成功");
                    }
                    else
                    {
                        UpdateStatus("快照恢复失败");
                    }
                }
            }
            finally
            {
                _isRestoreSnapshotDialogOpen = false;
                _currentRestoreSnapshotDialog = null;
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"打开恢复对话框时发生错误：{ex.Message}", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("恢复对话框打开失败");
        }
    }

    private async Task<bool> RestoreSnapshotWithOptions(SnapshotDisplayItem snapshot, RestoreSnapshotDialog.RestoreOptions options)
    {
        try
        {
            var targetPath = options.TargetDirectory;
            var config = AppConfig.Load();
            var snapshotPath = Path.Combine(config.SnapshotStorageDirectory, snapshot.SnapshotName);

            // 检查快照目录是否存在
            if (!Directory.Exists(snapshotPath))
            {
                System.Windows.MessageBox.Show("快照目录不存在，可能已被删除。", "快照不存在",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // 检查目标目录权限
            if (!CheckDirectoryPermissions(targetPath))
            {
                System.Windows.MessageBox.Show($"没有访问目录 '{targetPath}' 的权限。\n\n请检查：\n1. 目录是否存在\n2. 是否有读写权限\n3. 目录是否被其他程序占用",
                    "权限错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }

            // 如果启用自动备份且目标目录存在，先创建备份
            if (options.AutoBackup && Directory.Exists(targetPath))
            {
                UpdateStatus("正在创建自动备份...");
                LogService.Info($"[DialogRestore-Simple] 开始创建自动备份 - 源路径: {targetPath}");

                try
                {
                    // 从配置获取备份存储目录
                    var backupStorageDir = config.BackupStorageDirectory;

                    // 确保备份存储目录存在
                    if (!Directory.Exists(backupStorageDir))
                    {
                        Directory.CreateDirectory(backupStorageDir);
                        LogService.Info($"[DialogRestore-Simple] 创建备份存储目录: {backupStorageDir}");
                    }

                    // 生成备份目录名称
                    var directoryName = Path.GetFileName(targetPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                    var backupName = $"{directoryName}_AutoBackup_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                    var backupPath = Path.Combine(backupStorageDir, backupName);

                    // 创建备份
                    Directory.CreateDirectory(backupPath);
                    CopyDirectory(targetPath, backupPath);

                    LogService.Info($"[DialogRestore-Simple] 已创建自动备份: {backupPath}");
                    UpdateStatus($"自动备份已创建: {backupPath}");
                }
                catch (Exception backupEx)
                {
                    LogService.Error($"[DialogRestore-Simple] 创建自动备份失败: {backupEx.Message}", backupEx);

                    var result = System.Windows.MessageBox.Show(
                        $"创建自动备份失败：{backupEx.Message}\n\n是否继续恢复操作？\n\n" +
                        "选择\"是\"将继续恢复（但没有备份）\n" +
                        "选择\"否\"将取消操作",
                        "备份失败",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
                    {
                        UpdateStatus("恢复已取消");
                        return false;
                    }
                }
            }

            // 处理现有目录
            if (Directory.Exists(targetPath))
            {
                switch (options.ConflictResolution)
                {
                    case RestoreSnapshotDialog.ConflictResolution.Skip:
                        // 跳过冲突文件，只复制不存在的文件
                        break;
                    case RestoreSnapshotDialog.ConflictResolution.Backup:
                        // 手动备份现有目录（ConflictResolution.Backup选项）
                        var backupPath = targetPath + "_backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                        try
                        {
                            Directory.Move(targetPath, backupPath);
                            System.Windows.MessageBox.Show($"原目录已备份到：{backupPath}", "备份完成",
                                MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        catch (Exception ex)
                        {
                            System.Windows.MessageBox.Show($"备份目录失败：{ex.Message}", "备份失败",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return false;
                        }
                        break;
                    case RestoreSnapshotDialog.ConflictResolution.Overwrite:
                    default:
                        // 删除现有目录
                        try
                        {
                            Directory.Delete(targetPath, true);
                        }
                        catch (Exception ex)
                        {
                            System.Windows.MessageBox.Show($"无法删除现有目录：{ex.Message}", "删除失败",
                                MessageBoxButton.OK, MessageBoxImage.Error);
                            return false;
                        }
                        break;
                }
            }

            // 恢复快照
            if (options.RestoreStructure || options.RestoreFiles)
            {
                CopyDirectoryWithOptions(snapshotPath, targetPath, options);
            }

            // 不再显示 MessageBox，因为后面会显示自定义的 NotificationWindow
            // 这样避免弹窗过多，用户体验更好

            // 设置为当前优先快照
            _appConfig.SetPrioritySnapshot(snapshot.SnapshotName);

            // 刷新快照列表以更新优先快照标记
            RefreshSnapshotsList(forceRefresh: false);

            // 显示通知窗口
            NotificationWindow.ShowNotification("快照恢复成功", $"已恢复: {snapshot.Title}");

            // 播放恢复成功语音
            if (_appConfig.PlayRestoreSuccessSound)
            {
                Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
            }

            // 执行后置扩展点:快照恢复后
            Services.DiagnosticLogger.Log("开始执行后置扩展点: snapshot_after_restore");
            try
            {
                var extensionPointManager = ExtensionPointManager.Instance;
                Services.DiagnosticLogger.Log("获取ExtensionPointManager实例成功");

                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_after_restore");
                Services.DiagnosticLogger.Log($"后置扩展点执行完成 - Success: {result.Success}, ErrorMessage: {result.ErrorMessage ?? "无"}");

                if (!result.Success)
                {
                    LogService.Warning($"后置扩展点执行失败: {result.ErrorMessage}");
                }
            }
            catch (Exception ex)
            {
                Services.DiagnosticLogger.Log($"后置扩展点执行异常: {ex.Message}");
                LogService.Error($"后置扩展点执行异常: {ex.Message}");
            }

            return true;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"恢复快照时发生错误：{ex.Message}", "恢复失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return false;
        }
    }

    public async Task RestoreSnapshotWithProgress(SnapshotDisplayItem snapshot, RestoreSnapshotDialog.RestoreOptions options, IProgressReporter progressReporter)
    {
        string? rollbackPath = null;
        bool needsRollback = false;

        try
        {
            progressReporter.ReportProgress(0, "准备恢复快照...", "初始化");

            var targetPath = options.TargetDirectory;
            var config = AppConfig.Load();
            var snapshotPath = Path.Combine(config.SnapshotStorageDirectory, snapshot.SnapshotName);

            // 如果启用自动备份且目标目录存在，先创建备份
            if (options.AutoBackup && Directory.Exists(targetPath))
            {
                progressReporter.ReportProgress(5, "创建自动备份...", "备份当前目录");

                try
                {
                    CreateAutoBackup(targetPath, progressReporter);
                }
                catch (Exception ex)
                {
                    var result = System.Windows.MessageBox.Show(
                        $"创建自动备份失败：{ex.Message}\n\n是否继续恢复操作？\n\n" +
                        "选择\"是\"将继续恢复（但没有备份）\n" +
                        "选择\"否\"将取消操作",
                        "备份失败",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);

                    if (result != MessageBoxResult.Yes)
                    {
                        progressReporter.ReportProgress(0, "操作已取消", "用户取消恢复");
                        return;
                    }
                }
            }

            // 检查快照目录是否存在
            if (!Directory.Exists(snapshotPath))
            {
                progressReporter.ReportProgress(0, "快照不存在", "快照目录已被删除");
                throw new DirectoryNotFoundException("快照目录不存在，可能已被删除。");
            }

            var baseProgress = options.AutoBackup && Directory.Exists(targetPath) ? 15 : 5;

            progressReporter.ReportProgress(baseProgress, "验证快照完整性...", "检查文件校验和");

            // 验证快照的校验和
            var (isValid, mismatchedFiles) = VerifySnapshotChecksums(snapshotPath);
            if (!isValid)
            {
                var errorMessage = "快照文件已被修改或损坏，无法保证数据完整性。\n\n";

                if (mismatchedFiles.Count > 0)
                {
                    errorMessage += "以下文件存在问题：\n\n";
                    errorMessage += string.Join("\n", mismatchedFiles.Take(10).Select(f => "- " + f));

                    if (mismatchedFiles.Count > 10)
                    {
                        errorMessage += $"\n... 以及 {mismatchedFiles.Count - 10} 个其他文件";
                    }
                }

                errorMessage += "\n\n为了数据安全，建议不要使用此快照进行恢复。";

                var result = System.Windows.MessageBox.Show(
                    errorMessage + "\n\n是否仍要继续恢复操作？（不推荐）",
                    "快照完整性验证失败",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Error);

                if (result != MessageBoxResult.Yes)
                {
                    progressReporter.ReportProgress(0, "操作已取消", "用户取消恢复");
                    return;
                }
            }

            progressReporter.ReportProgress(baseProgress, "检查目标目录权限...", "验证访问权限");

            // 检查目标目录权限
            if (!CheckDirectoryPermissions(targetPath))
            {
                progressReporter.ReportProgress(0, "权限错误", "无法访问目标目录");
                throw new UnauthorizedAccessException($"没有访问目录 '{targetPath}' 的权限。");
            }

            progressReporter.ReportProgress(baseProgress + 5, "检查文件锁定...", "检测被占用的文件");

            // 检查文件锁定
            var lockedFiles = CheckFileLocks(targetPath);
            if (lockedFiles.Count > 0)
            {
                var lockedFileList = string.Join("\n", lockedFiles.Take(10).Select(f => "- " + Path.GetFileName(f)));
                if (lockedFiles.Count > 10)
                {
                    lockedFileList += $"\n... 以及 {lockedFiles.Count - 10} 个其他文件";
                }

                var result = System.Windows.MessageBox.Show(
                    $"检测到 {lockedFiles.Count} 个文件被其他进程占用，可能导致恢复失败：\n\n{lockedFileList}\n\n" +
                    "建议关闭相关程序后再继续。\n\n是否仍要继续恢复操作？",
                    "文件被占用",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result != MessageBoxResult.Yes)
                {
                    progressReporter.ReportProgress(0, "操作已取消", "用户取消恢复");
                    return;
                }
            }

            progressReporter.ReportProgress(baseProgress + 5, "处理冲突...", "准备目标目录");

            // 处理现有目录
            if (Directory.Exists(targetPath))
            {
                // 创建临时回滚备份
                var tempDir = Path.GetTempPath();
                rollbackPath = Path.Combine(tempDir, $"DirectorySnapshot_Rollback_{Guid.NewGuid():N}");

                progressReporter.ReportProgress(baseProgress + 8, "创建回滚备份...", "保存当前状态");

                Directory.CreateDirectory(rollbackPath);
                CopyDirectory(targetPath, rollbackPath);
                needsRollback = true;

                switch (options.ConflictResolution)
                {
                    case RestoreSnapshotDialog.ConflictResolution.Backup:
                        progressReporter.ReportProgress(baseProgress + 10, "备份现有文件...", "创建备份目录");
                        var backupPath = targetPath + "_backup_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                        Directory.Move(targetPath, backupPath);
                        Directory.CreateDirectory(targetPath);
                        break;
                    case RestoreSnapshotDialog.ConflictResolution.Overwrite:
                        progressReporter.ReportProgress(baseProgress + 10, "清理目标目录...", "删除现有文件");
                        Directory.Delete(targetPath, true);
                        Directory.CreateDirectory(targetPath);
                        break;
                }
            }
            else
            {
                Directory.CreateDirectory(targetPath);
            }

            progressReporter.ReportProgress(baseProgress + 15, "开始恢复文件...", "分析快照内容");

            // 使用带进度的复制方法
            CopyDirectoryWithOptionsAndProgress(snapshotPath, targetPath, options, progressReporter);

            if (progressReporter.IsCancellationRequested)
            {
                progressReporter.ReportProgress(0, "操作已取消", "");
                return;
            }

            progressReporter.ReportProgress(100, "恢复完成", $"快照已成功恢复到: {targetPath}");

            // 成功完成，清理临时回滚备份
            if (rollbackPath != null && Directory.Exists(rollbackPath))
            {
                try
                {
                    Directory.Delete(rollbackPath, true);
                }
                catch
                {
                    // 忽略清理失败
                }
            }

            needsRollback = false;

            // 更新UI (移除系统托盘通知，因为会有对话框显示)
            Dispatcher.Invoke(() => {
                UpdateStatus("快照恢复成功");

                // 设置为当前优先快照
                _appConfig.SetPrioritySnapshot(snapshot.SnapshotName);

                // 刷新快照列表以更新优先快照标记
                RefreshSnapshotsList(forceRefresh: false);

                // 显示通知窗口
                NotificationWindow.ShowNotification("快照恢复成功", $"已恢复: {snapshot.Title}");

                // 播放恢复成功语音
                if (_appConfig.PlayRestoreSuccessSound)
                {
                    Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
                }
            });

            // 执行后置扩展点:快照恢复后
            Services.DiagnosticLogger.Log("开始执行后置扩展点: snapshot_after_restore");
            try
            {
                var extensionPointManager = ExtensionPointManager.Instance;
                Services.DiagnosticLogger.Log("获取ExtensionPointManager实例成功");

                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_after_restore");
                Services.DiagnosticLogger.Log($"后置扩展点执行完成 - Success: {result.Success}, ErrorMessage: {result.ErrorMessage ?? "无"}");

                if (!result.Success)
                {
                    LogService.Warning($"后置扩展点执行失败: {result.ErrorMessage}");
                }
            }
            catch (Exception ex2)
            {
                Services.DiagnosticLogger.Log($"后置扩展点执行异常: {ex2.Message}");
                LogService.Error($"后置扩展点执行异常: {ex2.Message}");
            }
        }
        catch (Exception ex)
        {
            progressReporter.ReportProgress(0, "恢复失败", $"错误: {ex.Message}");

            // 如果需要回滚且有回滚备份
            if (needsRollback && rollbackPath != null && Directory.Exists(rollbackPath))
            {
                try
                {
                    progressReporter.ReportProgress(0, "正在回滚...", "恢复原始状态");

                    var targetPath = options.TargetDirectory;

                    // 删除失败的恢复内容
                    if (Directory.Exists(targetPath))
                    {
                        Directory.Delete(targetPath, true);
                    }

                    // 从回滚备份恢复
                    Directory.Move(rollbackPath, targetPath);

                    progressReporter.ReportProgress(0, "已回滚", "已恢复到操作前的状态");

                    Dispatcher.Invoke(() => {
                        UpdateStatus("恢复失败，已回滚到原始状态");
                    });
                }
                catch (Exception rollbackEx)
                {
                    progressReporter.ReportProgress(0, "回滚失败", $"错误: {rollbackEx.Message}");

                    Dispatcher.Invoke(() => {
                        System.Windows.MessageBox.Show(
                            $"恢复失败，回滚也失败。\n\n原始错误: {ex.Message}\n\n回滚错误: {rollbackEx.Message}\n\n" +
                            $"回滚备份位置: {rollbackPath}\n\n请手动检查并恢复数据。",
                            "严重错误",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    });
                }
            }
            else
            {
                Dispatcher.Invoke(() => {
                    UpdateStatus("快照恢复失败");
                });
            }

            throw;
        }
    }

    private void CreateAutoBackup(string targetPath, IProgressReporter progressReporter)
    {
        try
        {
            LogService.Info($"[DialogRestore] 开始创建自动备份 - 源路径: {targetPath}");

            // 从配置获取备份存储目录
            var config = AppConfig.Load();
            var backupStorageDir = config.BackupStorageDirectory;

            LogService.Info($"[DialogRestore] 备份存储目录: {backupStorageDir}");

            // 确保备份存储目录存在
            if (!Directory.Exists(backupStorageDir))
            {
                Directory.CreateDirectory(backupStorageDir);
                LogService.Info($"[DialogRestore] 创建备份存储目录: {backupStorageDir}");
            }

            // 生成备份目录名称（包含原始目录名以便识别）
            var directoryName = Path.GetFileName(targetPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var backupName = $"{directoryName}_AutoBackup_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
            var backupPath = Path.Combine(backupStorageDir, backupName);

            progressReporter.ReportProgress(5, "创建自动备份...", $"备份到: {backupName}");

            // 创建备份目录并复制内容
            Directory.CreateDirectory(backupPath);

            // 使用简单的复制方法进行备份，不显示详细进度以免混淆用户
            CopyDirectory(targetPath, backupPath);

            progressReporter.ReportProgress(10, "自动备份完成", $"已备份到: {backupName}");

            LogService.Info($"[DialogRestore] 已创建自动备份: {backupPath}");

            // 在UI线程显示备份成功通知
            Dispatcher.Invoke(() => {
                UpdateStatus($"自动备份已创建: {backupPath}");
            });
        }
        catch (Exception ex)
        {
            LogService.Error($"[DialogRestore] 创建自动备份失败: {ex.Message}", ex);
            progressReporter.ReportProgress(0, "备份失败", $"错误: {ex.Message}");
            throw new Exception($"创建自动备份失败: {ex.Message}", ex);
        }
    }

    private void CopyDirectoryWithOptionsAndProgress(string sourceDir, string destDir, RestoreSnapshotDialog.RestoreOptions options, IProgressReporter progressReporter)
    {
        try
        {
            // 确定起始进度值（根据是否有自动备份）
            var startProgress = options.AutoBackup ? 20 : 10;

            // 计算总文件数量
            var allFiles = GetAllFilesWithOptions(sourceDir, options);
            var totalFiles = allFiles.Count;
            var startTime = DateTime.Now;
            var processedFiles = 0;

            progressReporter.ReportProgress(startProgress, "创建目录结构...", $"总计 {totalFiles} 个文件");

            // 创建目录结构
            if (options.RestoreStructure)
            {
                CopyDirectoryStructureWithOptions(sourceDir, destDir, options);
            }

            progressReporter.ReportProgress(startProgress + 5, "开始恢复文件...", $"总计 {totalFiles} 个文件");

            // 复制文件
            if (options.RestoreFiles)
            {
                foreach (var sourceFile in allFiles)
                {
                    if (progressReporter.IsCancellationRequested)
                    {
                        progressReporter.ReportProgress(processedFiles * 75 / totalFiles + startProgress + 5, "操作已取消", "");
                        return;
                    }

                    var relativePath = Path.GetRelativePath(sourceDir, sourceFile);
                    var destFile = Path.Combine(destDir, relativePath);

                    // 跳过元数据文件
                    var fileName = Path.GetFileName(sourceFile);
                    if (fileName == "_screenshot.png" || fileName == "_snapshot_metadata.txt")
                    {
                        continue;
                    }

                    try
                    {
                        // 处理文件冲突
                        if (File.Exists(destFile) && options.ConflictResolution == RestoreSnapshotDialog.ConflictResolution.Skip)
                        {
                            processedFiles++;
                            continue;
                        }

                        // 确保目标目录存在
                        var destFileDir = Path.GetDirectoryName(destFile);
                        if (!string.IsNullOrEmpty(destFileDir) && !Directory.Exists(destFileDir))
                        {
                            Directory.CreateDirectory(destFileDir);
                        }

                        File.Copy(sourceFile, destFile, true);
                        processedFiles++;

                        var progress = processedFiles * 75 / totalFiles + startProgress + 5;
                        var elapsed = DateTime.Now - startTime;
                        var estimatedTotal = elapsed.TotalSeconds * totalFiles / processedFiles;
                        var remaining = TimeSpan.FromSeconds(estimatedTotal - elapsed.TotalSeconds);

                        var fileDisplayName = Path.GetFileName(sourceFile);
                        progressReporter.ReportProgress(progress, "正在恢复文件...", $"恢复: {fileDisplayName} ({processedFiles}/{totalFiles})");

                        if (remaining.TotalSeconds > 0)
                        {
                            progressReporter.ReportTimeEstimate(remaining);
                        }
                    }
                    catch (Exception ex)
                    {
                        // 记录文件恢复失败，但继续处理其他文件
                        progressReporter.ReportProgress(processedFiles * 75 / totalFiles + startProgress + 5, "文件恢复出错", $"跳过文件: {Path.GetFileName(sourceFile)}");
                    }
                }
            }

            progressReporter.ReportProgress(100, "恢复完成", $"成功恢复 {processedFiles} 个文件");
        }
        catch (Exception ex)
        {
            progressReporter.ReportProgress(0, "恢复失败", $"错误: {ex.Message}");
            throw;
        }
    }

    private List<string> GetAllFilesWithOptions(string directory, RestoreSnapshotDialog.RestoreOptions options)
    {
        var files = new List<string>();

        try
        {
            if (options.RestoreFiles)
            {
                foreach (var file in Directory.GetFiles(directory))
                {
                    files.Add(file);
                }
            }

            if (options.RestoreStructure)
            {
                foreach (var subDir in Directory.GetDirectories(directory))
                {
                    files.AddRange(GetAllFilesWithOptions(subDir, options));
                }
            }
        }
        catch
        {
            // 忽略访问被拒绝的目录
        }

        return files;
    }

    private void CopyDirectoryStructureWithOptions(string sourceDir, string destDir, RestoreSnapshotDialog.RestoreOptions options)
    {
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);

        if (options.RestoreStructure)
        {
            foreach (var subDir in Directory.GetDirectories(sourceDir))
            {
                var dirName = Path.GetFileName(subDir);
                var destSubDir = Path.Combine(destDir, dirName);
                CopyDirectoryStructureWithOptions(subDir, destSubDir, options);
            }
        }
    }

    private void CopyDirectoryWithOptions(string sourceDir, string destDir, RestoreSnapshotDialog.RestoreOptions options)
    {
        // 创建目标目录
        if (!Directory.Exists(destDir))
            Directory.CreateDirectory(destDir);

        // 复制子目录
        if (options.RestoreStructure)
        {
            foreach (var dirPath in Directory.GetDirectories(sourceDir))
            {
                var dirName = Path.GetFileName(dirPath);
                var destDirPath = Path.Combine(destDir, dirName);
                CopyDirectoryWithOptions(dirPath, destDirPath, options);
            }
        }

        // 复制文件
        if (options.RestoreFiles)
        {
            foreach (var filePath in Directory.GetFiles(sourceDir))
            {
                var fileName = Path.GetFileName(filePath);

                // 跳过元数据文件
                if (fileName == "_screenshot.png" || fileName == "_snapshot_metadata.txt")
                    continue;

                var destFilePath = Path.Combine(destDir, fileName);

                // 处理文件冲突
                if (File.Exists(destFilePath) && options.ConflictResolution == RestoreSnapshotDialog.ConflictResolution.Skip)
                    continue;

                File.Copy(filePath, destFilePath, true);
            }
        }
    }

    private void ManageSnapshotsButton_Click(object sender, RoutedEventArgs e)
    {
        var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

        if (Directory.Exists(snapshotsDir))
        {
            try
            {
                System.Diagnostics.Process.Start("explorer.exe", snapshotsDir);
                UpdateStatus("已打开快照管理文件夹");
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"无法打开快照文件夹：\n{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        else
        {
            System.Windows.MessageBox.Show("还没有创建任何快照。", "快照文件夹不存在",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void RecentSnapshotsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var selectedCount = RecentSnapshotsListBox.SelectedItems.Count;

        if (selectedCount > 0)
        {
            // 更新选择数量显示
            SelectionCountTextBlock.Text = $"已选择 {selectedCount} 个快照";

            // 显示删除按钮
            DeleteSelectedButton.Visibility = Visibility.Visible;

            // 更新状态栏
            if (selectedCount == 1)
            {
                UpdateStatus("已选择 1 个快照 - 点击\"还原快照\"进行还原，或使用删除按钮删除");
            }
            else
            {
                UpdateStatus($"已选择 {selectedCount} 个快照 - 可以批量删除");
            }
        }
        else
        {
            // 清除选择数量显示
            SelectionCountTextBlock.Text = "";

            // 隐藏删除按钮
            DeleteSelectedButton.Visibility = Visibility.Collapsed;

            // 恢复默认状态
            UpdateStatus("就绪 - 选择快照进行操作");
        }
    }

    private void CopyDirectory(string sourceDir, string destDir, bool excludeMetadata = false)
    {
        Directory.CreateDirectory(destDir);

        // 复制文件
        foreach (string file in Directory.GetFiles(sourceDir))
        {
            string fileName = Path.GetFileName(file);

            // 如果需要排除元数据文件
            if (excludeMetadata && (fileName == "_screenshot.png" || fileName == "_snapshot_metadata.txt"))
            {
                continue; // 跳过元数据文件
            }

            string destFile = Path.Combine(destDir, fileName);
            File.Copy(file, destFile, true);
        }

        // 复制子目录
        foreach (string subdir in Directory.GetDirectories(sourceDir))
        {
            string destSubdir = Path.Combine(destDir, Path.GetFileName(subdir));
            CopyDirectory(subdir, destSubdir, excludeMetadata);
        }
    }

    private void CopyDirectoryWithProgress(string sourceDir, string destDir, IProgressReporter? progressReporter = null, bool excludeMetadata = false)
    {
        try
        {
            // 首先计算总文件数量
            var allFiles = GetAllFiles(sourceDir, excludeMetadata);
            var totalFiles = allFiles.Count;
            var startTime = DateTime.Now;
            var processedFiles = 0;

            progressReporter?.ReportProgress(0, "正在创建目录结构...", $"总计 {totalFiles} 个文件");

            // 创建目录结构
            CopyDirectoryStructure(sourceDir, destDir, excludeMetadata);

            progressReporter?.ReportProgress(5, "开始复制文件...", $"总计 {totalFiles} 个文件");

            // 复制文件并报告进度
            foreach (var sourceFile in allFiles)
            {
                if (progressReporter?.IsCancellationRequested == true)
                {
                    progressReporter.ReportProgress(processedFiles * 100 / totalFiles, "操作已取消", "");
                    return;
                }

                var relativePath = Path.GetRelativePath(sourceDir, sourceFile);
                var destFile = Path.Combine(destDir, relativePath);

                // 确保目标目录存在
                var destFileDir = Path.GetDirectoryName(destFile);
                if (!string.IsNullOrEmpty(destFileDir) && !Directory.Exists(destFileDir))
                {
                    Directory.CreateDirectory(destFileDir);
                }

                try
                {
                    File.Copy(sourceFile, destFile, true);
                    processedFiles++;

                    var progress = processedFiles * 100 / totalFiles;
                    var elapsed = DateTime.Now - startTime;
                    var estimatedTotal = elapsed.TotalSeconds * totalFiles / processedFiles;
                    var remaining = TimeSpan.FromSeconds(estimatedTotal - elapsed.TotalSeconds);

                    var fileName = Path.GetFileName(sourceFile);
                    progressReporter?.ReportProgress(progress, $"正在复制文件...", $"复制: {fileName} ({processedFiles}/{totalFiles})");

                    if (remaining.TotalSeconds > 0)
                    {
                        progressReporter?.ReportTimeEstimate(remaining);
                    }
                }
                catch (Exception ex)
                {
                    // 记录文件复制失败，但继续处理其他文件
                    progressReporter?.ReportProgress(processedFiles * 100 / totalFiles, "文件复制出错", $"跳过文件: {Path.GetFileName(sourceFile)}");
                }
            }

            progressReporter?.ReportProgress(100, "复制完成", $"成功复制 {processedFiles} 个文件");
        }
        catch (Exception ex)
        {
            progressReporter?.ReportProgress(0, "复制失败", $"错误: {ex.Message}");
            throw;
        }
    }

    private List<string> GetAllFiles(string directory, bool excludeMetadata)
    {
        var files = new List<string>();

        try
        {
            foreach (var file in Directory.GetFiles(directory))
            {
                var fileName = Path.GetFileName(file);
                if (excludeMetadata && (fileName == "_screenshot.png" || fileName == "_snapshot_metadata.txt"))
                {
                    continue;
                }
                files.Add(file);
            }

            foreach (var subDir in Directory.GetDirectories(directory))
            {
                files.AddRange(GetAllFiles(subDir, excludeMetadata));
            }
        }
        catch
        {
            // 忽略访问被拒绝的目录
        }

        return files;
    }

    private void CopyDirectoryStructure(string sourceDir, string destDir, bool excludeMetadata)
    {
        Directory.CreateDirectory(destDir);

        foreach (var subDir in Directory.GetDirectories(sourceDir))
        {
            var dirName = Path.GetFileName(subDir);
            var destSubDir = Path.Combine(destDir, dirName);
            CopyDirectoryStructure(subDir, destSubDir, excludeMetadata);
        }
    }

    private void RefreshSnapshotsDisplay()
    {
        try
        {
            var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

            var displayItems = new List<SnapshotDisplayItem>();

            if (Directory.Exists(snapshotsDir))
            {
                var snapshots = Directory.GetDirectories(snapshotsDir)
                    .OrderByDescending(d => Directory.GetCreationTime(d))
                    .Take(10);

                foreach (var snapshot in snapshots)
                {
                    try
                    {
                        var snapshotName = Path.GetFileName(snapshot);
                        var createdTime = Directory.GetCreationTime(snapshot);

                        // 读取元数据
                        var metadataPath = Path.Combine(snapshot, "_snapshot_metadata.txt");
                        var title = snapshotName;
                        var description = "";
                        var fileCount = 0;

                        if (File.Exists(metadataPath))
                        {
                            var metadata = File.ReadAllText(metadataPath);
                            var lines = metadata.Split('\n');

                            foreach (var line in lines)
                            {
                                if (line.StartsWith("快照标题: "))
                                    title = line.Substring("快照标题: ".Length).Trim();
                                else if (line.StartsWith("描述: "))
                                    description = line.Substring("描述: ".Length).Trim();
                                else if (line.StartsWith("文件数量: "))
                                    int.TryParse(line.Substring("文件数量: ".Length).Trim(), out fileCount);
                            }
                        }
                        else
                        {
                            // 如果没有元数据，计算文件数量
                            fileCount = Directory.GetFiles(snapshot, "*", SearchOption.AllDirectories)
                                .Where(f => !Path.GetFileName(f).StartsWith("_")).Count();
                        }

                        // 计算大小
                        var size = GetDirectorySize(snapshot);
                        var sizeDisplay = size < 1 ? $"{size * 1024:F0} KB" : $"{size:F1} MB";

                        // 格式化时间显示
                        var timeSpan = DateTime.Now - createdTime;
                        var timeDisplay = timeSpan.TotalDays >= 1 ?
                            $"{(int)timeSpan.TotalDays} 天前" :
                            timeSpan.TotalHours >= 1 ?
                            $"{(int)timeSpan.TotalHours} 小时前" :
                            $"{(int)timeSpan.TotalMinutes} 分钟前";

                        var displayItem = new SnapshotDisplayItem
                        {
                            SnapshotName = snapshotName,
                            Title = title,
                            Description = description,
                            FileCount = fileCount,
                            SizeDisplay = sizeDisplay,
                            TimeDisplay = timeDisplay,
                            CreationTime = createdTime
                        };

                        displayItems.Add(displayItem);
                    }
                    catch (Exception ex)
                    {
                        // 如果处理某个快照失败，跳过它
                        UpdateStatus($"加载快照失败: {Path.GetFileName(snapshot)} - {ex.Message}");
                    }
                }
            }

            RecentSnapshotsListBox.ItemsSource = displayItems;
        }
        catch (Exception ex)
        {
            UpdateStatus($"刷新快照列表失败: {ex.Message}");
        }
    }

    private string ExtractSnapshotName(object? selectedItem)
    {
        if (selectedItem is SnapshotDisplayItem displayItem)
        {
            return displayItem.SnapshotName;
        }
        else if (selectedItem is ListBoxItem listBoxItem)
        {
            // 向后兼容性支持
            if (listBoxItem.Content is StackPanel panel)
            {
                var titleBlock = panel.Children.OfType<TextBlock>().FirstOrDefault();
                if (titleBlock != null)
                {
                    var titleText = titleBlock.Text;
                    return titleText.Replace("📸 ", "").Trim();
                }
            }
        }
        return "";
    }

    private bool CheckDirectoryPermissions(string directoryPath)
    {
        try
        {
            // 检查父目录是否存在和可访问
            var parentDir = Path.GetDirectoryName(directoryPath);
            if (parentDir != null && !Directory.Exists(parentDir))
            {
                UpdateStatus($"父目录不存在: {parentDir}");
                return false;
            }

            // 如果目录存在，检查读写权限
            if (Directory.Exists(directoryPath))
            {
                UpdateStatus($"目录存在，检查权限: {directoryPath}");

                // 尝试在目录中创建一个临时文件来测试写权限
                var testFile = Path.Combine(directoryPath, $"test_write_{Guid.NewGuid()}.tmp");
                try
                {
                    File.WriteAllText(testFile, "test");
                    File.Delete(testFile);
                    UpdateStatus("写权限测试通过");
                }
                catch (Exception ex)
                {
                    UpdateStatus($"写权限测试失败: {ex.Message}");
                    return false;
                }

                // 尝试获取目录信息来测试读权限
                try
                {
                    var dirInfo = new DirectoryInfo(directoryPath);
                    var files = dirInfo.GetFiles();
                    var dirs = dirInfo.GetDirectories();
                    UpdateStatus("读权限测试通过");
                }
                catch (Exception ex)
                {
                    UpdateStatus($"读权限测试失败: {ex.Message}");
                    return false;
                }

                // 关键：测试目录移动权限
                try
                {
                    var testDir = Path.Combine(parentDir ?? "", $"test_move_{Guid.NewGuid()}");
                    Directory.CreateDirectory(testDir);
                    var testMoveTarget = testDir + "_moved";
                    Directory.Move(testDir, testMoveTarget);
                    Directory.Delete(testMoveTarget);
                    UpdateStatus("目录移动权限测试通过");
                }
                catch (Exception ex)
                {
                    UpdateStatus($"目录移动权限测试失败: {ex.Message}");
                    return false;
                }
            }
            else
            {
                UpdateStatus($"目录不存在，检查创建权限: {directoryPath}");
                // 如果目录不存在，检查是否可以创建
                try
                {
                    Directory.CreateDirectory(directoryPath);
                    Directory.Delete(directoryPath);
                    UpdateStatus("目录创建权限测试通过");
                }
                catch (Exception ex)
                {
                    UpdateStatus($"目录创建权限测试失败: {ex.Message}");
                    return false;
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            UpdateStatus($"权限检查异常: {ex.Message}");
            return false;
        }
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        // 重新加载配置，确保使用最新值（防止覆盖用户在设置中的修改）
        _appConfig = AppConfig.Load();

        // 验证并更新当前优先快照
        _appConfig.ValidateAndUpdatePrioritySnapshot();
        _appConfig.Save();

        // 根据配置初始化对应的热键服务
        if (_appConfig.HotkeyMode == "GameMode")
        {
            // 游戏模式：使用低级键盘钩子
            _lowLevelHotkeyService.Initialize();
            System.Diagnostics.Debug.WriteLine("[HOTKEY] 使用游戏模式 (低级键盘钩子)");
        }
        else
        {
            // 标准模式：使用 RegisterHotKey API
            _hotkeyService.Initialize(this);
            System.Diagnostics.Debug.WriteLine("[HOTKEY] 使用标准模式 (RegisterHotKey API)");
        }

        // 注册全局热键
        RegisterHotkeys();

        // 更新重要信息区域的快捷键显示
        UpdateHotkeyDisplay();

        // 初始化键盘重映射服务
        _keyboardRemapService.Initialize();
        System.Diagnostics.Debug.WriteLine("[KEY REMAP] 键盘重映射服务已初始化");

        // 初始化系统托盘
        _trayService.Initialize();

        // 更新当前目录显示
        UpdateCurrentDirectoryDisplay();

        // 加载快照数据用于筛选 (调用1889行的方法)
        RefreshSnapshotsList();
    }

    /// <summary>
    /// 更新重要信息区域的快捷键显示
    /// </summary>
    private void UpdateHotkeyDisplay()
    {
        QuickSaveHotkeyRun.Text = _appConfig.QuickSaveHotkey;
        SuperQuickSaveHotkeyRun.Text = _appConfig.SuperQuickSaveHotkey;
        QuickRestoreHotkeyRun.Text = _appConfig.QuickRestoreHotkey;
        SuperQuickRestoreHotkeyRun.Text = _appConfig.SuperQuickRestoreHotkey;
        ShowHideWindowHotkeyRun.Text = _appConfig.ShowHideWindowHotkey;
    }

    private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        // 隐藏到系统托盘而不是关闭
        e.Cancel = true;
        Hide();
        _trayService.ShowBalloonTip("Directory Snapshot", "应用程序已最小化到系统托盘");
    }

    private void MainWindow_StateChanged(object sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
        }
    }

    private void MainWindow_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // 按ESC键最小化到托盘
        if (e.Key == Key.Escape)
        {
            // 检查是否有对话框打开，如果有则不处理ESC键（让对话框自己处理）
            var openedWindows = System.Windows.Application.Current.Windows.OfType<Window>()
                .Where(w => w != this && w.IsVisible).ToList();

            if (openedWindows.Count == 0)
            {
                // 没有其他窗口打开，最小化到托盘
                Hide();
                _trayService.ShowBalloonTip("Directory Snapshot", "按ESC键已最小化到系统托盘");
                e.Handled = true;
            }
        }
    }

    public void ReallyClose()
    {
        // 真正关闭应用程序，不触发取消逻辑
        Closing -= MainWindow_Closing;

        // 清理手柄服务
        _gamepadService?.Dispose();

        System.Windows.Application.Current.Shutdown();
    }

    /// <summary>
    /// 统一的热键注册方法，根据配置选择使用标准模式或游戏模式
    /// </summary>
    private bool RegisterHotkeyUnified(int id, ModifierKeys modifiers, Key key, Action action, string description)
    {
        if (_appConfig.HotkeyMode == "GameMode")
        {
            // 游戏模式：使用低级键盘钩子（不需要 id 参数）
            return _lowLevelHotkeyService.RegisterHotkey(modifiers, key, action, description);
        }
        else
        {
            // 标准模式：使用 RegisterHotKey API
            return _hotkeyService.RegisterHotkey(id, modifiers, key, action, description);
        }
    }

    private void RegisterHotkeys()
    {
        try
        {
            // 清空之前注册的所有热键，避免重复注册导致误报
            if (_appConfig.HotkeyMode == "GameMode")
            {
                _lowLevelHotkeyService.ClearAllHotkeys();
            }
            else
            {
                // 标准模式下也需要清理（如果有DisableAllHotkeys方法的话）
                // _hotkeyService.DisableAllHotkeys();
            }

            int hotkeyId = 1;
            var successHotkeys = new List<string>();
            var failedHotkeys = new List<string>();
            var modeName = _appConfig.HotkeyMode == "GameMode" ? "游戏模式" : "标准模式";

            // 注册配置的快速保存快捷键（对话框模式）
            var quickSaveHotkey = GlobalHotkeyService.ParseHotkeyString(_appConfig.QuickSaveHotkey);
            if (quickSaveHotkey.HasValue)
            {
                bool success = RegisterHotkeyUnified(hotkeyId++, quickSaveHotkey.Value.modifiers, quickSaveHotkey.Value.key, () =>
                {
                    // 在快捷键触发的第一时间获取当前前台窗口（通常是游戏窗口）
                    // 必须在 Dispatcher.Invoke 之前获取，避免获取到主窗口或对话框
                    var foregroundWindow = Helpers.WindowHelper.GetCurrentForegroundWindow();

                    Dispatcher.Invoke(() =>
                    {
                        // 保存前台窗口句柄
                        _previousForegroundWindowFromHotkey = foregroundWindow;

                        var defaultDir = GetSourceDirectory();
                        if (defaultDir != null)
                        {
                            SaveSnapshotButton_Click(this, new RoutedEventArgs());
                        }
                        else
                        {
                            Show();
                            WindowState = WindowState.Normal;
                            Activate();
                            UpdateStatus("请先在设置中配置默认目录");
                        }
                    });
                }, "快速保存");

                if (success)
                    successHotkeys.Add($"{_appConfig.QuickSaveHotkey} (快速保存)");
                else
                    failedHotkeys.Add($"{_appConfig.QuickSaveHotkey} (快速保存)");
            }

            // 注册配置的极速保存快捷键（直接保存，无对话框）
            var superQuickSaveHotkey = GlobalHotkeyService.ParseHotkeyString(_appConfig.SuperQuickSaveHotkey);
            if (superQuickSaveHotkey.HasValue)
            {
                bool saveSuccess = RegisterHotkeyUnified(hotkeyId++, superQuickSaveHotkey.Value.modifiers, superQuickSaveHotkey.Value.key, () =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        var defaultDir = GetSourceDirectory();
                        if (defaultDir != null)
                        {
                            QuickSaveSnapshot();
                        }
                        else
                        {
                            Show();
                            WindowState = WindowState.Normal;
                            Activate();
                            UpdateStatus("请先在设置中配置默认目录");
                        }
                    });
                }, "极速保存");

                if (saveSuccess)
                    successHotkeys.Add($"{_appConfig.SuperQuickSaveHotkey} (极速保存)");
                else
                    failedHotkeys.Add($"{_appConfig.SuperQuickSaveHotkey} (极速保存)");
            }

            // 注册配置的快速恢复快捷键（对话框模式）
            var quickRestoreHotkey = GlobalHotkeyService.ParseHotkeyString(_appConfig.QuickRestoreHotkey);
            if (quickRestoreHotkey.HasValue)
            {
                bool restoreSuccess = RegisterHotkeyUnified(hotkeyId++, quickRestoreHotkey.Value.modifiers, quickRestoreHotkey.Value.key, () =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        // 不自动显示主窗口，直接打开恢复对话框
                        // 这样在主窗口最小化时，对话框会独立显示
                        RestoreSnapshotButton_Click(this, new RoutedEventArgs());
                    });
                }, "快速恢复");

                if (restoreSuccess)
                    successHotkeys.Add($"{_appConfig.QuickRestoreHotkey} (快速恢复)");
                else
                    failedHotkeys.Add($"{_appConfig.QuickRestoreHotkey} (快速恢复)");
            }

            // 注册配置的极速恢复快捷键（恢复最新快照）
            var superQuickRestoreHotkey = GlobalHotkeyService.ParseHotkeyString(_appConfig.SuperQuickRestoreHotkey);
            if (superQuickRestoreHotkey.HasValue)
            {
                bool superRestoreSuccess = RegisterHotkeyUnified(hotkeyId++, superQuickRestoreHotkey.Value.modifiers, superQuickRestoreHotkey.Value.key, () =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        QuickRestoreSnapshot();
                    });
                }, "极速恢复");

                if (superRestoreSuccess)
                    successHotkeys.Add($"{_appConfig.SuperQuickRestoreHotkey} (极速恢复)");
                else
                    failedHotkeys.Add($"{_appConfig.SuperQuickRestoreHotkey} (极速恢复)");
            }

            // 注册配置的显示/隐藏窗口快捷键
            Services.DiagnosticLogger.Log($"准备注册显示/隐藏窗口快捷键: {_appConfig.ShowHideWindowHotkey}");
            var showHideHotkey = GlobalHotkeyService.ParseHotkeyString(_appConfig.ShowHideWindowHotkey);
            if (showHideHotkey.HasValue)
            {
                Services.DiagnosticLogger.Log($"解析快捷键成功 - Modifiers: {showHideHotkey.Value.modifiers}, Key: {showHideHotkey.Value.key}");
                bool showHideSuccess = RegisterHotkeyUnified(hotkeyId++, showHideHotkey.Value.modifiers, showHideHotkey.Value.key, () =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        ToggleWindowVisibility();
                    });
                }, "显示/隐藏窗口");

                if (showHideSuccess)
                {
                    Services.DiagnosticLogger.Log("显示/隐藏窗口快捷键注册成功");
                    successHotkeys.Add($"{_appConfig.ShowHideWindowHotkey} (显示/隐藏窗口)");
                }
                else
                {
                    Services.DiagnosticLogger.Log("显示/隐藏窗口快捷键注册失败");
                    failedHotkeys.Add($"{_appConfig.ShowHideWindowHotkey} (显示/隐藏窗口)");
                }
            }
            else
            {
                Services.DiagnosticLogger.Log($"显示/隐藏窗口快捷键解析失败: {_appConfig.ShowHideWindowHotkey}");
            }

            // 注册手柄快捷键（如果启用）
            if (_gamepadService != null && _appConfig.EnableGamepadHotkeys)
            {
                RegisterGamepadHotkeys(successHotkeys, failedHotkeys);
            }

            // 构建状态消息
            string statusMessage = "";
            if (successHotkeys.Count > 0)
            {
                statusMessage = $"✓ [{modeName}] 已注册 {successHotkeys.Count} 个热键: {string.Join(", ", successHotkeys)}";
            }

            if (failedHotkeys.Count > 0)
            {
                string warningMessage = $"⚠ [{modeName}] {failedHotkeys.Count} 个热键注册失败（可能被占用）: {string.Join(", ", failedHotkeys)}";
                UpdateStatus(warningMessage);

                // 显示警告对话框
                var modeSpecificAdvice = _appConfig.HotkeyMode == "GameMode"
                    ? "提示：您正在使用游戏模式。如果仍有热键冲突，可能是其他使用低级钩子的应用占用了这些热键。"
                    : "提示：您正在使用标准模式。如果游戏中热键无效，请在设置中切换到游戏模式。";

                var result = System.Windows.MessageBox.Show(
                    $"[{modeName}] 以下热键注册失败（可能被其他应用占用）：\n\n{string.Join("\n", failedHotkeys)}\n\n" +
                    $"{modeSpecificAdvice}\n\n" +
                    "建议：\n1. 关闭可能占用这些热键的应用（如游戏、其他工具）\n2. 在设置中更改为其他快捷键组合\n3. 尝试切换热键模式（标准模式 ↔ 游戏模式）\n\n是否打开设置修改快捷键？",
                    "热键冲突警告",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    OpenSettingsWindow();
                }
            }
            else if (!string.IsNullOrEmpty(statusMessage))
            {
                UpdateStatus(statusMessage);
            }
        }
        catch (Exception ex)
        {
            UpdateStatus($"热键注册失败: {ex.Message}");
            System.Windows.MessageBox.Show($"热键注册出现异常：\n{ex.Message}", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 注册手柄快捷键
    /// </summary>
    private async void RegisterGamepadHotkeys(List<string> successHotkeys, List<string> failedHotkeys)
    {
        if (_gamepadService == null) return;

        try
        {
            // 注册快速保存手柄快捷键
            if (!string.IsNullOrWhiteSpace(_appConfig.GamepadQuickSaveHotkey))
            {
                var parsed = _gamepadService.ParseGamepadButtonString(_appConfig.GamepadQuickSaveHotkey);
                if (parsed.IsValid)
                {
                    var success = await _gamepadService.RegisterGamepadHotkeyAsync(
                        "gamepad_quicksave",
                        parsed.Buttons,
                        () =>
                        {
                            var foregroundWindow = Helpers.WindowHelper.GetCurrentForegroundWindow();
                            Dispatcher.Invoke(() =>
                            {
                                _previousForegroundWindowFromHotkey = foregroundWindow;
                                var defaultDir = GetSourceDirectory();
                                if (defaultDir != null)
                                {
                                    SaveSnapshotButton_Click(this, new RoutedEventArgs());
                                }
                                else
                                {
                                    Show();
                                    WindowState = WindowState.Normal;
                                    Activate();
                                    UpdateStatus("请先在设置中配置默认目录");
                                }
                            });
                        }
                    );

                    if (success)
                        successHotkeys.Add($"{_appConfig.GamepadQuickSaveHotkey} (快速保存-手柄)");
                    else
                        failedHotkeys.Add($"{_appConfig.GamepadQuickSaveHotkey} (快速保存-手柄)");
                }
            }

            // 注册极速保存手柄快捷键
            if (!string.IsNullOrWhiteSpace(_appConfig.GamepadSuperQuickSaveHotkey))
            {
                var parsed = _gamepadService.ParseGamepadButtonString(_appConfig.GamepadSuperQuickSaveHotkey);
                if (parsed.IsValid)
                {
                    var success = await _gamepadService.RegisterGamepadHotkeyAsync(
                        "gamepad_superquicksave",
                        parsed.Buttons,
                        () =>
                        {
                            Dispatcher.Invoke(() =>
                            {
                                var defaultDir = GetSourceDirectory();
                                if (defaultDir != null)
                                {
                                    QuickSaveSnapshot();
                                }
                                else
                                {
                                    Show();
                                    WindowState = WindowState.Normal;
                                    Activate();
                                    UpdateStatus("请先在设置中配置默认目录");
                                }
                            });
                        }
                    );

                    if (success)
                        successHotkeys.Add($"{_appConfig.GamepadSuperQuickSaveHotkey} (极速保存-手柄)");
                    else
                        failedHotkeys.Add($"{_appConfig.GamepadSuperQuickSaveHotkey} (极速保存-手柄)");
                }
            }

            // 注册快速恢复手柄快捷键
            if (!string.IsNullOrWhiteSpace(_appConfig.GamepadQuickRestoreHotkey))
            {
                var parsed = _gamepadService.ParseGamepadButtonString(_appConfig.GamepadQuickRestoreHotkey);
                if (parsed.IsValid)
                {
                    var success = await _gamepadService.RegisterGamepadHotkeyAsync(
                        "gamepad_quickrestore",
                        parsed.Buttons,
                        () =>
                        {
                            Dispatcher.Invoke(() =>
                            {
                                RestoreSnapshotButton_Click(this, new RoutedEventArgs());
                            });
                        }
                    );

                    if (success)
                        successHotkeys.Add($"{_appConfig.GamepadQuickRestoreHotkey} (快速恢复-手柄)");
                    else
                        failedHotkeys.Add($"{_appConfig.GamepadQuickRestoreHotkey} (快速恢复-手柄)");
                }
            }

            // 注册极速恢复手柄快捷键
            if (!string.IsNullOrWhiteSpace(_appConfig.GamepadSuperQuickRestoreHotkey))
            {
                var parsed = _gamepadService.ParseGamepadButtonString(_appConfig.GamepadSuperQuickRestoreHotkey);
                if (parsed.IsValid)
                {
                    var success = await _gamepadService.RegisterGamepadHotkeyAsync(
                        "gamepad_superquickrestore",
                        parsed.Buttons,
                        () =>
                        {
                            Dispatcher.Invoke(() =>
                            {
                                QuickRestoreSnapshot();
                            });
                        }
                    );

                    if (success)
                        successHotkeys.Add($"{_appConfig.GamepadSuperQuickRestoreHotkey} (极速恢复-手柄)");
                    else
                        failedHotkeys.Add($"{_appConfig.GamepadSuperQuickRestoreHotkey} (极速恢复-手柄)");
                }
            }

            // 注册显示/隐藏窗口手柄快捷键（如果配置了）
            if (!string.IsNullOrWhiteSpace(_appConfig.GamepadShowHideWindowHotkey))
            {
                var parsed = _gamepadService.ParseGamepadButtonString(_appConfig.GamepadShowHideWindowHotkey);
                if (parsed.IsValid)
                {
                    var success = await _gamepadService.RegisterGamepadHotkeyAsync(
                        "gamepad_showhide",
                        parsed.Buttons,
                        () =>
                        {
                            Dispatcher.Invoke(() =>
                            {
                                ToggleWindowVisibility();
                            });
                        }
                    );

                    if (success)
                        successHotkeys.Add($"{_appConfig.GamepadShowHideWindowHotkey} (显示/隐藏窗口-手柄)");
                    else
                        failedHotkeys.Add($"{_appConfig.GamepadShowHideWindowHotkey} (显示/隐藏窗口-手柄)");
                }
            }
        }
        catch (Exception ex)
        {
            UpdateStatus($"手柄快捷键注册失败: {ex.Message}");
        }
    }

    private async void QuickSaveSnapshot()
    {
        // 检查是否选择了目录
        // Note: DirectoriesListBox removed from UI - use default directory from config
        var selectedDirectory = GetSourceDirectory();
        if (selectedDirectory == null)
        {
            System.Windows.MessageBox.Show("请先在设置中配置默认目录。", "未配置目录",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var targetPath = selectedDirectory.Path;
        if (!Directory.Exists(targetPath))
        {
            System.Windows.MessageBox.Show($"选择的目录不存在：{targetPath}", "目录不存在",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // 执行扩展点：快照保存前
        try
        {
            UpdateStatus("执行扩展点脚本...");

            var extensionPointManager = ExtensionPointManager.Instance;
            var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_before_save");

            if (!result.Success)
            {
                // 扩展点脚本执行失败，根据配置的错误处理策略自动处理
                // 如果返回Success=false，说明配置为StopOnError，停止流程
                LogService.Error($"[MainWindow] 扩展点脚本执行失败，停止流程: {result.ErrorMessage}");
                UpdateStatus("扩展点脚本执行失败，快照保存已取消");
                return;
            }
            else
            {
                LogService.Info("[MainWindow] 扩展点脚本执行成功");
            }
        }
        catch (Exception ex)
        {
            // 扩展点执行异常，记录错误并停止流程
            LogService.Error("[MainWindow] 执行扩展点异常，停止流程", ex);
            UpdateStatus("扩展点脚本执行异常，快照保存已取消");
            return;
        }

        UpdateStatus("正在快速创建快照...");

        try
        {
            // 获取快照存储目录
            var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

            // 生成快照名称
            var snapshotName = $"Quick_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
            var snapshotPath = Path.Combine(snapshotsDir, snapshotName);

            // 1. 创建快照目录并复制内容
            Directory.CreateDirectory(snapshotPath);
            CopyDirectory(targetPath, snapshotPath);

            // 2. 创建截图
            string screenshotPath = "";
            try
            {
                screenshotPath = Path.Combine(snapshotPath, "_screenshot.png");
                _screenshotService.CaptureScreenshot(screenshotPath);
            }
            catch (Exception ex)
            {
                UpdateStatus($"截图失败: {ex.Message}，继续创建快照...");
            }

            // 3. 创建元数据文件
            var metadataPath = Path.Combine(snapshotPath, "_snapshot_metadata.txt");
            var fileCount = Directory.GetFiles(targetPath, "*", SearchOption.AllDirectories).Length;
            var dirCount = Directory.GetDirectories(targetPath, "*", SearchOption.AllDirectories).Length;

            var metadata = $"快照名称: {snapshotName}\n";
            metadata += $"快照标题: {snapshotName}\n";
            metadata += $"描述: 快速快照\n";
            metadata += $"源目录: {targetPath}\n";
            metadata += $"创建时间: {DateTime.Now}\n";
            metadata += $"文件数量: {fileCount}\n";
            metadata += $"文件夹数量: {dirCount}\n";
            metadata += $"包含截图: {(!string.IsNullOrEmpty(screenshotPath) && File.Exists(screenshotPath) ? "是" : "否")}\n";
            metadata += $"快照大小: {GetDirectorySize(snapshotPath):F2} MB\n";

            File.WriteAllText(metadataPath, metadata);

            UpdateStatus($"快速快照创建成功: {snapshotName}");

            // 设置为当前优先快照
            _appConfig.SetPrioritySnapshot(snapshotName);

            // 强制刷新快照列表以显示新创建的快照
            RefreshSnapshotsList(forceRefresh: true);

            // 自定义通知窗口
            NotificationWindow.ShowNotification("快速快照成功", $"已保存: {snapshotName}");

            // 播放保存成功语音
            if (_appConfig.PlaySaveSuccessSound)
            {
                Helpers.AudioHelper.PlayNotificationSound(_appConfig.SaveSuccessSoundPath);
            }

            // 更新状态栏
            UpdateStatus($"快速快照 '{snapshotName}' 创建成功");

            // 执行后置扩展点:快照保存后
            try
            {
                var extensionPointManager = ExtensionPointManager.Instance;
                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_after_save");
                if (!result.Success)
                {
                    LogService.Warning($"后置扩展点执行失败: {result.ErrorMessage}");
                }
            }
            catch (Exception ex2)
            {
                LogService.Error($"后置扩展点执行异常: {ex2.Message}");
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"快速保存失败：{ex.Message}", "保存失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("快速快照创建失败");
        }
    }

    private async void QuickRestoreSnapshot()
    {
        try
        {
            var config = AppConfig.Load();
            var snapshotsDir = config.SnapshotStorageDirectory;

            if (!Directory.Exists(snapshotsDir))
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
                System.Windows.MessageBox.Show("没有找到任何快照。", "无快照",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 获取当前选中的目录
            ManagedDirectoryInfo? selectedDirectory = GetTargetDirectory();

            // 查找要恢复的快照 - 优先级：
            // 1. 当前优先快照（如果存在）
            // 2. 全局最新快照
            System.IO.DirectoryInfo? latestSnapshot = null;
            string? snapshotSourceDir = null;

            // 优先级1：检查当前优先快照是否存在
            if (!string.IsNullOrEmpty(config.CurrentPrioritySnapshot))
            {
                var prioritySnapshotPath = Path.Combine(snapshotsDir, config.CurrentPrioritySnapshot);
                if (Directory.Exists(prioritySnapshotPath))
                {
                    latestSnapshot = new System.IO.DirectoryInfo(prioritySnapshotPath);

                    var priorityMetadataPath = Path.Combine(prioritySnapshotPath, "_snapshot_metadata.txt");
                    if (File.Exists(priorityMetadataPath))
                    {
                        var metadata = File.ReadAllText(priorityMetadataPath);
                        snapshotSourceDir = ExtractSourceDirectoryFromMetadata(metadata);
                    }
                }
                else
                {
                    // 优先快照不存在，验证并更新
                    config.ValidateAndUpdatePrioritySnapshot();
                    config.Save();
                }
            }

            // 优先级2：如果没有优先快照，使用全局最新快照
            if (latestSnapshot == null)
            {
                var allSnapshots = Directory.GetDirectories(snapshotsDir)
                    .Select(dir => new System.IO.DirectoryInfo(dir))
                    .OrderByDescending(di => di.CreationTime)
                    .ToList();

                latestSnapshot = allSnapshots.FirstOrDefault();
                if (latestSnapshot != null)
                {
                    var globalMetadataPath = Path.Combine(latestSnapshot.FullName, "_snapshot_metadata.txt");
                    if (File.Exists(globalMetadataPath))
                    {
                        var metadata = File.ReadAllText(globalMetadataPath);
                        snapshotSourceDir = ExtractSourceDirectoryFromMetadata(metadata);
                    }

                    // 设置为新的优先快照
                    config.SetPrioritySnapshot(latestSnapshot.Name);
                }
            }

            if (latestSnapshot == null)
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
                System.Windows.MessageBox.Show("没有找到任何快照。", "无快照",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 确定恢复目标路径 - 使用配置中的当前目标目录
            string targetPath;

            // 首先尝试使用配置中的当前目标目录
            if (!string.IsNullOrEmpty(config.CurrentTargetDirectory) &&
                Directory.Exists(config.CurrentTargetDirectory))
            {
                targetPath = config.CurrentTargetDirectory;
            }
            else if (selectedDirectory != null)
            {
                // 回退到选中的目录（如果有）
                targetPath = selectedDirectory.Path;
            }
            else if (!string.IsNullOrEmpty(snapshotSourceDir) && Directory.Exists(snapshotSourceDir))
            {
                // 再回退到快照的源目录（如果存在）
                targetPath = snapshotSourceDir;
            }
            else
            {
                // 最后默认恢复到桌面
                targetPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "恢复的快照");
            }

            // 获取快照标题用于显示
            string snapshotTitle = latestSnapshot.Name;
            var metadataPath = Path.Combine(latestSnapshot.FullName, "_snapshot_metadata.txt");
            if (File.Exists(metadataPath))
            {
                try
                {
                    var metadata = File.ReadAllText(metadataPath);
                    var lines = metadata.Split('\n');
                    foreach (var line in lines)
                    {
                        if (line.StartsWith("快照标题: "))
                        {
                            snapshotTitle = line.Substring("快照标题: ".Length).Trim();
                            break;
                        }
                    }
                }
                catch { }
            }

            var statusMessage = selectedDirectory != null
                ? $"正在快速恢复 {selectedDirectory.DisplayName} 的最新快照: {snapshotTitle}..."
                : $"正在快速恢复最新快照: {snapshotTitle}...";

            UpdateStatus(statusMessage);

            // 检查目标目录权限
            if (!CheckDirectoryPermissions(targetPath))
            {
                Show();
                WindowState = WindowState.Normal;
                Activate();
                System.Windows.MessageBox.Show($"没有访问目录 '{targetPath}' 的权限。", "权限错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 执行扩展点：快照恢复前
            // 极速恢复时，前台窗口应该是用户的原窗口（如游戏窗口）
            try
            {
                UpdateStatus("执行扩展点脚本...");

                var extensionPointManager = ExtensionPointManager.Instance;
                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_before_restore");

                if (!result.Success)
                {
                    // 扩展点脚本执行失败，根据配置的错误处理策略自动处理
                    // 如果返回Success=false，说明配置为StopOnError，停止流程
                    LogService.Error($"[MainWindow] 扩展点脚本执行失败，停止流程: {result.ErrorMessage}");
                    UpdateStatus("扩展点脚本执行失败，快照恢复已取消");
                    return;
                }
                else
                {
                    LogService.Info("[MainWindow] 扩展点脚本执行成功");
                }
            }
            catch (Exception ex)
            {
                // 扩展点执行异常，记录错误并停止流程
                LogService.Error("[MainWindow] 执行扩展点异常，停止流程", ex);
                UpdateStatus("扩展点脚本执行异常，快照恢复已取消");
                return;
            }

            // 处理现有目录（快速模式：根据配置决定是否备份）
            if (Directory.Exists(targetPath))
            {
                // 如果启用了自动备份，先备份现有目录
                if (config.AutoBackupBeforeRestore)
                {
                    try
                    {
                        UpdateStatus("正在创建自动备份...");

                        // 从配置获取备份存储目录
                        var backupStorageDir = config.BackupStorageDirectory;

                        // 确保备份存储目录存在
                        if (!Directory.Exists(backupStorageDir))
                        {
                            Directory.CreateDirectory(backupStorageDir);
                        }

                        // 生成备份目录名称
                        var directoryName = Path.GetFileName(targetPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                        var backupName = $"{directoryName}_QuickBackup_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                        var backupPath = Path.Combine(backupStorageDir, backupName);

                        // 创建备份
                        CopyDirectory(targetPath, backupPath);

                        UpdateStatus($"自动备份已创建: {backupPath}");
                        LogService.Info($"[QuickRestore] 已创建自动备份: {backupPath}");
                    }
                    catch (Exception backupEx)
                    {
                        LogService.Error($"[QuickRestore] 创建自动备份失败: {backupEx.Message}", backupEx);

                        Show();
                        WindowState = WindowState.Normal;
                        Activate();
                        var result = System.Windows.MessageBox.Show(
                            $"创建自动备份失败：{backupEx.Message}\n\n是否继续恢复操作？\n\n" +
                            "选择\"是\"将继续恢复（但没有备份）\n" +
                            "选择\"否\"将取消操作",
                            "备份失败",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Warning);

                        if (result != MessageBoxResult.Yes)
                        {
                            UpdateStatus("快速恢复已取消");
                            return;
                        }
                    }
                }

                // 删除现有目录
                try
                {
                    Directory.Delete(targetPath, true);
                }
                catch (Exception ex)
                {
                    Show();
                    WindowState = WindowState.Normal;
                    Activate();
                    System.Windows.MessageBox.Show($"无法删除现有目录：{ex.Message}", "删除失败",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            // 恢复快照
            CopyDirectory(latestSnapshot.FullName, targetPath, excludeMetadata: true);

            var successMessage = selectedDirectory != null
                ? $"已成功快速恢复 {selectedDirectory.DisplayName} 的快照: {snapshotTitle}"
                : $"已成功快速恢复快照: {snapshotTitle}";

            UpdateStatus(successMessage);

            // 设置为当前优先快照
            _appConfig.SetPrioritySnapshot(latestSnapshot.Name);

            // 刷新快照列表以更新优先快照标记
            RefreshSnapshotsList(forceRefresh: false);

            // 自定义通知窗口
            NotificationWindow.ShowNotification("快速恢复成功", $"已恢复: {snapshotTitle}");

            // 播放恢复成功语音
            if (_appConfig.PlayRestoreSuccessSound)
            {
                Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
            }

            // 更新状态栏
            UpdateStatus($"快速恢复 '{snapshotTitle}' 完成");

            // 执行后置扩展点:快照恢复后
            Services.DiagnosticLogger.Log("开始执行后置扩展点: snapshot_after_restore");
            try
            {
                var extensionPointManager = ExtensionPointManager.Instance;
                Services.DiagnosticLogger.Log("获取ExtensionPointManager实例成功");

                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_after_restore");
                Services.DiagnosticLogger.Log($"后置扩展点执行完成 - Success: {result.Success}, ErrorMessage: {result.ErrorMessage ?? "无"}");

                if (!result.Success)
                {
                    LogService.Warning($"后置扩展点执行失败: {result.ErrorMessage}");
                }
            }
            catch (Exception ex2)
            {
                Services.DiagnosticLogger.Log($"后置扩展点执行异常: {ex2.Message}");
                LogService.Error($"后置扩展点执行异常: {ex2.Message}");
            }
        }
        catch (Exception ex)
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
            System.Windows.MessageBox.Show($"快速恢复失败：{ex.Message}", "恢复失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("快速恢复失败");
        }
    }

    private double GetDirectorySize(string path)
    {
        try
        {
            var dirInfo = new DirectoryInfo(path);
            var size = dirInfo.EnumerateFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);
            return size / (1024.0 * 1024.0); // 转换为MB
        }
        catch
        {
            return 0;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        // 清理资源
        _hotkeyService?.Dispose();
        _lowLevelHotkeyService?.Dispose();
        _keyboardRemapService?.Dispose();
        _trayService?.Dispose();

        // 真正退出应用程序
        System.Windows.Application.Current.Shutdown();
        base.OnClosed(e);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
    }

    private async void SaveSnapshotWithDialog(string targetPath, string title, string description,
        string? overwriteSnapshotName, string tempScreenshotPath)
    {
        // 执行扩展点：快照保存前
        try
        {
            var extensionPointManager = ExtensionPointManager.Instance;
            var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_before_save");
            if (!result.Success)
            {
                // 扩展点脚本执行失败，根据配置的错误处理策略自动处理
                // 如果返回Success=false，说明配置为StopOnError，停止流程
                LogService.Error($"[MainWindow] 扩展点脚本执行失败，停止流程: {result.ErrorMessage}");
                UpdateStatus("扩展点脚本执行失败，快照保存已取消");
                // 注意：临时截图的清理由调用方（SaveSnapshotButton_Click）的finally块处理
                return;
            }
        }
        catch (Exception ex)
        {
            // 扩展点执行异常，记录错误并停止流程
            LogService.Error("[MainWindow] 执行扩展点异常，停止流程", ex);
            UpdateStatus("扩展点脚本执行异常，快照保存已取消");
            return;
        }

        UpdateStatus("正在创建快照...");

        try
        {
            // 获取快照存储目录
            var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

            // 确定快照名称和路径
            string snapshotName;
            string snapshotPath;

            if (!string.IsNullOrEmpty(overwriteSnapshotName))
            {
                // 覆盖现有快照
                snapshotName = overwriteSnapshotName;
                snapshotPath = Path.Combine(snapshotsDir, snapshotName);

                // 删除现有快照内容
                if (Directory.Exists(snapshotPath))
                {
                    Directory.Delete(snapshotPath, true);
                }
            }
            else
            {
                // 创建新快照
                snapshotName = $"Snapshot_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                snapshotPath = Path.Combine(snapshotsDir, snapshotName);
            }

            // 1. 创建快照目录并复制内容
            Directory.CreateDirectory(snapshotPath);
            UpdateStatus("正在复制文件...");
            CopyDirectory(targetPath, snapshotPath);

            // 2. 保存截图
            string finalScreenshotPath = "";
            try
            {
                finalScreenshotPath = Path.Combine(snapshotPath, "_screenshot.png");
                if (File.Exists(tempScreenshotPath))
                {
                    File.Copy(tempScreenshotPath, finalScreenshotPath, true);
                }
                UpdateStatus("截图已保存...");
            }
            catch (Exception ex)
            {
                UpdateStatus($"截图保存失败: {ex.Message}");
            }

            // 3. 创建元数据文件
            var metadataPath = Path.Combine(snapshotPath, "_snapshot_metadata.txt");
            var fileCount = Directory.GetFiles(targetPath, "*", SearchOption.AllDirectories).Length;
            var dirCount = Directory.GetDirectories(targetPath, "*", SearchOption.AllDirectories).Length;

            var metadata = $"快照名称: {snapshotName}\n";
            metadata += $"快照标题: {title}\n";
            metadata += $"描述: {description}\n";
            metadata += $"源目录: {targetPath}\n";
            metadata += $"创建时间: {DateTime.Now}\n";
            metadata += $"文件数量: {fileCount}\n";
            metadata += $"文件夹数量: {dirCount}\n";
            metadata += $"包含截图: {(!string.IsNullOrEmpty(finalScreenshotPath) && File.Exists(finalScreenshotPath) ? "是" : "否")}\n";
            metadata += $"快照大小: {GetDirectorySize(snapshotPath):F2} MB\n";

            File.WriteAllText(metadataPath, metadata);

            UpdateStatus("快照创建成功");
            // 强制刷新快照列表以显示新创建的快照
            RefreshSnapshotsList(forceRefresh: true);

            // 显示成功消息
            string successMessage = $"快照创建成功！\n\n标题: {title}\n";
            if (!string.IsNullOrEmpty(description))
                successMessage += $"描述: {description}\n";

            successMessage += $"保存位置: {snapshotPath}";

            if (!string.IsNullOrEmpty(overwriteSnapshotName))
                successMessage = $"快照覆盖成功！\n\n标题: {title}\n保存位置: {snapshotPath}";

            System.Windows.MessageBox.Show(successMessage, "创建成功",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"快照创建失败：{ex.Message}", "创建失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("快照创建失败");
        }
    }

    public async Task SaveSnapshotWithProgress(string targetPath, string title, string description,
        string? overwriteSnapshotName, string tempScreenshotPath, IProgressReporter progressReporter)
    {
        Services.DiagnosticLogger.Log($"SaveSnapshotWithProgress 开始 - 目标路径: {targetPath}, 标题: {title}");

        try
        {
            progressReporter.ReportProgress(0, "准备创建快照...", "初始化");

            // 执行扩展点：快照保存前
            try
            {
                Services.DiagnosticLogger.Log("开始执行扩展点脚本");
                progressReporter.ReportProgress(2, "执行扩展点脚本...", "快照保存前");

                var extensionPointManager = ExtensionPointManager.Instance;
                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_before_save");

                if (!result.Success)
                {
                    // 扩展点脚本执行失败，根据配置的错误处理策略自动处理
                    // 如果返回Success=false，说明配置为StopOnError，停止流程
                    Services.DiagnosticLogger.Log($"扩展点脚本执行失败: {result.ErrorMessage}");
                    LogService.Error($"[MainWindow] 扩展点脚本执行失败，停止流程: {result.ErrorMessage}");
                    progressReporter.ReportProgress(0, "扩展点脚本执行失败", result.ErrorMessage ?? "");

                    Dispatcher.Invoke(() =>
                    {
                        UpdateStatus("扩展点脚本执行失败，快照保存已取消");
                    });

                    return;
                }
                else
                {
                    Services.DiagnosticLogger.Log("扩展点脚本执行成功");
                    LogService.Info("[MainWindow] 扩展点脚本执行成功");
                }
            }
            catch (Exception ex)
            {
                // 扩展点执行异常，记录错误并停止流程
                Services.DiagnosticLogger.Log($"扩展点执行异常: {ex.Message}");
                LogService.Error("[MainWindow] 执行扩展点异常，停止流程", ex);
                progressReporter.ReportProgress(0, "扩展点执行异常", ex.Message);

                Dispatcher.Invoke(() =>
                {
                    UpdateStatus("扩展点脚本执行异常，快照保存已取消");
                });

                return;
            }

            progressReporter.ReportProgress(5, "准备创建快照...", "初始化");

            // 创建快照目录
            var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

            Directory.CreateDirectory(snapshotsDir);

            // 确定快照名称和路径
            string snapshotName;
            string snapshotPath;

            if (!string.IsNullOrEmpty(overwriteSnapshotName))
            {
                snapshotName = overwriteSnapshotName;
                snapshotPath = Path.Combine(snapshotsDir, snapshotName);

                progressReporter.ReportProgress(5, "清理现有快照...", "删除旧文件");

                if (Directory.Exists(snapshotPath))
                {
                    Directory.Delete(snapshotPath, true);
                }
            }
            else
            {
                snapshotName = $"Snapshot_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                snapshotPath = Path.Combine(snapshotsDir, snapshotName);
            }

            // 创建快照目录
            Directory.CreateDirectory(snapshotPath);

            Services.DiagnosticLogger.Log($"开始复制文件 - 从 {targetPath} 到 {snapshotPath}");
            progressReporter.ReportProgress(10, "开始复制文件...", "分析目录结构");

            // 使用带进度的复制方法
            CopyDirectoryWithProgress(targetPath, snapshotPath, progressReporter);

            Services.DiagnosticLogger.Log("文件复制完成");

            if (progressReporter.IsCancellationRequested)
            {
                // 清理未完成的快照
                Services.DiagnosticLogger.Log("用户取消操作，清理未完成的快照");
                if (Directory.Exists(snapshotPath))
                {
                    Directory.Delete(snapshotPath, true);
                }
                progressReporter.ReportProgress(0, "操作已取消", "");
                return;
            }

            Services.DiagnosticLogger.Log("开始保存截图");
            progressReporter.ReportProgress(95, "保存截图...", "处理截图文件");

            // 保存截图
            string finalScreenshotPath = "";
            try
            {
                finalScreenshotPath = Path.Combine(snapshotPath, "_screenshot.png");
                if (File.Exists(tempScreenshotPath))
                {
                    File.Copy(tempScreenshotPath, finalScreenshotPath, true);
                }
            }
            catch (Exception ex)
            {
                progressReporter.ReportProgress(95, "截图保存失败", $"错误: {ex.Message}");
            }

            progressReporter.ReportProgress(98, "创建元数据...", "生成快照信息");

            // 创建元数据文件
            var metadataPath = Path.Combine(snapshotPath, "_snapshot_metadata.txt");
            var fileCount = Directory.GetFiles(targetPath, "*", SearchOption.AllDirectories).Length;
            var dirCount = Directory.GetDirectories(targetPath, "*", SearchOption.AllDirectories).Length;

            var metadata = $"快照名称: {snapshotName}\n";
            metadata += $"快照标题: {title}\n";
            metadata += $"描述: {description}\n";
            metadata += $"源目录: {targetPath}\n";
            metadata += $"创建时间: {DateTime.Now}\n";
            metadata += $"文件数量: {fileCount}\n";
            metadata += $"文件夹数量: {dirCount}\n";
            metadata += $"包含截图: {(!string.IsNullOrEmpty(finalScreenshotPath) && File.Exists(finalScreenshotPath) ? "是" : "否")}\n";
            metadata += $"快照大小: {GetDirectorySize(snapshotPath):F2} MB\n";

            File.WriteAllText(metadataPath, metadata);

            progressReporter.ReportProgress(99, "计算文件校验和...", "生成完整性验证信息");

            // 生成文件校验和
            try
            {
                GenerateAndSaveChecksums(snapshotPath, targetPath);
            }
            catch (Exception ex)
            {
                progressReporter.ReportProgress(99, "校验和生成失败", $"错误: {ex.Message}");
                // 不影响快照创建，继续
            }

            Services.DiagnosticLogger.Log("快照创建完成，准备更新UI");
            progressReporter.ReportProgress(100, "快照创建完成", $"成功保存到: {snapshotName}");

            // 更新UI (移除系统托盘通知，因为会有对话框显示)
            Dispatcher.Invoke(() => {
                UpdateStatus("快照创建成功");

                // 设置为当前优先快照
                _appConfig.SetPrioritySnapshot(snapshotName);

                // 强制刷新快照列表以显示新创建的快照
                RefreshSnapshotsList(forceRefresh: true);

                // 显示通知窗口
                NotificationWindow.ShowNotification("快照创建成功", $"已保存: {snapshotName}");

                // 播放保存成功语音
                if (_appConfig.PlaySaveSuccessSound)
                {
                    Helpers.AudioHelper.PlayNotificationSound(_appConfig.SaveSuccessSoundPath);
                }
            });

            Services.DiagnosticLogger.Log($"SaveSnapshotWithProgress 完成 - 快照名称: {snapshotName}");

            // 执行后置扩展点:快照保存后
            Services.DiagnosticLogger.Log("开始执行后置扩展点: snapshot_after_save");
            try
            {
                var extensionPointManager = ExtensionPointManager.Instance;
                Services.DiagnosticLogger.Log("获取ExtensionPointManager实例成功");

                var result = await extensionPointManager.ExecuteExtensionPointAsync("snapshot_after_save");
                Services.DiagnosticLogger.Log($"后置扩展点执行完成 - Success: {result.Success}, ErrorMessage: {result.ErrorMessage ?? "无"}");

                if (!result.Success)
                {
                    LogService.Warning($"后置扩展点执行失败: {result.ErrorMessage}");
                }
            }
            catch (Exception ex2)
            {
                Services.DiagnosticLogger.Log($"后置扩展点执行异常: {ex2.Message}");
                LogService.Error($"后置扩展点执行异常: {ex2.Message}");
            }
        }
        catch (Exception ex)
        {
            Services.DiagnosticLogger.Log($"SaveSnapshotWithProgress 异常: {ex.Message}");
            progressReporter.ReportProgress(0, "快照创建失败", $"错误: {ex.Message}");
            Dispatcher.Invoke(() => {
                UpdateStatus("快照创建失败");
            });
            throw;
        }
    }

    private void RecentSnapshotsListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (RecentSnapshotsListBox.SelectedItem is SnapshotDisplayItem selectedSnapshot)
        {
            try
            {
                var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

                var snapshotPath = Path.Combine(snapshotsDir, selectedSnapshot.SnapshotName);
                var screenshotPath = Path.Combine(snapshotPath, "_screenshot.png");

                if (File.Exists(screenshotPath))
                {
                    var snapshotInfo = $"创建时间: {selectedSnapshot.TimeDisplay} • 文件数: {selectedSnapshot.FileCount} • 大小: {selectedSnapshot.SizeDisplay}";
                    if (!string.IsNullOrEmpty(selectedSnapshot.Description))
                    {
                        snapshotInfo += $"\n描述: {selectedSnapshot.Description}";
                    }

                    var previewWindow = new ScreenshotPreviewWindow(
                        selectedSnapshot.SnapshotName,
                        selectedSnapshot.Title,
                        snapshotInfo,
                        screenshotPath);

                    previewWindow.ShowDialog();
                }
                else
                {
                    System.Windows.MessageBox.Show("该快照没有截图预览", "无预览",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show($"无法打开截图预览：{ex.Message}", "预览失败",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    // Note: DirectoriesListBox removed from UI - method commented out
    /*
    private void RefreshDirectoriesList()
    {
        DirectoriesListBox.ItemsSource = null;
        DirectoriesListBox.ItemsSource = _managedDirectories.OrderBy(d => d.DisplayName).ToList();
    }
    */

    private void SaveDirectoriesConfig()
    {
        try
        {
            var configPath = Path.Combine(Services.PathManager.ConfigDirectory, "directories.txt");
            var configData = string.Join("\n", _managedDirectories.Select(d => $"{d.Path}|{d.DisplayName}|{d.AddedTime:yyyy-MM-dd HH:mm:ss}"));

            File.WriteAllText(configPath, configData);
        }
        catch (Exception ex)
        {
            UpdateStatus($"保存目录配置失败: {ex.Message}");
        }
    }

    private void LoadDirectoriesConfig()
    {
        try
        {
            var configPath = Path.Combine(Services.PathManager.ConfigDirectory, "directories.txt");

            if (File.Exists(configPath))
            {
                var lines = File.ReadAllLines(configPath);
                _managedDirectories.Clear();

                foreach (var line in lines)
                {
                    if (string.IsNullOrWhiteSpace(line)) continue;

                    var parts = line.Split('|');
                    if (parts.Length >= 3)
                    {
                        var directoryInfo = new ManagedDirectoryInfo
                        {
                            Path = parts[0],
                            DisplayName = parts[1],
                            AddedTime = DateTime.TryParse(parts[2], out var time) ? time : DateTime.Now
                        };

                        // 验证目录是否仍然存在
                        if (Directory.Exists(directoryInfo.Path))
                        {
                            _managedDirectories.Add(directoryInfo);
                        }
                    }
                }

                // Note: RefreshDirectoriesList() commented out as DirectoriesListBox removed from UI
                // RefreshDirectoriesList();
            }
        }
        catch (Exception ex)
        {
            UpdateStatus($"加载目录配置失败: {ex.Message}");
        }
    }

    private async void RefreshSnapshotsList(string? filterByDirectory = null, bool forceRefresh = false)
    {
        try
        {
            // 显示加载提示
            LoadingSnapshotsOverlay.Visibility = Visibility.Visible;

            // 验证并更新当前优先快照
            _appConfig.ValidateAndUpdatePrioritySnapshot();

            UpdateStatus("正在加载快照列表...");

            // 使用缓存服务加载快照
            var cacheService = SnapshotCacheService.Instance;
            var success = await cacheService.LoadSnapshotsAsync(forceRefresh);

            if (!success)
            {
                UpdateStatus("快照目录不存在");
                _allSnapshots.Clear();
                ApplySearchAndFilter();
                return;
            }

            // 从缓存获取快照列表
            _allSnapshots.Clear();
            foreach (var snapshot in cacheService.CachedSnapshots)
            {
                _allSnapshots.Add(snapshot);
            }

            // 应用当前的搜索和过滤
            Console.WriteLine($"[DEBUG] 🔄 RefreshSnapshotsList完成 - 加载了 {_allSnapshots.Count} 个快照");

            // 打印加载的快照信息用于调试
            if (_allSnapshots.Count > 0)
            {
                var loadedInfo = string.Join(", ", _allSnapshots.Take(3).Select(s => $"{s.Title}({s.CreationTime:yyyy-MM-dd HH:mm})"));
                Console.WriteLine($"[DEBUG] 📁 已加载快照示例: {loadedInfo}");
            }

            ApplySearchAndFilter();

            UpdateStatus($"已加载 {_allSnapshots.Count} 个快照");
        }
        catch (Exception ex)
        {
            UpdateStatus($"刷新快照列表失败: {ex.Message}");
        }
        finally
        {
            // 隐藏加载提示
            LoadingSnapshotsOverlay.Visibility = Visibility.Collapsed;
        }
    }

    private string ExtractSourceDirectoryFromMetadata(string metadata)
    {
        var lines = metadata.Split('\n');
        foreach (var line in lines)
        {
            if (line.StartsWith("源目录: "))
            {
                return line.Substring("源目录: ".Length).Trim();
            }
        }
        return "";
    }

    private SnapshotDisplayItem? ParseSnapshotMetadata(string metadata, string snapshotName)
    {
        try
        {
            var lines = metadata.Split('\n');
            var snapshot = new SnapshotDisplayItem { SnapshotName = snapshotName };

            foreach (var line in lines)
            {
                if (line.StartsWith("快照标题: "))
                    snapshot.Title = line.Substring("快照标题: ".Length).Trim();
                else if (line.StartsWith("快照名称: "))
                    snapshot.Title = line.Substring("快照名称: ".Length).Trim();
                else if (line.StartsWith("描述: "))
                    snapshot.Description = line.Substring("描述: ".Length).Trim();
                else if (line.StartsWith("创建时间: "))
                {
                    if (DateTime.TryParse(line.Substring("创建时间: ".Length).Trim(), out DateTime creationTime))
                        snapshot.CreationTime = creationTime;
                }
                else if (line.StartsWith("文件数量: "))
                {
                    if (int.TryParse(line.Substring("文件数量: ".Length).Trim(), out int fileCount))
                        snapshot.FileCount = fileCount;
                }
                else if (line.StartsWith("快照大小: "))
                {
                    var sizeText = line.Substring("快照大小: ".Length).Trim();
                    if (sizeText.Contains(" MB"))
                    {
                        snapshot.SizeDisplay = sizeText;
                    }
                }
            }

            // 设置时间显示
            snapshot.TimeDisplay = snapshot.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");

            // 如果没有标题，使用快照名称
            if (string.IsNullOrEmpty(snapshot.Title))
                snapshot.Title = snapshotName;

            return snapshot;
        }
        catch
        {
            return null;
        }
    }

    private void SearchTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        Console.WriteLine($"[SEARCH DEBUG] SearchTextBox_TextChanged 触发，搜索文本: '{SearchTextBox?.Text ?? "null"}'");
        ApplySearchAndFilter();
    }

    private void DateFilterComboBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        ApplySearchAndFilter();
    }

    private void ClearFilterButton_Click(object sender, RoutedEventArgs e)
    {
        SearchTextBox.Text = "";
        DateFilterComboBox.SelectedIndex = 0;
        ApplySearchAndFilter();
    }

    private void RefreshListButton_Click(object sender, RoutedEventArgs e)
    {
        // 强制刷新快照列表，发现新创建或手工添加的快照
        RefreshSnapshotsList(forceRefresh: true);
        UpdateStatus("快照列表已刷新");
    }

    private void ApplySearchAndFilter()
    {
        try
        {
            var searchText = SearchTextBox?.Text?.Trim().ToLower() ?? "";
            var dateFilter = DateFilterComboBox?.SelectedIndex ?? 0;

            Console.WriteLine($"[DEBUG] 🔍 开始筛选 - 总快照数: {_allSnapshots.Count}, 筛选器: {dateFilter}, 搜索: '{searchText}'");

            // 打印所有快照的时间信息
            if (_allSnapshots.Count > 0)
            {
                var timeInfo = string.Join(", ", _allSnapshots.Take(5).Select(s => $"{s.Title}({s.CreationTime:yyyy-MM-dd HH:mm})"));
                Console.WriteLine($"[DEBUG] 📅 前5个快照时间: {timeInfo}");
            }

            var filtered = _allSnapshots.AsEnumerable();

            // 应用文本搜索过滤
            if (!string.IsNullOrEmpty(searchText))
            {
                var beforeSearch = filtered.Count();

                // 添加详细调试信息
                Console.WriteLine($"[DEBUG] 搜索词: '{searchText}'");
                var matches = new List<SnapshotDisplayItem>();
                var nonMatches = new List<SnapshotDisplayItem>();

                foreach (var s in filtered)
                {
                    var title = s.Title?.ToLower() ?? "";
                    var description = s.Description?.ToLower() ?? "";
                    var sourceDir = ExtractSourceDirectoryFromSnapshotItem(s)?.ToLower() ?? "";

                    var titleMatch = title.Contains(searchText);
                    var descMatch = description.Contains(searchText);
                    // 不搜索源目录路径，避免路径中的通用部分导致误匹配
                    // var sourceDirMatch = sourceDir.Contains(searchText);

                    if (titleMatch || descMatch)
                    {
                        matches.Add(s);
                        Console.WriteLine($"[DEBUG] ✅ 匹配: {s.Title} | title:'{title}' desc:'{description}' dir:'{sourceDir}'");
                    }
                    else
                    {
                        nonMatches.Add(s);
                        Console.WriteLine($"[DEBUG] ❌ 不匹配: {s.Title} | title:'{title}' desc:'{description}' dir:'{sourceDir}'");
                    }
                }

                filtered = matches.AsEnumerable();
                var afterSearch = filtered.Count();
                Console.WriteLine($"[DEBUG] 🔤 文本筛选: {beforeSearch} -> {afterSearch}");
            }

            // 应用日期过滤
            var now = DateTime.Now;
            var beforeDateFilter = filtered.Count();
            Console.WriteLine($"[DEBUG] 📊 日期筛选前数量: {beforeDateFilter}");
            switch (dateFilter)
            {
                case 1: // 今天
                    var todayStart = now.Date;
                    var todayEnd = todayStart.AddDays(1);
                    filtered = filtered.Where(s => s.CreationTime.Date == now.Date);
                    Console.WriteLine($"[DEBUG] 📆 今天筛选: {todayStart:yyyy-MM-dd} <= 时间 < {todayEnd:yyyy-MM-dd}");
                    break;
                case 2: // 最近7天
                    var sevenDaysAgo = now.AddDays(-7);
                    Console.WriteLine($"[DEBUG] 📅 最近7天筛选: 时间 >= {sevenDaysAgo:yyyy-MM-dd HH:mm:ss}");
                    Console.WriteLine($"[DEBUG] 当前时间: {now:yyyy-MM-dd HH:mm:ss}");

                    // 检查每个快照是否符合条件
                    var matches = _allSnapshots.Where(s => s.CreationTime >= sevenDaysAgo).ToList();
                    Console.WriteLine($"[DEBUG] 符合7天条件的快照数量: {matches.Count}");
                    if (matches.Any())
                    {
                        var matchInfo = string.Join(", ", matches.Select(s => $"{s.Title}({s.CreationTime:MM-dd HH:mm})"));
                        Console.WriteLine($"[DEBUG] ✅ 符合7天条件的快照: {matchInfo}");
                    }
                    else
                    {
                        Console.WriteLine($"[DEBUG] ❌ 没有快照符合7天条件");
                        // 显示所有快照的时间来调试
                        foreach (var snap in _allSnapshots.Take(10))
                        {
                            Console.WriteLine($"[DEBUG] 快照时间对比: {snap.Title} = {snap.CreationTime:yyyy-MM-dd HH:mm:ss}, 是否>=7天前: {snap.CreationTime >= sevenDaysAgo}");
                        }
                    }

                    filtered = filtered.Where(s => s.CreationTime >= sevenDaysAgo);
                    break;
                case 3: // 最近30天
                    var thirtyDaysAgo = now.AddDays(-30);
                    filtered = filtered.Where(s => s.CreationTime >= thirtyDaysAgo);
                    Console.WriteLine($"[DEBUG] 📅 最近30天筛选: 时间 >= {thirtyDaysAgo:yyyy-MM-dd HH:mm:ss}");
                    break;
                case 4: // 自定义日期 (暂时跳过，后续可扩展)
                    break;
                default: // 所有日期
                    Console.WriteLine("[DEBUG] 📅 显示所有日期");
                    break;
            }

            var afterDateFilter = filtered.Count();
            Console.WriteLine($"[DEBUG] 📊 日期筛选: {beforeDateFilter} -> {afterDateFilter}");

            // 注意：这里不应用目录过滤，让用户看到所有匹配的快照
            // 如果需要按目录过滤，应该通过专门的UI控件来实现

            // 获取当前优先快照
            var config = AppConfig.Load();
            var prioritySnapshotName = config.CurrentPrioritySnapshot;

            // 标记优先快照并排序：优先快照置顶，其他按时间降序
            _filteredSnapshots = filtered
                .Select(s => {
                    s.IsPrioritySnapshot = !string.IsNullOrEmpty(prioritySnapshotName) &&
                                          s.SnapshotName == prioritySnapshotName;
                    return s;
                })
                .OrderByDescending(s => s.IsPrioritySnapshot)  // 优先快照在前
                .ThenByDescending(s => s.CreationTime)         // 其他按时间降序
                .ToList();

            RecentSnapshotsListBox.ItemsSource = _filteredSnapshots;

            UpdateFilterStatus();
            Console.WriteLine($"[DEBUG] ✅ 筛选完成 - 最终显示: {_filteredSnapshots.Count} 个快照");
            UpdateStatus($"✅ 筛选完成 - 最终显示: {_filteredSnapshots.Count} 个快照");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEBUG] ❌ 应用过滤失败: {ex.Message}");
            UpdateStatus($"❌ 应用过滤失败: {ex.Message}");
        }
    }

    private string ExtractSourceDirectoryFromSnapshotItem(SnapshotDisplayItem item)
    {
        try
        {
            var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

            var snapshotPath = Path.Combine(snapshotsDir, item.SnapshotName);
            var metadataPath = Path.Combine(snapshotPath, "_snapshot_metadata.txt");

            if (File.Exists(metadataPath))
            {
                var metadata = File.ReadAllText(metadataPath);
                return ExtractSourceDirectoryFromMetadata(metadata);
            }
        }
        catch { }

        return "";
    }

    private void UpdateFilterStatus()
    {
        if (FilterStatusTextBlock == null) return;

        var searchText = SearchTextBox?.Text?.Trim() ?? "";
        var dateFilter = DateFilterComboBox?.SelectedIndex ?? 0;

        var statusParts = new List<string>();

        if (!string.IsNullOrEmpty(searchText))
        {
            statusParts.Add($"搜索: \"{searchText}\"");
        }

        if (dateFilter > 0)
        {
            var dateFilterNames = new[] { "", "今天", "最近7天", "最近30天", "自定义日期" };
            statusParts.Add($"日期: {dateFilterNames[dateFilter]}");
        }

        var statusText = statusParts.Count > 0
            ? $"已过滤 ({string.Join(" • ", statusParts)}) - 显示 {_filteredSnapshots.Count} 个快照"
            : $"显示所有快照 - 共 {_filteredSnapshots.Count} 个";

        FilterStatusTextBlock.Text = statusText;
    }

    private void DeleteSnapshotMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (RecentSnapshotsListBox.SelectedItem is SnapshotDisplayItem selectedSnapshot)
        {
            DeleteSnapshots(new[] { selectedSnapshot });
        }
    }

    private void DeleteSelectedSnapshotsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        var selectedSnapshots = RecentSnapshotsListBox.SelectedItems.Cast<SnapshotDisplayItem>().ToArray();
        if (selectedSnapshots.Length > 0)
        {
            DeleteSnapshots(selectedSnapshots);
        }
        else
        {
            System.Windows.MessageBox.Show("请先选择要删除的快照。", "未选择快照",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SelectAllSnapshotsMenuItem_Click(object sender, RoutedEventArgs e)
    {
        RecentSnapshotsListBox.SelectAll();
    }

    private void DeleteSnapshots(SnapshotDisplayItem[] snapshots)
    {
        try
        {
            string confirmMessage;
            if (snapshots.Length == 1)
            {
                confirmMessage = $"确定要删除快照 \"{snapshots[0].Title}\" 吗？\n\n此操作无法撤销。";
            }
            else
            {
                confirmMessage = $"确定要删除 {snapshots.Length} 个快照吗？\n\n此操作无法撤销。";
            }

            var result = System.Windows.MessageBox.Show(confirmMessage, "确认删除",
                MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
                return;

            var snapshotsDir = AppConfig.Load().SnapshotStorageDirectory;

            int deletedCount = 0;
            var errors = new List<string>();

            foreach (var snapshot in snapshots)
            {
                try
                {
                    var snapshotPath = Path.Combine(snapshotsDir, snapshot.SnapshotName);
                    if (Directory.Exists(snapshotPath))
                    {
                        Directory.Delete(snapshotPath, true);
                        deletedCount++;
                    }
                }
                catch (Exception ex)
                {
                    errors.Add($"删除 '{snapshot.Title}' 失败: {ex.Message}");
                }
            }

            // 检查是否删除了当前优先快照
            var deletedPrioritySnapshot = snapshots.Any(s => s.SnapshotName == _appConfig.CurrentPrioritySnapshot);

            // 如果删除了优先快照，重新计算
            if (deletedPrioritySnapshot)
            {
                _appConfig.ValidateAndUpdatePrioritySnapshot();
                _appConfig.Save();
            }

            // 强制刷新快照列表（清除缓存并重新加载）
            RefreshSnapshotsList(forceRefresh: true);

            // 显示结果
            if (errors.Count == 0)
            {
                if (deletedCount == 1)
                {
                    UpdateStatus($"已删除快照: {snapshots[0].Title}");

                    // 仅在窗口隐藏或最小化时显示通知
                    if (!IsVisible || WindowState == WindowState.Minimized)
                    {
                        NotificationWindow.ShowNotification("快照已删除", $"已删除: {snapshots[0].Title}");
                    }
                }
                else
                {
                    UpdateStatus($"已删除 {deletedCount} 个快照");

                    // 仅在窗口隐藏或最小化时显示通知
                    if (!IsVisible || WindowState == WindowState.Minimized)
                    {
                        NotificationWindow.ShowNotification("批量删除完成", $"已删除 {deletedCount} 个快照");
                    }
                }
            }
            else
            {
                var errorMessage = $"删除完成，但有 {errors.Count} 个错误：\n\n" + string.Join("\n", errors);
                System.Windows.MessageBox.Show(errorMessage, "删除结果", MessageBoxButton.OK, MessageBoxImage.Warning);
                UpdateStatus($"部分删除完成：成功 {deletedCount} 个，错误 {errors.Count} 个");
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"删除操作失败：{ex.Message}", "删除失败",
                MessageBoxButton.OK, MessageBoxImage.Error);
            UpdateStatus("删除操作失败");
        }
    }

    private void RecentSnapshotsListBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Delete)
        {
            var selectedSnapshots = RecentSnapshotsListBox.SelectedItems.Cast<SnapshotDisplayItem>().ToArray();
            if (selectedSnapshots.Length > 0)
            {
                DeleteSnapshots(selectedSnapshots);
                e.Handled = true;
            }
        }
        else if (e.Key == Key.A && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            RecentSnapshotsListBox.SelectAll();
            e.Handled = true;
        }
    }

    private void RecentSnapshotsListBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // 如果ListBox到达边界，让事件冒泡到父ScrollViewer
        var listBox = sender as System.Windows.Controls.ListBox;
        if (listBox == null) return;

        var scrollViewer = FindVisualChild<ScrollViewer>(listBox);
        if (scrollViewer == null) return;

        // 检查是否已经到达顶部或底部
        bool isAtTop = scrollViewer.VerticalOffset == 0;
        bool isAtBottom = scrollViewer.VerticalOffset >= scrollViewer.ScrollableHeight;

        // 如果向上滚动且已经到达顶部，或向下滚动且已经到达底部，则不处理事件，让它冒泡
        if ((e.Delta > 0 && isAtTop) || (e.Delta < 0 && isAtBottom))
        {
            e.Handled = false;

            // 手动将滚动事件传递给父ScrollViewer
            var parentScrollViewer = FindVisualParent<ScrollViewer>(listBox);
            if (parentScrollViewer != null)
            {
                var offset = parentScrollViewer.VerticalOffset - (e.Delta / 3.0);
                parentScrollViewer.ScrollToVerticalOffset(offset);
            }
        }
    }

    // 辅助方法：查找可视树中的子元素
    private T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typedChild)
            {
                return typedChild;
            }

            var childOfChild = FindVisualChild<T>(child);
            if (childOfChild != null)
            {
                return childOfChild;
            }
        }
        return null;
    }

    // 辅助方法：查找可视树中的父元素
    private T? FindVisualParent<T>(DependencyObject child) where T : DependencyObject
    {
        var parent = VisualTreeHelper.GetParent(child);
        while (parent != null)
        {
            if (parent is T typedParent)
            {
                return typedParent;
            }
            parent = VisualTreeHelper.GetParent(parent);
        }
        return null;
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        // 使用统一的设置窗口打开方法，避免事件参数传播导致的重复弹窗
        OpenSettingsWindow();
    }

    private void ExitButton_Click(object sender, RoutedEventArgs e)
    {
        // 确认退出
        var result = System.Windows.MessageBox.Show(
            "确定要退出程序吗？",
            "确认退出",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            ReallyClose();
        }
    }

    private void UpdateCurrentDirectoryDisplay()
    {
        var config = AppConfig.Load();

        // 显示当前目标目录（用于恢复快照）
        // 注意：界面上显示的是"目标目录"，但保存快照时使用的是 CurrentSourceDirectory
        // 为了统一，我们显示目标目录，因为这对用户更直观
        string directoryToDisplay = config.CurrentTargetDirectory;

        // 如果目标目录为空，回退到源目录
        if (string.IsNullOrWhiteSpace(directoryToDisplay))
        {
            directoryToDisplay = config.CurrentSourceDirectory;
        }

        if (!string.IsNullOrWhiteSpace(directoryToDisplay) &&
            Directory.Exists(directoryToDisplay))
        {
            var displayName = Path.GetFileName(directoryToDisplay);
            if (string.IsNullOrWhiteSpace(displayName))
            {
                displayName = directoryToDisplay;
            }

            CurrentDirectoryNameRun.Text = displayName;
            CurrentDirectoryPathRun.Text = directoryToDisplay;
        }
        else
        {
            CurrentDirectoryNameRun.Text = "未选择目录";
            CurrentDirectoryPathRun.Text = "请在设置中配置目标目录";
        }
    }

    private void OpenSettingsWindow()
    {
        try
        {
            var settingsWindow = new SettingsWindow(_hotkeyService)
            {
                Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };

            Console.WriteLine("[SETTINGS DEBUG] 打开设置窗口 (通过OpenSettingsWindow)");
            var result = settingsWindow.ShowDialog();
            Console.WriteLine($"[SETTINGS DEBUG] 设置窗口关闭，结果: {result} (通过OpenSettingsWindow)");

            if (result == true && settingsWindow.SettingsChanged)
            {
                Console.WriteLine("[SETTINGS DEBUG] 设置已更改，重新应用配置");
                _appConfig = AppConfig.Load(); // 重新加载配置到主窗口字段
                UpdateCurrentDirectoryDisplay();
                LoadDefaultSourceDirectory(); // 重新加载默认源目录
                UpdateStatus("设置已更新");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[SETTINGS DEBUG] 打开设置窗口时发生错误: {ex.Message}");
            UpdateStatus($"打开设置失败: {ex.Message}");
        }
    }

    private void SwitchDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var config = AppConfig.Load();

        // 如果没有配置目录，打开设置窗口
        if (config.TargetDirectories.Count == 0)
        {
            OpenSettingsWindow();
            return;
        }

        // 如果只有一个目录，提示用户添加更多目录
        if (config.TargetDirectories.Count == 1)
        {
            var result = System.Windows.MessageBox.Show(
                "您只有一个目标目录。是否要在设置中添加更多目录？",
                "切换目录",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                OpenSettingsWindow();
            }
            return;
        }

        // 创建一个简单的目录选择菜单
        var contextMenu = new ContextMenu();

        foreach (var dir in config.TargetDirectories)
        {
            var menuItem = new MenuItem
            {
                Header = $"{dir.DisplayName} ({dir.Path})",
                Tag = dir.Path,
                IsChecked = dir.Path == config.CurrentTargetDirectory
            };

            menuItem.Click += (s, args) =>
            {
                config.CurrentTargetDirectory = dir.Path;
                config.Save();
                UpdateCurrentDirectoryDisplay();
                UpdateStatus($"已切换到目录：{dir.DisplayName}");
            };

            contextMenu.Items.Add(menuItem);
        }

        // 添加分隔符和管理选项
        contextMenu.Items.Add(new Separator());
        var manageItem = new MenuItem { Header = "管理目录..." };
        manageItem.Click += (s, args) => OpenSettingsWindow();
        contextMenu.Items.Add(manageItem);

        // 显示菜单
        var button = sender as System.Windows.Controls.Button;
        if (button != null)
        {
            contextMenu.PlacementTarget = button;
            contextMenu.Placement = PlacementMode.Bottom;
            contextMenu.IsOpen = true;
        }
    }

    /// <summary>
    /// 切换窗口显示/隐藏状态
    /// </summary>
    private void ToggleWindowVisibility()
    {
        Services.DiagnosticLogger.Log($"ToggleWindowVisibility 调用 - IsVisible: {IsVisible}, WindowState: {WindowState}");

        if (IsVisible && WindowState != WindowState.Minimized)
        {
            // 窗口当前可见，隐藏到托盘
            Services.DiagnosticLogger.Log("隐藏窗口到托盘");
            Hide();
            Services.DiagnosticLogger.Log($"隐藏后状态 - IsVisible: {IsVisible}");
        }
        else
        {
            // 窗口当前隐藏或最小化，显示并激活
            Services.DiagnosticLogger.Log("显示并激活窗口");
            WindowState = WindowState.Normal;
            Helpers.WindowHelper.ForceActivateWindow(this);
            Services.DiagnosticLogger.Log($"显示后状态 - IsVisible: {IsVisible}, WindowState: {WindowState}");
        }
    }

    /// <summary>
    /// 检查目录中是否有文件被锁定
    /// </summary>
    private List<string> CheckFileLocks(string directoryPath)
    {
        var lockedFiles = new List<string>();

        if (!Directory.Exists(directoryPath))
        {
            return lockedFiles;
        }

        try
        {
            var files = Directory.GetFiles(directoryPath, "*", SearchOption.AllDirectories);

            foreach (var file in files)
            {
                if (IsFileLocked(file))
                {
                    lockedFiles.Add(file);
                }
            }
        }
        catch (Exception)
        {
            // 忽略访问被拒绝的文件
        }

        return lockedFiles;
    }

    /// <summary>
    /// 检查单个文件是否被锁定
    /// </summary>
    private bool IsFileLocked(string filePath)
    {
        if (!File.Exists(filePath))
        {
            return false;
        }

        try
        {
            using (FileStream stream = File.Open(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                stream.Close();
            }
            return false;
        }
        catch (IOException)
        {
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false; // 权限问题不算锁定
        }
    }

    /// <summary>
    /// 计算文件的SHA256校验和
    /// </summary>
    private string CalculateFileChecksum(string filePath)
    {
        using (var sha256 = System.Security.Cryptography.SHA256.Create())
        {
            using (var stream = File.OpenRead(filePath))
            {
                var hash = sha256.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }
    }

    /// <summary>
    /// 计算目录中所有文件的校验和并保存
    /// </summary>
    private void GenerateAndSaveChecksums(string snapshotPath, string sourceBasePath)
    {
        var checksumFilePath = Path.Combine(snapshotPath, "_checksums.txt");
        var checksums = new System.Text.StringBuilder();

        var files = Directory.GetFiles(snapshotPath, "*", SearchOption.AllDirectories);

        foreach (var file in files)
        {
            var fileName = Path.GetFileName(file);
            // 跳过元数据文件
            if (fileName == "_snapshot_metadata.txt" || fileName == "_screenshot.png" || fileName == "_checksums.txt")
            {
                continue;
            }

            try
            {
                var relativePath = Path.GetRelativePath(snapshotPath, file);
                var checksum = CalculateFileChecksum(file);
                checksums.AppendLine($"{checksum}  {relativePath}");
            }
            catch (Exception)
            {
                // 跳过无法读取的文件
            }
        }

        File.WriteAllText(checksumFilePath, checksums.ToString());
    }

    /// <summary>
    /// 验证快照的校验和
    /// </summary>
    private (bool IsValid, List<string> MismatchedFiles) VerifySnapshotChecksums(string snapshotPath)
    {
        var checksumFilePath = Path.Combine(snapshotPath, "_checksums.txt");
        var mismatchedFiles = new List<string>();

        if (!File.Exists(checksumFilePath))
        {
            // 旧快照可能没有校验和文件，跳过验证
            return (true, mismatchedFiles);
        }

        try
        {
            var lines = File.ReadAllLines(checksumFilePath);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var parts = line.Split(new[] { "  " }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2)
                {
                    continue;
                }

                var expectedChecksum = parts[0].Trim();
                var relativePath = parts[1].Trim();
                var fullPath = Path.Combine(snapshotPath, relativePath);

                if (!File.Exists(fullPath))
                {
                    mismatchedFiles.Add(relativePath + " (文件不存在)");
                    continue;
                }

                try
                {
                    var actualChecksum = CalculateFileChecksum(fullPath);
                    if (actualChecksum != expectedChecksum)
                    {
                        mismatchedFiles.Add(relativePath + " (校验和不匹配)");
                    }
                }
                catch (Exception)
                {
                    mismatchedFiles.Add(relativePath + " (无法读取)");
                }
            }

            return (mismatchedFiles.Count == 0, mismatchedFiles);
        }
        catch (Exception)
        {
            // 校验和文件损坏或无法读取
            return (false, new List<string> { "校验和文件损坏" });
        }
    }

    /// <summary>
    /// 注册扩展点
    /// </summary>
    private void RegisterExtensionPoints()
    {
        var extensionPointManager = ExtensionPointManager.Instance;

        // 注册示例扩展点：快照保存前
        // 同步执行 + 出错停止：确保脚本执行完成后才继续保存，失败时询问用户是否继续
        extensionPointManager.RegisterExtensionPoint(
            "snapshot_before_save",
            "快照保存前",
            "在快照保存操作开始之前执行",
            "快照管理",
            ExtensionPointExecutionMode.Synchronous,
            ExtensionPointErrorHandling.StopOnError);

        // 注册扩展点：快照保存后 - 异步执行，不阻塞流程
        extensionPointManager.RegisterExtensionPoint(
            "snapshot_after_save",
            "快照保存后",
            "在快照保存操作完成之后执行",
            "快照管理",
            ExtensionPointExecutionMode.Asynchronous,
            ExtensionPointErrorHandling.ContinueOnError);

        // 注册扩展点：快照恢复前
        // 同步执行 + 出错停止：确保脚本执行完成后才继续恢复，失败时停止流程
        extensionPointManager.RegisterExtensionPoint(
            "snapshot_before_restore",
            "快照恢复前",
            "在快照恢复操作开始之前执行",
            "快照管理",
            ExtensionPointExecutionMode.Synchronous,
            ExtensionPointErrorHandling.StopOnError);

        // 注册扩展点：快照恢复后 - 异步执行
        extensionPointManager.RegisterExtensionPoint(
            "snapshot_after_restore",
            "快照恢复后",
            "在快照恢复操作完成之后执行",
            "快照管理",
            ExtensionPointExecutionMode.Asynchronous,
            ExtensionPointErrorHandling.ContinueOnError);
    }
}