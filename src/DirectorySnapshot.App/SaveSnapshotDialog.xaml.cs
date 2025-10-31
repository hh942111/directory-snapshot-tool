using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using DirectorySnapshot.App.Helpers;
using DirectorySnapshot.App.Services;
using DirectorySnapshot.Infrastructure.Gamepads;
using DirectorySnapshot.Core.Interfaces;
using MessageBox = System.Windows.MessageBox;

namespace DirectorySnapshot.App
{
    public partial class SaveSnapshotDialog : Window
    {
        public bool SaveDialogResult { get; private set; }
        public string SnapshotTitle { get; private set; } = "";
        public string SnapshotDescription { get; private set; } = "";
        public string? OverwriteSnapshotName { get; private set; }

        private readonly string _sourceDirectory;
        private readonly string _screenshotPath;
        private readonly IntPtr _previousForegroundWindow;
        private readonly MainWindow _mainWindow;
        private DialogProgressReporter? _progressReporter;
        private bool _isSaving = false;
        private readonly XInputGamepadService? _gamepadService;

        public SaveSnapshotDialog(MainWindow mainWindow, string sourceDirectory, string screenshotPath, IntPtr previousForegroundWindow, XInputGamepadService? gamepadService = null)
        {
            Services.DiagnosticLogger.Log($"构造函数开始 - PrevWindow: 0x{previousForegroundWindow:X}, Screenshot: {Path.GetFileName(screenshotPath)}");

            InitializeComponent();
            _mainWindow = mainWindow;
            _sourceDirectory = sourceDirectory;
            _screenshotPath = screenshotPath;
            _previousForegroundWindow = previousForegroundWindow;
            _gamepadService = gamepadService;

            InitializeDialog();

            // 强制激活窗口以确保显示在最前端（包括游戏之上）并获得焦点
            // 修复：只在 Loaded 事件中激活一次，避免多次激活导致焦点竞态
            Loaded += SaveSnapshotDialog_Loaded;
            Activated += SaveSnapshotDialog_Activated;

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

            Services.DiagnosticLogger.Log("构造函数完成");
        }

        private void SaveSnapshotDialog_Loaded(object sender, RoutedEventArgs e)
        {
            Services.DiagnosticLogger.Log("窗口 Loaded 事件");
            WindowHelper.ForceActivateWindow(this);
            TitleTextBox.Focus();
        }

        private void SaveSnapshotDialog_Activated(object sender, EventArgs e)
        {
            Services.DiagnosticLogger.Log($"窗口 Activated 事件 - IsSaving: {_isSaving}");

            // 首次激活时强制设置焦点
            // 修复：如果正在保存，不要尝试设置焦点，避免与窗口切换冲突
            if (!_isSaving)
            {
                TitleTextBox.Focus();
            }
        }

        private void InitializeDialog()
        {
            // 设置源目录显示
            SourceDirectoryText.Text = _sourceDirectory;

            // 加载截图缩略图
            LoadScreenshotThumbnail();

            // 加载现有快照列表
            LoadExistingSnapshots();

            // 设置默认标题
            TitleTextBox.Text = $"快照_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
            TitleTextBox.SelectAll();
            TitleTextBox.Focus();

            // 绑定事件
            ExistingSnapshotsListBox.SelectionChanged += ExistingSnapshotsListBox_SelectionChanged;
        }

