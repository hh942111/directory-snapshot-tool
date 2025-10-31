using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using DirectorySnapshot.App.Helpers;
using DirectorySnapshot.App.Services;
using DirectorySnapshot.Infrastructure.Gamepads;
using DirectorySnapshot.Core.Interfaces;
using MessageBox = System.Windows.MessageBox;

namespace DirectorySnapshot.App
{
    public partial class RestoreSnapshotDialog : Window
    {
        public enum ConflictResolution
        {
            Overwrite,
            Backup,
            Skip
        }

        public class RestoreOptions
        {
            public ConflictResolution ConflictResolution { get; set; } = ConflictResolution.Overwrite;
            public string TargetDirectory { get; set; } = "";
            public bool RestoreFiles { get; set; } = true;
            public bool RestoreStructure { get; set; } = true;
            public bool AutoBackup { get; set; } = false;
        }

        public SnapshotDisplayItem? SelectedSnapshot { get; private set; }
        public RestoreOptions Options { get; private set; } = new RestoreOptions();
        public string TargetDirectory { get; private set; } = "";
        public IntPtr PreviousForegroundWindow { get; private set; } = IntPtr.Zero;

        private List<SnapshotDisplayItem> _allSnapshots = new List<SnapshotDisplayItem>();
        private readonly XInputGamepadService? _gamepadService;

        public RestoreSnapshotDialog(XInputGamepadService? gamepadService = null)
        {
            // 在对话框打开前，保存当前前台窗口句柄（通常是游戏窗口或其他应用）
            PreviousForegroundWindow = WindowHelper.GetCurrentForegroundWindow();

            _gamepadService = gamepadService;

            InitializeComponent();
            Loaded += RestoreSnapshotDialog_Loaded;

            // 强制激活窗口以确保显示在最前端（包括游戏之上）并获得焦点
            // 在多个事件中调用以确保焦点正确设置
            ContentRendered += (s, e) => WindowHelper.ForceActivateWindow(this);
            Activated += (s, e) =>
            {
                // 激活时强制设置焦点到快照列表
                SnapshotsListBox?.Focus();
            };

            // 注册手柄导航快捷键
            if (_gamepadService != null)
            {
                RegisterGamepadNavigation();
            }
            else
            {
                // 如果没有手柄服务，隐藏手柄状态栏
                UpdateGamepadStatus(false);
            }

            // 在关闭时清理手柄快捷键
            Closed += (s, e) => UnregisterGamepadNavigation();
        }

        private async void RestoreSnapshotDialog_Loaded(object sender, RoutedEventArgs e)
        {
            // 强制激活窗口以确保显示在最前端（包括游戏之上）
            WindowHelper.ForceActivateWindow(this);

            await LoadSnapshotsAsync();
        }

