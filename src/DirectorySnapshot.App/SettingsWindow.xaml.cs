using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App;

public partial class SettingsWindow : Window
{
    private AppConfig _config;
    private ObservableCollection<WorkDirectory> _sourceDirectories;
    private ObservableCollection<WorkDirectory> _targetDirectories;
    private GlobalHotkeyService? _hotkeyService;
    public bool SettingsChanged { get; private set; }

    public SettingsWindow(GlobalHotkeyService? hotkeyService = null)
    {
        InitializeComponent();
        _hotkeyService = hotkeyService;
        _config = AppConfig.Load();
        _sourceDirectories = new ObservableCollection<WorkDirectory>(_config.SourceDirectories);
        _targetDirectories = new ObservableCollection<WorkDirectory>(_config.TargetDirectories);
        LoadSettings();
    }

    private void LoadSettings()
    {
        // 工作目录配置
        SourceDirectoriesListBox.ItemsSource = _sourceDirectories;
        CurrentSourceDirectoryComboBox.ItemsSource = _sourceDirectories;

        var currentSourceDir = _sourceDirectories.FirstOrDefault(d => d.Path == _config.CurrentSourceDirectory);
        if (currentSourceDir != null)
        {
            CurrentSourceDirectoryComboBox.SelectedItem = currentSourceDir;
        }

        TargetDirectoriesListBox.ItemsSource = _targetDirectories;
        CurrentTargetDirectoryComboBox.ItemsSource = _targetDirectories;

        var currentTargetDir = _targetDirectories.FirstOrDefault(d => d.Path == _config.CurrentTargetDirectory);
        if (currentTargetDir != null)
        {
            CurrentTargetDirectoryComboBox.SelectedItem = currentTargetDir;
        }

        // 存储目录配置
        SnapshotStorageDirectoryTextBox.Text = _config.SnapshotStorageDirectory;
        BackupStorageDirectoryTextBox.Text = _config.BackupStorageDirectory;

        // 快捷键设置
        QuickSaveHotkeyTextBox.Text = _config.QuickSaveHotkey;
        SuperQuickSaveHotkeyTextBox.Text = _config.SuperQuickSaveHotkey;
        QuickRestoreHotkeyTextBox.Text = _config.QuickRestoreHotkey;
        SuperQuickRestoreHotkeyTextBox.Text = _config.SuperQuickRestoreHotkey;
        ShowHideWindowHotkeyTextBox.Text = _config.ShowHideWindowHotkey;

        // 手柄快捷键设置
        EnableGamepadHotkeysCheckBox.IsChecked = _config.EnableGamepadHotkeys;
        GamepadQuickSaveHotkeyTextBox.Text = _config.GamepadQuickSaveHotkey;
        GamepadSuperQuickSaveHotkeyTextBox.Text = _config.GamepadSuperQuickSaveHotkey;
        GamepadQuickRestoreHotkeyTextBox.Text = _config.GamepadQuickRestoreHotkey;
        GamepadSuperQuickRestoreHotkeyTextBox.Text = _config.GamepadSuperQuickRestoreHotkey;
        GamepadShowHideWindowHotkeyTextBox.Text = _config.GamepadShowHideWindowHotkey;
        UpdateGamepadHotkeysState();

        // 热键模式设置
        if (_config.HotkeyMode == "GameMode")
        {
            GameModeRadioButton.IsChecked = true;
        }
        else
        {
            StandardModeRadioButton.IsChecked = true;
        }

        // 行为设置
        AutoBackupCheckBox.IsChecked = _config.AutoBackupBeforeRestore;
        ShowNotificationsCheckBox.IsChecked = _config.ShowNotifications;
        RetentionDaysTextBox.Text = _config.SnapshotRetentionDays.ToString();

        // 通知设置
        var position = _config.NotificationPosition;
        if (position >= 0 && position < NotificationPositionComboBox.Items.Count)
        {
            NotificationPositionComboBox.SelectedIndex = position;
        }
        else
        {
            NotificationPositionComboBox.SelectedIndex = 0; // 默认右下角
        }

        // 加载新的独立语音配置
        if (!_config.PlaySaveSuccessSound)
        {
            SaveSuccessSoundPathTextBox.Text = "DISABLED";
        }
        else
        {
            SaveSuccessSoundPathTextBox.Text = _config.SaveSuccessSoundPath;
        }

        if (!_config.PlayRestoreSuccessSound)
        {
            RestoreSuccessSoundPathTextBox.Text = "DISABLED";
        }
        else
        {
            RestoreSuccessSoundPathTextBox.Text = _config.RestoreSuccessSoundPath;
        }
    }