        private void LoadScreenshotThumbnail()
        {
            try
            {
                if (File.Exists(_screenshotPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(_screenshotPath);
                    bitmap.DecodePixelWidth = 420;
                    bitmap.EndInit();
                    ScreenshotThumbnail.Source = bitmap;
                }
            }
            catch
            {
                // 加载失败则不显示
            }
        }

        private async void LoadExistingSnapshots()
        {
            try
            {
                // 使用缓存服务加载快照（如果主窗口已加载则直接使用缓存）
                var cacheService = SnapshotCacheService.Instance;
                await cacheService.LoadSnapshotsAsync(forceRefresh: false);

                // 从缓存获取快照列表
                var snapshots = cacheService.CachedSnapshots.ToList();

                // 获取当前优先快照并标记
                var config = AppConfig.Load();
                var prioritySnapshotName = config.CurrentPrioritySnapshot;

                foreach (var snapshot in snapshots)
                {
                    snapshot.IsPrioritySnapshot = !string.IsNullOrEmpty(prioritySnapshotName) &&
                                                  snapshot.SnapshotName == prioritySnapshotName;
                }

                // 优先快照排序：优先快照在前，其他按时间降序
                var sortedSnapshots = snapshots
                    .OrderByDescending(s => s.IsPrioritySnapshot)
                    .ThenByDescending(s => s.CreationTime)
                    .ToList();

                ExistingSnapshotsListBox.ItemsSource = sortedSnapshots;
            }
            catch
            {
                // 加载失败时显示空列表
                ExistingSnapshotsListBox.ItemsSource = null;
            }
        }

        private void ExistingSnapshotsListBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (ExistingSnapshotsListBox.SelectedItem is SnapshotDisplayItem selectedSnapshot)
            {
                TitleTextBox.Text = selectedSnapshot.Title;
                DescriptionTextBox.Text = selectedSnapshot.Description;
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            Services.DiagnosticLogger.Log($"SaveButton_Click - IsSaving: {_isSaving}");

            if (_isSaving)
            {
                Services.DiagnosticLogger.Log("已在保存中，忽略点击");
                return;
            }

            var title = TitleTextBox.Text.Trim();
            if (string.IsNullOrEmpty(title))
            {
                Services.DiagnosticLogger.Log("标题为空，显示警告");
                MessageBox.Show("请输入快照标题！", "输入错误", MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleTextBox.Focus();
                return;
            }

            SnapshotTitle = title;
            SnapshotDescription = DescriptionTextBox.Text.Trim();

            if (ExistingSnapshotsListBox.SelectedItem is SnapshotDisplayItem selectedSnapshot)
            {
                Services.DiagnosticLogger.Log($"选择了覆盖快照: {selectedSnapshot.SnapshotName}");

                var result = MessageBox.Show(
                    $"确定要覆盖快照 \"{selectedSnapshot.Title}\" 吗？\n\n原快照将被永久删除。",
                    "确认覆盖",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    OverwriteSnapshotName = selectedSnapshot.SnapshotName;
                    Services.DiagnosticLogger.Log("用户确认覆盖");
                }
                else
                {
                    Services.DiagnosticLogger.Log("用户取消覆盖");
                    return;
                }
            }

            await StartSaveWithProgress();
        }

        private async Task StartSaveWithProgress()
        {
            Services.DiagnosticLogger.Log("开始保存流程");
            Services.DiagnosticLogger.LogWindowState("保存前", new WindowInteropHelper(this).Handle);

            _isSaving = true;
            ShowProgress(true);

            SaveButton.IsEnabled = false;
            CancelButton.Content = "取消操作";

            // 修复：在恢复游戏窗口前，先移除 Activated 事件，防止焦点竞态
            Services.DiagnosticLogger.Log("移除 Activated 事件以防止焦点竞态");
            Activated -= SaveSnapshotDialog_Activated;

            // 立即恢复原先的前台窗口（比如游戏窗口）
            // 这样扩展点脚本可以在正确的窗口中执行操作
            if (_previousForegroundWindow != IntPtr.Zero)
            {
                Services.DiagnosticLogger.Log($"恢复前台窗口: 0x{_previousForegroundWindow:X}");
                WindowHelper.RestoreForegroundWindow(_previousForegroundWindow);

                // 修复：增加延迟时间，确保窗口切换完成
                Services.DiagnosticLogger.Log("等待窗口切换完成 (200ms)");
                await Task.Delay(200);

                Services.DiagnosticLogger.LogWindowState("恢复后", _previousForegroundWindow);
            }

            _progressReporter = new DialogProgressReporter();
            _progressReporter.ProgressChanged += OnProgressChanged;

            try
            {
                Services.DiagnosticLogger.Log("调用 SaveSnapshotWithProgress");

                // 修复：使用传入的 MainWindow 引用，而不是 Owner
                // 因为窗口隐藏到托盘时 Owner 可能为 null
                await _mainWindow.SaveSnapshotWithProgress(_sourceDirectory, SnapshotTitle, SnapshotDescription,
                    OverwriteSnapshotName, _screenshotPath, _progressReporter);

                SaveDialogResult = true;

                Services.DiagnosticLogger.Log("保存操作完成，准备关闭对话框");

                // 不再显示 MessageBox，因为 SaveSnapshotWithProgress 会显示自定义的 NotificationWindow
                // 这样避免弹窗过多，用户体验更好

                DialogResult = true;

                Services.DiagnosticLogger.Log("设置 DialogResult = true");

                Close();

                Services.DiagnosticLogger.Log("调用 Close()");
            }
            catch (Exception ex)
            {
                Services.DiagnosticLogger.Log($"保存失败: {ex.Message}");
                MessageBox.Show($"保存失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                ShowProgress(false);
                SaveButton.IsEnabled = true;
                CancelButton.Content = "取消";
                _isSaving = false;

                // 恢复 Activated 事件
                Activated += SaveSnapshotDialog_Activated;
            }
        }

        private void OnProgressChanged(object? sender, ProgressEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                UpdateProgressUI(e.Percentage, e.Status, e.Detail, e.EstimatedTimeRemaining);
            });
        }

        private void ShowProgress(bool show)
        {
            ProgressPanel.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (!show)
            {
                MainProgressBar.Value = 0;
                ProgressStatusText.Text = "准备开始...";
                ProgressDetailText.Text = "";
                ProgressPercentageText.Text = "0%";
                ProgressTimeText.Text = "预计剩余: --:--";
            }
        }

        private void UpdateProgressUI(int percentage, string status, string detail, TimeSpan? estimatedTime)
        {
            MainProgressBar.Value = percentage;
            ProgressPercentageText.Text = $"{percentage}%";

            if (!string.IsNullOrEmpty(status))
                ProgressStatusText.Text = status;

            if (!string.IsNullOrEmpty(detail))
                ProgressDetailText.Text = detail;

            if (estimatedTime.HasValue && estimatedTime.Value.TotalSeconds > 0)
            {
                var time = estimatedTime.Value;
                ProgressTimeText.Text = $"预计剩余: {time.Minutes:D2}:{time.Seconds:D2}";
            }
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isSaving)
            {
                _progressReporter?.RequestCancellation();
                return;
            }

            SaveDialogResult = false;
            DialogResult = false;
            Close();
        }