        private async Task LoadSnapshotsAsync()
        {
            try
            {
                // 使用缓存服务加载快照（如果主窗口已加载则直接使用缓存）
                var cacheService = SnapshotCacheService.Instance;
                var success = await cacheService.LoadSnapshotsAsync(forceRefresh: false);

                if (!success)
                {
                    MessageBox.Show("快照目录不存在！", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    _allSnapshots.Clear();
                    UpdateSnapshotList();
                    return;
                }

                // 从缓存获取快照列表（缩略图已经加载好了）
                _allSnapshots = cacheService.CachedSnapshots.ToList();
                UpdateSnapshotList();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载快照列表失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                _allSnapshots.Clear();
                UpdateSnapshotList();
            }
        }

        private void UpdateSnapshotList()
        {
            if (_allSnapshots == null) return;

            var searchText = SearchTextBox?.Text?.Trim().ToLower() ?? "";
            IEnumerable<SnapshotDisplayItem> filteredSnapshots = _allSnapshots;

            // 应用搜索过滤
            if (!string.IsNullOrEmpty(searchText))
            {
                filteredSnapshots = filteredSnapshots.Where(s =>
                    s != null && (
                    (s.Title?.ToLower()?.Contains(searchText) ?? false) ||
                    (s.Description?.ToLower()?.Contains(searchText) ?? false) ||
                    (s.SourcePath?.ToLower()?.Contains(searchText) ?? false)));
            }

            // 应用日期过滤
            if (DateFilterComboBox != null && DateFilterComboBox.SelectedIndex > 0)
            {
                var now = DateTime.Now;
                switch (DateFilterComboBox.SelectedIndex)
                {
                    case 1: // 今天
                        filteredSnapshots = filteredSnapshots.Where(s => s.CreationTime.Date == now.Date);
                        break;
                    case 2: // 最近7天
                        filteredSnapshots = filteredSnapshots.Where(s => s.CreationTime >= now.AddDays(-7));
                        break;
                    case 3: // 最近30天
                        filteredSnapshots = filteredSnapshots.Where(s => s.CreationTime >= now.AddDays(-30));
                        break;
                }
            }

            // 获取当前优先快照并标记
            var config = AppConfig.Load();
            var prioritySnapshotName = config.CurrentPrioritySnapshot;

            // 标记优先快照并排序：优先快照置顶，其他按时间降序
            var resultList = filteredSnapshots
                .Select(s => {
                    s.IsPrioritySnapshot = !string.IsNullOrEmpty(prioritySnapshotName) &&
                                          s.SnapshotName == prioritySnapshotName;
                    return s;
                })
                .OrderByDescending(s => s.IsPrioritySnapshot)
                .ThenByDescending(s => s.CreationTime)
                .ToList();

            if (SnapshotsListBox != null)
            {
                SnapshotsListBox.ItemsSource = resultList;
            }

            // 更新筛选状态文本
            UpdateFilterStatus(resultList.Count);
        }

        private void UpdateFilterStatus(int filteredCount)
        {
            if (FilterStatusTextBlock == null) return;

            var hasSearch = !string.IsNullOrWhiteSpace(SearchTextBox?.Text);
            var hasDateFilter = DateFilterComboBox?.SelectedIndex > 0;

            if (!hasSearch && !hasDateFilter)
            {
                FilterStatusTextBlock.Text = $"显示所有快照 ({filteredCount} 个)";
            }
            else
            {
                var filters = new List<string>();
                if (hasSearch) filters.Add("搜索");
                if (hasDateFilter) filters.Add("日期");
                FilterStatusTextBlock.Text = $"已筛选 ({filteredCount} 个) - {string.Join("、", filters)}";
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            UpdateSnapshotList();
        }

        private void DateFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateSnapshotList();
        }

        private void ClearFilterButton_Click(object sender, RoutedEventArgs e)
        {
            // 清除搜索文本
            if (SearchTextBox != null)
            {
                SearchTextBox.Text = "";
            }

            // 重置日期过滤为"所有日期"
            if (DateFilterComboBox != null)
            {
                DateFilterComboBox.SelectedIndex = 0;
            }

            // 刷新列表（会在事件处理器中自动调用UpdateSnapshotList）
        }

        private void SnapshotsListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (SnapshotsListBox.SelectedItem is SnapshotDisplayItem selectedSnapshot)
            {
                // 更新预览截图
                LoadSnapshotPreview(selectedSnapshot);

                // 更新详细信息 - 添加空值检查
                if (TitleText != null)
                    TitleText.Text = selectedSnapshot.Title;

                if (DescriptionText != null)
                    DescriptionText.Text = string.IsNullOrEmpty(selectedSnapshot.Description) ? "无描述" : selectedSnapshot.Description;

                if (CreationTimeText != null)
                    CreationTimeText.Text = selectedSnapshot.CreationTime.ToString("yyyy年MM月dd日 HH:mm:ss");

                if (SourcePathText != null)
                    SourcePathText.Text = selectedSnapshot.SourcePath;

                // 更新目标目录显示 - 使用配置中的当前目标目录
                if (TargetDirectoryText != null)
                {
                    var config = AppConfig.Load();
                    var targetDir = config.CurrentTargetDirectory;
                    if (!string.IsNullOrEmpty(targetDir) && Directory.Exists(targetDir))
                    {
                        TargetDirectoryText.Text = $"将恢复到：{targetDir}";
                    }
                    else
                    {
                        TargetDirectoryText.Text = $"将恢复到：{selectedSnapshot.SourcePath}（配置中的目标目录不可用）";
                    }
                }

                // 统计文件信息
                try
                {
                    var config = AppConfig.Load();
                    var snapshotPath = Path.Combine(config.SnapshotStorageDirectory, selectedSnapshot.SnapshotName);

                    if (Directory.Exists(snapshotPath))
                    {
                        var fileCount = Directory.GetFiles(snapshotPath, "*", SearchOption.AllDirectories).Length;
                        var dirCount = Directory.GetDirectories(snapshotPath, "*", SearchOption.AllDirectories).Length;
                        if (ContentStatsText != null)
                            ContentStatsText.Text = $"包含 {fileCount} 个文件，{dirCount} 个目录";
                    }
                    else
                    {
                        if (ContentStatsText != null)
                            ContentStatsText.Text = "快照目录不存在";
                    }
                }
                catch
                {
                    if (ContentStatsText != null)
                        ContentStatsText.Text = "无法读取快照信息";
                }
            }
            else
            {
                // 清空显示
                if (ScreenshotPreview != null)
                    ScreenshotPreview.Source = null;

                if (TitleText != null)
                    TitleText.Text = "未选择快照";

                if (DescriptionText != null)
                    DescriptionText.Text = "";

                if (CreationTimeText != null)
                    CreationTimeText.Text = "";

                if (SourcePathText != null)
                    SourcePathText.Text = "";

                if (ContentStatsText != null)
                    ContentStatsText.Text = "";

                if (TargetDirectoryText != null)
                {
                    var config = AppConfig.Load();
                    var targetDir = config.CurrentTargetDirectory;
                    if (!string.IsNullOrEmpty(targetDir) && Directory.Exists(targetDir))
                    {
                        TargetDirectoryText.Text = $"将恢复到：{targetDir}";
                    }
                    else
                    {
                        TargetDirectoryText.Text = "请在设置中配置目标目录";
                    }
                }
            }
        }