    // 源目录管理
    private void BrowseSourceDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FolderBrowserDialog
        {
            Description = "选择源目录",
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            NewSourceDirectoryTextBox.Text = dialog.SelectedPath;
        }
    }

    private void AddSourceDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var path = NewSourceDirectoryTextBox.Text.Trim();
        if (string.IsNullOrEmpty(path))
        {
            System.Windows.MessageBox.Show("请输入源目录路径", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!Directory.Exists(path))
        {
            System.Windows.MessageBox.Show("目录不存在", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (_sourceDirectories.Any(d => d.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
        {
            System.Windows.MessageBox.Show("该目录已存在于列表中", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var displayName = Path.GetFileName(path) ?? "源目录";
        _sourceDirectories.Add(new WorkDirectory { Path = path, DisplayName = displayName });
        NewSourceDirectoryTextBox.Clear();
    }

    private void RemoveSourceDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button button && button.DataContext is WorkDirectory dir)
        {
            if (_sourceDirectories.Count <= 1)
            {
                System.Windows.MessageBox.Show("至少需要保留一个源目录", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _sourceDirectories.Remove(dir);

            // 如果删除的是当前目录，自动选择第一个
            if (_config.CurrentSourceDirectory == dir.Path && _sourceDirectories.Any())
            {
                CurrentSourceDirectoryComboBox.SelectedIndex = 0;
            }
        }
    }

    // 目标目录管理
    private void BrowseTargetDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FolderBrowserDialog
        {
            Description = "选择目标目录",
            ShowNewFolderButton = true
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            NewTargetDirectoryTextBox.Text = dialog.SelectedPath;
        }
    }

    private void AddTargetDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        var path = NewTargetDirectoryTextBox.Text.Trim();
        if (string.IsNullOrEmpty(path))
        {
            System.Windows.MessageBox.Show("请输入目标目录路径", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!Directory.Exists(path))
        {
            System.Windows.MessageBox.Show("目录不存在", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        if (_targetDirectories.Any(d => d.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
        {
            System.Windows.MessageBox.Show("该目录已存在于列表中", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var displayName = Path.GetFileName(path) ?? "目标目录";
        _targetDirectories.Add(new WorkDirectory { Path = path, DisplayName = displayName });
        NewTargetDirectoryTextBox.Clear();
    }

    private void RemoveTargetDirectoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button button && button.DataContext is WorkDirectory dir)
        {
            if (_targetDirectories.Count <= 1)
            {
                System.Windows.MessageBox.Show("至少需要保留一个目标目录", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _targetDirectories.Remove(dir);

            // 如果删除的是当前目录，自动选择第一个
            if (_config.CurrentTargetDirectory == dir.Path && _targetDirectories.Any())
            {
                CurrentTargetDirectoryComboBox.SelectedIndex = 0;
            }
        }
    }

    // 存储目录配置
    private void BrowseSnapshotStorageButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FolderBrowserDialog
        {
            Description = "选择快照存储目录",
            ShowNewFolderButton = true
        };

        if (!string.IsNullOrEmpty(SnapshotStorageDirectoryTextBox.Text) &&
            Directory.Exists(SnapshotStorageDirectoryTextBox.Text))
        {
            dialog.SelectedPath = SnapshotStorageDirectoryTextBox.Text;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            SnapshotStorageDirectoryTextBox.Text = dialog.SelectedPath;
        }
    }

    private void BrowseBackupStorageButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FolderBrowserDialog
        {
            Description = "选择备份存储目录",
            ShowNewFolderButton = true
        };

        if (!string.IsNullOrEmpty(BackupStorageDirectoryTextBox.Text) &&
            Directory.Exists(BackupStorageDirectoryTextBox.Text))
        {
            dialog.SelectedPath = BackupStorageDirectoryTextBox.Text;
        }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            BackupStorageDirectoryTextBox.Text = dialog.SelectedPath;
        }
    }

    // 快捷键设置
    private void SetQuickSaveHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetHotkey(QuickSaveHotkeyTextBox);
    }

    private void SetSuperQuickSaveHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetHotkey(SuperQuickSaveHotkeyTextBox);
    }

    private void SetQuickRestoreHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetHotkey(QuickRestoreHotkeyTextBox);
    }

    private void SetSuperQuickRestoreHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetHotkey(SuperQuickRestoreHotkeyTextBox);
    }

    private void SetShowHideWindowHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetHotkey(ShowHideWindowHotkeyTextBox);
    }

    private void SetHotkey(System.Windows.Controls.TextBox textBox)
    {
        var dialog = new HotkeyInputDialog(_hotkeyService);
        dialog.Owner = this;

        if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.HotkeyString))
        {
            textBox.Text = dialog.HotkeyString;
        }
    }

    // 保存设置
    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // 验证输入
            if (!ValidateSettings())
            {
                return;
            }

            // 保存工作目录配置
            _config.SourceDirectories = _sourceDirectories.ToList();
            _config.TargetDirectories = _targetDirectories.ToList();

            if (CurrentSourceDirectoryComboBox.SelectedItem is WorkDirectory selectedSource)
            {
                _config.CurrentSourceDirectory = selectedSource.Path;
            }

            if (CurrentTargetDirectoryComboBox.SelectedItem is WorkDirectory selectedTarget)
            {
                _config.CurrentTargetDirectory = selectedTarget.Path;
            }

            // 保存存储目录配置
            _config.SnapshotStorageDirectory = SnapshotStorageDirectoryTextBox.Text.Trim();
            _config.BackupStorageDirectory = BackupStorageDirectoryTextBox.Text.Trim();

            // 保存快捷键设置前先记录旧值
            var oldQuickSave = _config.QuickSaveHotkey;
            var oldSuperQuickSave = _config.SuperQuickSaveHotkey;
            var oldQuickRestore = _config.QuickRestoreHotkey;
            var oldSuperQuickRestore = _config.SuperQuickRestoreHotkey;
            var oldShowHideWindow = _config.ShowHideWindowHotkey;

            // 保存快捷键设置（当前从TextBox读取，实际应该从设置对话框获取）
            _config.QuickSaveHotkey = QuickSaveHotkeyTextBox.Text;
            _config.SuperQuickSaveHotkey = SuperQuickSaveHotkeyTextBox.Text;
            _config.QuickRestoreHotkey = QuickRestoreHotkeyTextBox.Text;
            _config.SuperQuickRestoreHotkey = SuperQuickRestoreHotkeyTextBox.Text;
            _config.ShowHideWindowHotkey = ShowHideWindowHotkeyTextBox.Text;

            // 保存手柄快捷键设置
            _config.EnableGamepadHotkeys = EnableGamepadHotkeysCheckBox.IsChecked == true;
            _config.GamepadQuickSaveHotkey = GamepadQuickSaveHotkeyTextBox.Text;
            _config.GamepadSuperQuickSaveHotkey = GamepadSuperQuickSaveHotkeyTextBox.Text;
            _config.GamepadQuickRestoreHotkey = GamepadQuickRestoreHotkeyTextBox.Text;
            _config.GamepadSuperQuickRestoreHotkey = GamepadSuperQuickRestoreHotkeyTextBox.Text;
            _config.GamepadShowHideWindowHotkey = GamepadShowHideWindowHotkeyTextBox.Text;

            // 检测热键是否有变化
            bool hotkeyChanged = oldQuickSave != _config.QuickSaveHotkey ||
                                 oldSuperQuickSave != _config.SuperQuickSaveHotkey ||
                                 oldQuickRestore != _config.QuickRestoreHotkey ||
                                 oldSuperQuickRestore != _config.SuperQuickRestoreHotkey ||
                                 oldShowHideWindow != _config.ShowHideWindowHotkey;

            // 保存热键模式设置
            var previousMode = _config.HotkeyMode;
            _config.HotkeyMode = GameModeRadioButton.IsChecked == true ? "GameMode" : "Standard";

            // 如果热键模式发生变化，提示用户重启
            bool hotkeyModeChanged = previousMode != _config.HotkeyMode;

            // 保存行为设置
            _config.AutoBackupBeforeRestore = AutoBackupCheckBox.IsChecked == true;
            _config.ShowNotifications = ShowNotificationsCheckBox.IsChecked == true;

            if (int.TryParse(RetentionDaysTextBox.Text, out int retentionDays) && retentionDays >= 0)
            {
                _config.SnapshotRetentionDays = retentionDays;
            }

            // 保存通知设置
            if (NotificationPositionComboBox.SelectedIndex >= 0)
            {
                _config.NotificationPosition = NotificationPositionComboBox.SelectedIndex;
            }

            // 保存新的独立语音配置
            var saveSoundPath = SaveSuccessSoundPathTextBox.Text.Trim();
            var restoreSoundPath = RestoreSuccessSoundPathTextBox.Text.Trim();

            // 处理保存成功声音配置
            if (saveSoundPath == "DISABLED")
            {
                _config.SaveSuccessSoundPath = "";
                _config.PlaySaveSuccessSound = false; // 禁用
            }
            else
            {
                _config.SaveSuccessSoundPath = saveSoundPath;
                _config.PlaySaveSuccessSound = true; // 启用（空字符串表示使用系统默认声音）
            }

            // 处理恢复成功声音配置
            if (restoreSoundPath == "DISABLED")
            {
                _config.RestoreSuccessSoundPath = "";
                _config.PlayRestoreSuccessSound = false; // 禁用
            }
            else
            {
                _config.RestoreSuccessSoundPath = restoreSoundPath;
                _config.PlayRestoreSuccessSound = true; // 启用（空字符串表示使用系统默认声音）
            }

            _config.Save();
            SettingsChanged = true;

            // 检查是否需要重启（热键或热键模式变化）
            bool needsRestart = hotkeyModeChanged || hotkeyChanged;

            if (needsRestart)
            {
                string message = "设置已保存成功！\n\n检测到";
                if (hotkeyModeChanged && hotkeyChanged)
                {
                    message += "热键和热键模式已更改";
                }
                else if (hotkeyModeChanged)
                {
                    message += "热键模式已更改";
                }
                else
                {
                    message += "热键已更改";
                }
                message += "，需要重启应用程序才能生效。\n\n是否现在重启？";

                var result = System.Windows.MessageBox.Show(
                    message,
                    "需要重启",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // 重启应用程序
                    DialogResult = true;  // 设置结果以便主窗口更新配置
                    System.Diagnostics.Process.Start(System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? "");
                    System.Windows.Application.Current.Shutdown();
                    return;  // 避免继续执行后面的代码
                }
                // 用户选择不重启，仍然需要设置 DialogResult
            }
            else
            {
                System.Windows.MessageBox.Show("设置已保存成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            // 设置对话框结果为true，以便主窗口知道需要重新加载配置
            DialogResult = true;
            Close();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"保存设置失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private bool ValidateSettings()
    {
        // 验证至少有一个源目录和目标目录
        if (!_sourceDirectories.Any())
        {
            System.Windows.MessageBox.Show("请至少添加一个源目录", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!_targetDirectories.Any())
        {
            System.Windows.MessageBox.Show("请至少添加一个目标目录", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        // 验证存储目录
        var snapshotStorage = SnapshotStorageDirectoryTextBox.Text.Trim();
        if (string.IsNullOrEmpty(snapshotStorage))
        {
            System.Windows.MessageBox.Show("请设置快照存储目录", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        var backupStorage = BackupStorageDirectoryTextBox.Text.Trim();
        if (string.IsNullOrEmpty(backupStorage))
        {
            System.Windows.MessageBox.Show("请设置备份存储目录", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        // 验证快照保留天数
        if (!int.TryParse(RetentionDaysTextBox.Text, out int retentionDays) || retentionDays < 0)
        {
            System.Windows.MessageBox.Show("快照保留天数必须是大于或等于0的整数", "验证错误", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        // 验证快捷键配置
        var hotkeys = new (string Name, string Value)[]
        {
            ("快速保存", QuickSaveHotkeyTextBox.Text.Trim()),
            ("极速保存", SuperQuickSaveHotkeyTextBox.Text.Trim()),
            ("快速恢复", QuickRestoreHotkeyTextBox.Text.Trim()),
            ("极速恢复", SuperQuickRestoreHotkeyTextBox.Text.Trim()),
            ("显示/隐藏窗口", ShowHideWindowHotkeyTextBox.Text.Trim())
        };

        foreach (var (name, value) in hotkeys)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                System.Windows.MessageBox.Show(
                    $"请设置【{name}】快捷键！\n\n快捷键不能为空，请点击\"设置\"按钮配置快捷键。",
                    "快捷键配置错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return false;
            }
        }

        // 检查快捷键是否重复
        var duplicates = hotkeys
            .GroupBy(h => h.Value.ToLower())
            .Where(g => g.Count() > 1)
            .Select(g => new { Hotkey = g.Key, Names = string.Join("、", g.Select(x => x.Name)) })
            .ToList();

        if (duplicates.Any())
        {
            var message = "检测到重复的快捷键配置：\n\n";
            foreach (var dup in duplicates)
            {
                message += $"快捷键 [{dup.Hotkey}] 被以下功能重复使用：{dup.Names}\n";
            }
            message += "\n每个快捷键只能绑定一个功能，请修改配置。";

            System.Windows.MessageBox.Show(message, "快捷键重复", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        // 验证语音文件配置
        var audioFiles = new (string Name, string Path, bool IsEnabled)[]
        {
            ("保存成功语音", SaveSuccessSoundPathTextBox.Text.Trim(),
                SaveSuccessSoundPathTextBox.Text.Trim() != "DISABLED"),
            ("恢复成功语音", RestoreSuccessSoundPathTextBox.Text.Trim(),
                RestoreSuccessSoundPathTextBox.Text.Trim() != "DISABLED")
        };

        foreach (var (name, path, isEnabled) in audioFiles)
        {
            // 跳过禁用的语音
            if (!isEnabled || path == "DISABLED")
                continue;

            // 空路径表示使用系统默认声音，允许
            if (string.IsNullOrWhiteSpace(path))
                continue;

            // 验证文件存在性
            if (!File.Exists(path))
            {
                var result = System.Windows.MessageBox.Show(
                    $"【{name}】文件不存在：\n\n{path}\n\n" +
                    "是否继续保存配置？（将使用系统默认声音）",
                    "语音文件缺失",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.No)
                    return false;

                // 用户选择继续，跳到下一个文件
                continue;
            }

            // 验证文件格式
            var extension = Path.GetExtension(path).ToLower();
            if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
            {
                System.Windows.MessageBox.Show(
                    $"【{name}】格式不支持：{extension}\n\n" +
                    "仅支持以下格式：\n" +
                    "• WAV (.wav)\n" +
                    "• MP3 (.mp3)\n" +
                    "• M4A (.m4a)\n\n" +
                    "请选择正确格式的音频文件。",
                    "语音格式错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return false;
            }

            // 验证文件可读性
            try
            {
                using (var fs = File.OpenRead(path))
                {
                    // 尝试读取文件头，验证文件可读
                    var buffer = new byte[Math.Min(1024, fs.Length)];
                    fs.Read(buffer, 0, buffer.Length);
                }
            }
            catch (UnauthorizedAccessException)
            {
                System.Windows.MessageBox.Show(
                    $"【{name}】无访问权限：\n\n{path}\n\n" +
                    "请检查文件权限设置。",
                    "文件访问错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return false;
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(
                    $"【{name}】无法读取：\n\n{path}\n\n" +
                    $"错误信息：{ex.Message}",
                    "文件读取错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return false;
            }
        }

        return true;
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        var result = System.Windows.MessageBox.Show(
            "确定要重置所有设置为默认值吗？",
            "确认",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _config = new AppConfig();
            _sourceDirectories.Clear();
            _targetDirectories.Clear();
            LoadSettings();
        }
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    // 处理ListBox的滚动嵌套问题
    private void ListBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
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

    // 热键模式单选按钮事件处理
    private void HotkeyModeRadioButton_Checked(object sender, RoutedEventArgs e)
    {
        // 可以在这里添加模式切换时的额外逻辑，比如显示提示信息
        // 目前只需要在保存时处理即可
    }

    // 浏览保存成功声音文件
    private void BrowseSaveSoundButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择保存成功声音文件",
            Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a|所有文件 (*.*)|*.*",
            FilterIndex = 1
        };

        if (openFileDialog.ShowDialog() == true)
        {
            SaveSuccessSoundPathTextBox.Text = openFileDialog.FileName;
        }
    }

    // 导入保存成功声音文件到应用数据目录
    private void ImportSaveSoundButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择保存成功声音文件",
            Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a|所有文件 (*.*)|*.*",
            FilterIndex = 1
        };

        if (openFileDialog.ShowDialog() == true)
        {
            ImportAudioFile(openFileDialog.FileName, "save_success", SaveSuccessSoundPathTextBox);
        }
    }

    // 测试保存成功声音
    private void TestSaveSoundButton_Click(object sender, RoutedEventArgs e)
    {
        var soundPath = SaveSuccessSoundPathTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(soundPath))
        {
            // 测试系统默认声音
            Helpers.AudioHelper.PlayNotificationSound("");
            System.Windows.MessageBox.Show("正在播放系统默认声音", "测试保存成功声音", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else if (!File.Exists(soundPath))
        {
            System.Windows.MessageBox.Show("声音文件不存在！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        else
        {
            var extension = Path.GetExtension(soundPath).ToLower();
            if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
            {
                System.Windows.MessageBox.Show("仅支持 WAV、MP3 和 M4A 格式的音频文件！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Helpers.AudioHelper.PlayNotificationSound(soundPath);
            System.Windows.MessageBox.Show($"正在播放: {Path.GetFileName(soundPath)}", "测试保存成功声音", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    // 禁用保存成功声音
    private void ClearSaveSoundButton_Click(object sender, RoutedEventArgs e)
    {
        SaveSuccessSoundPathTextBox.Text = "DISABLED";
        System.Windows.MessageBox.Show("已禁用保存成功语音，将不播放任何声音", "禁用成功", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // 浏览恢复成功声音文件
    private void BrowseRestoreSoundButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择恢复成功声音文件",
            Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a|所有文件 (*.*)|*.*",
            FilterIndex = 1
        };

        if (openFileDialog.ShowDialog() == true)
        {
            RestoreSuccessSoundPathTextBox.Text = openFileDialog.FileName;
        }
    }

    // 导入恢复成功声音文件到应用数据目录
    private void ImportRestoreSoundButton_Click(object sender, RoutedEventArgs e)
    {
        var openFileDialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "选择恢复成功声音文件",
            Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a|所有文件 (*.*)|*.*",
            FilterIndex = 1
        };

        if (openFileDialog.ShowDialog() == true)
        {
            ImportAudioFile(openFileDialog.FileName, "restore_success", RestoreSuccessSoundPathTextBox);
        }
    }

    // 测试恢复成功声音
    private void TestRestoreSoundButton_Click(object sender, RoutedEventArgs e)
    {
        var soundPath = RestoreSuccessSoundPathTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(soundPath))
        {
            // 测试系统默认声音
            Helpers.AudioHelper.PlayNotificationSound("");
            System.Windows.MessageBox.Show("正在播放系统默认声音", "测试恢复成功声音", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else if (!File.Exists(soundPath))
        {
            System.Windows.MessageBox.Show("声音文件不存在！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        else
        {
            var extension = Path.GetExtension(soundPath).ToLower();
            if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
            {
                System.Windows.MessageBox.Show("仅支持 WAV、MP3 和 M4A 格式的音频文件！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Helpers.AudioHelper.PlayNotificationSound(soundPath);
            System.Windows.MessageBox.Show($"正在播放: {Path.GetFileName(soundPath)}", "测试恢复成功声音", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    // 禁用恢复成功声音
    private void ClearRestoreSoundButton_Click(object sender, RoutedEventArgs e)
    {
        RestoreSuccessSoundPathTextBox.Text = "DISABLED";
        System.Windows.MessageBox.Show("已禁用恢复成功语音，将不播放任何声音", "禁用成功", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    // 导入音频文件的通用方法
    private void ImportAudioFile(string sourceFile, string filePrefix, System.Windows.Controls.TextBox targetTextBox)
    {
        try
        {
            // 验证源文件
            if (!File.Exists(sourceFile))
            {
                System.Windows.MessageBox.Show("选择的文件不存在！", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // 验证文件格式
            var extension = Path.GetExtension(sourceFile).ToLower();
            if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
            {
                System.Windows.MessageBox.Show(
                    $"不支持的文件格式：{extension}\n\n仅支持 WAV、MP3 和 M4A 格式。",
                    "格式错误",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            // 获取音频资源目录
            var audioDir = AppConfig.GetAudioResourcesPath();

            // 生成目标文件名（保留原扩展名）
            var fileName = Path.GetFileName(sourceFile);
            var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var targetFileName = $"{filePrefix}_{timestamp}{extension}";
            var targetFile = Path.Combine(audioDir, targetFileName);

            // 检查目标文件是否已存在
            if (File.Exists(targetFile))
            {
                var result = System.Windows.MessageBox.Show(
                    $"目标文件已存在：\n{targetFileName}\n\n是否覆盖？",
                    "确认覆盖",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.No)
                    return;
            }

            // 复制文件
            File.Copy(sourceFile, targetFile, overwrite: true);

            // 更新文本框
            targetTextBox.Text = targetFile;

            // 显示成功消息
            System.Windows.MessageBox.Show(
                $"文件已成功导入：\n\n{targetFileName}\n\n存储位置：\n{audioDir}",
                "导入成功",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"导入文件失败：\n\n{ex.Message}",
                "导入错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // 打开脚本编辑器
    private void OpenScriptEditorButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var scriptEditor = new ScriptEditorWindow();
            scriptEditor.Owner = this;
            scriptEditor.ShowDialog();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"打开脚本编辑器失败：{ex.Message}",
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // 查看脚本编程指南
    private void ViewScriptGuideButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var guidePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "docs", "脚本编程指南.md");

            // 如果 docs 文件夹不在程序目录，尝试项目根目录
            if (!File.Exists(guidePath))
            {
                var projectRoot = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", ".."));
                guidePath = Path.Combine(projectRoot, "docs", "脚本编程指南.md");
            }

            if (File.Exists(guidePath))
            {
                // 使用默认程序打开 Markdown 文件
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = guidePath,
                    UseShellExecute = true
                });
            }
            else
            {
                System.Windows.MessageBox.Show(
                    $"找不到脚本编程指南文件。\n\n预期位置：{guidePath}\n\n请确保文件存在。",
                    "文件不存在",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"打开编程指南失败：{ex.Message}",
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    // 手柄快捷键设置
    private void EnableGamepadHotkeysCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
    {
        UpdateGamepadHotkeysState();
    }

    private void UpdateGamepadHotkeysState()
    {
        bool isEnabled = EnableGamepadHotkeysCheckBox.IsChecked == true;
        GamepadHotkeysPanel.IsEnabled = isEnabled;
        GamepadHotkeysPanel.Opacity = isEnabled ? 1.0 : 0.5;
    }

    private void SetGamepadQuickSaveHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetGamepadHotkey(GamepadQuickSaveHotkeyTextBox);
    }

    private void SetGamepadSuperQuickSaveHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetGamepadHotkey(GamepadSuperQuickSaveHotkeyTextBox);
    }

    private void SetGamepadQuickRestoreHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetGamepadHotkey(GamepadQuickRestoreHotkeyTextBox);
    }

    private void SetGamepadSuperQuickRestoreHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetGamepadHotkey(GamepadSuperQuickRestoreHotkeyTextBox);
    }

    private void SetGamepadShowHideWindowHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        SetGamepadHotkey(GamepadShowHideWindowHotkeyTextBox);
    }

    private void ClearGamepadQuickSaveHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        GamepadQuickSaveHotkeyTextBox.Text = "";
    }

    private void ClearGamepadSuperQuickSaveHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        GamepadSuperQuickSaveHotkeyTextBox.Text = "";
    }

    private void ClearGamepadQuickRestoreHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        GamepadQuickRestoreHotkeyTextBox.Text = "";
    }

    private void ClearGamepadSuperQuickRestoreHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        GamepadSuperQuickRestoreHotkeyTextBox.Text = "";
    }

    private void ClearGamepadShowHideWindowHotkeyButton_Click(object sender, RoutedEventArgs e)
    {
        GamepadShowHideWindowHotkeyTextBox.Text = "";
    }

    private void SetGamepadHotkey(System.Windows.Controls.TextBox textBox)
    {
        // 创建临时的手柄服务用于捕获按键
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;
        var typedLogger = new Services.LoggerAdapter<Infrastructure.Gamepads.XInputGamepadService>(logger);
        var gamepadService = new Infrastructure.Gamepads.XInputGamepadService(typedLogger);

        try
        {
            var dialog = new GamepadInputDialog(gamepadService);
            dialog.Owner = this;

            if (dialog.ShowDialog() == true && !string.IsNullOrEmpty(dialog.GamepadButtonString))
            {
                textBox.Text = dialog.GamepadButtonString;
            }
        }
        finally
        {
            // 清理临时服务
            gamepadService?.Dispose();
        }
    }

    // 打开键盘重映射配置窗口
    private void OpenKeyRemapButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            // 获取或创建KeyboardRemapService实例
            // 注意：在实际使用中，这个服务应该由MainWindow管理并传递进来
            // 这里为了简化，临时创建一个实例
            var remapService = MainWindow.KeyRemapService;

            if (remapService == null)
            {
                System.Windows.MessageBox.Show(
                    "键盘重映射服务未初始化。\n\n请重启应用程序后再试。",
                    "服务未就绪",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            var remapWindow = new KeyRemapWindow(remapService);
            remapWindow.Owner = this;
            remapWindow.ShowDialog();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"打开键盘重映射配置失败：{ex.Message}",
                "错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}