        private async void RegisterGamepadNavigation()
        {
            if (_gamepadService == null) return;

            // 注册DPad上：向上选择快照
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_save_dpad_up", GamepadButtons.DPadUp, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (ExistingSnapshotsListBox.Items.Count == 0) return;
                    var currentIndex = ExistingSnapshotsListBox.SelectedIndex;
                    if (currentIndex > 0)
                    {
                        ExistingSnapshotsListBox.SelectedIndex = currentIndex - 1;
                        ExistingSnapshotsListBox.ScrollIntoView(ExistingSnapshotsListBox.SelectedItem);
                    }
                    else if (currentIndex == -1 && ExistingSnapshotsListBox.Items.Count > 0)
                    {
                        // 如果没有选中，选中最后一个
                        ExistingSnapshotsListBox.SelectedIndex = ExistingSnapshotsListBox.Items.Count - 1;
                        ExistingSnapshotsListBox.ScrollIntoView(ExistingSnapshotsListBox.SelectedItem);
                    }
                });
            });

            // 注册DPad下：向下选择快照
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_save_dpad_down", GamepadButtons.DPadDown, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (ExistingSnapshotsListBox.Items.Count == 0) return;
                    var currentIndex = ExistingSnapshotsListBox.SelectedIndex;
                    if (currentIndex == -1)
                    {
                        // 如果没有选中，选中第一个
                        ExistingSnapshotsListBox.SelectedIndex = 0;
                        ExistingSnapshotsListBox.ScrollIntoView(ExistingSnapshotsListBox.SelectedItem);
                    }
                    else if (currentIndex < ExistingSnapshotsListBox.Items.Count - 1)
                    {
                        ExistingSnapshotsListBox.SelectedIndex = currentIndex + 1;
                        ExistingSnapshotsListBox.ScrollIntoView(ExistingSnapshotsListBox.SelectedItem);
                    }
                });
            });

            // 注册A按钮：保存
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_save_confirm", GamepadButtons.A, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    if (!_isSaving)
                    {
                        SaveButton_Click(this, new RoutedEventArgs());
                    }
                });
            });

            // 注册B按钮：取消
            await _gamepadService.RegisterGamepadHotkeyAsync("dialog_save_cancel", GamepadButtons.B, () =>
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

            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_save_dpad_up");
            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_save_dpad_down");
            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_save_confirm");
            await _gamepadService.UnregisterGamepadHotkeyAsync("dialog_save_cancel");
        }

        private void UpdateGamepadStatus(bool enabled)
        {
            if (GamepadStatusIcon != null && GamepadStatusText != null)
            {
                if (enabled)
                {
                    GamepadStatusIcon.Visibility = Visibility.Visible;
                    GamepadStatusText.Text = "手柄导航: D-Pad上/下选择快照 | A键保存 | B键取消";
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