        private void LoadSnapshotPreview(SnapshotDisplayItem snapshot)
        {
            try
            {
                var config = AppConfig.Load();
                var screenshotPath = Path.Combine(config.SnapshotStorageDirectory, snapshot.SnapshotName, "_screenshot.png");

                if (File.Exists(screenshotPath))
                {
                    var bitmap = new System.Windows.Media.Imaging.BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
                    bitmap.CreateOptions = System.Windows.Media.Imaging.BitmapCreateOptions.IgnoreImageCache;
                    bitmap.UriSource = new Uri(screenshotPath, UriKind.Absolute);
                    bitmap.DecodePixelWidth = 500; // 大图预览
                    bitmap.EndInit();
                    bitmap.Freeze();
                    ScreenshotPreview.Source = bitmap;
                }
                else
                {
                    ScreenshotPreview.Source = null;
                }
            }
            catch
            {
                ScreenshotPreview.Source = null;
            }
        }

        private void RestoreButton_Click(object sender, RoutedEventArgs e)
        {
            if (SnapshotsListBox.SelectedItem is not SnapshotDisplayItem selectedSnapshot)
            {
                MessageBox.Show("请选择要恢复的快照！", "未选择", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 使用配置中的当前目标目录作为恢复目标
            var config = AppConfig.Load();
            var targetDir = config.CurrentTargetDirectory;

            // 如果没有配置目标目录，回退到快照的源目录
            if (string.IsNullOrEmpty(targetDir) || !Directory.Exists(targetDir))
            {
                targetDir = selectedSnapshot.SourcePath;
                if (string.IsNullOrEmpty(targetDir))
                {
                    MessageBox.Show("未配置目标目录，且快照的源目录信息缺失！\n请在设置中配置目标目录。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            SelectedSnapshot = selectedSnapshot;
            TargetDirectory = targetDir;
            Options.TargetDirectory = targetDir;

            // 应用配置中的自动备份设置
            Options.AutoBackup = config.AutoBackupBeforeRestore;

            if (OverwriteRadio.IsChecked == true)
                Options.ConflictResolution = ConflictResolution.Overwrite;
            else if (BackupRadio.IsChecked == true)
                Options.ConflictResolution = ConflictResolution.Backup;
            else if (SkipRadio.IsChecked == true)
                Options.ConflictResolution = ConflictResolution.Skip;

            string warningMessage = Options.ConflictResolution switch
            {
                ConflictResolution.Overwrite => "此操作将覆盖目标目录中的所有文件，确定继续吗？",
                ConflictResolution.Backup => "此操作将先备份现有目录，然后恢复快照，确定继续吗？",
                ConflictResolution.Skip => "此操作将只复制不存在的文件，确定继续吗？",
                _ => "确定要恢复此快照吗？"
            };

            var result = MessageBox.Show(warningMessage, "确认恢复", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                // 在关闭对话框前，恢复到原前台窗口（游戏窗口或其他应用）
                // 这样在执行扩展点时，前台窗口已经是用户原来的窗口了
                if (PreviousForegroundWindow != IntPtr.Zero)
                {
                    try
                    {
                        WindowHelper.RestoreForegroundWindow(PreviousForegroundWindow);
                    }
                    catch
                    {
                        // 静默处理错误，不影响恢复流程
                    }
                }

                DialogResult = true;
                Close();
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private async void RegisterGamepadNavigation()
        {
            if (_gamepadService == null) return;

            // 注册DPad上：向上选择
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_dpad_up", GamepadButtons.DPadUp, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (SnapshotsListBox.Items.Count == 0) return;
                    var currentIndex = SnapshotsListBox.SelectedIndex;
                    if (currentIndex > 0)
                    {
                        SnapshotsListBox.SelectedIndex = currentIndex - 1;
                        SnapshotsListBox.ScrollIntoView(SnapshotsListBox.SelectedItem);
                    }
                });
            });

            // 注册DPad下：向下选择
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_dpad_down", GamepadButtons.DPadDown, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (SnapshotsListBox.Items.Count == 0) return;
                    var currentIndex = SnapshotsListBox.SelectedIndex;
                    if (currentIndex < SnapshotsListBox.Items.Count - 1)
                    {
                        SnapshotsListBox.SelectedIndex = currentIndex + 1;
                        SnapshotsListBox.ScrollIntoView(SnapshotsListBox.SelectedItem);
                    }
                });
            });

            // 注册A按钮：确认恢复
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_confirm", GamepadButtons.A, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    RestoreButton_Click(this, new RoutedEventArgs());
                });
            });

            // 注册B按钮：取消
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_cancel", GamepadButtons.B, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    CancelButton_Click(this, new RoutedEventArgs());
                });
            });
        }

        private async void UnregisterGamepadNavigation()
        {
            if (_gamepadService == null) return;

            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_dpad_up");
            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_dpad_down");
            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_confirm");
            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_cancel");
        }

        private void UpdateGamepadStatus(bool enabled)
        {
            if (GamepadStatusIcon != null && GamepadStatusText != null)
            {
                if (enabled)
                {
                    GamepadStatusIcon.Visibility = Visibility.Visible;
                    GamepadStatusText.Text = "手柄导航: D-Pad上/下选择 | A键确认 | B键取消";
                }
                else
                {
                    GamepadStatusIcon.Visibility = Visibility.Collapsed;
                    GamepadStatusText.Text = "手柄未启用（可在配置文件中启用）";
                    GamepadStatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(150, 150, 150));
                }
            }
        }
    }
}