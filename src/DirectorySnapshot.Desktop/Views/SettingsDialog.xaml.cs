using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DirectorySnapshot.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Desktop.Views;

/// <summary>
/// 设置对话框交互逻辑
/// </summary>
public partial class SettingsDialog : Window
{
    private readonly ILogger<SettingsDialog> _logger;
    private readonly SettingsViewModel _viewModel;

    /// <summary>
    /// 初始化设置对话框
    /// </summary>
    public SettingsDialog()
    {
        InitializeComponent();

        // 从依赖注入容器获取服务
        var serviceProvider = ((App)Application.Current).ServiceProvider;
        _logger = serviceProvider.GetRequiredService<ILogger<SettingsDialog>>();
        _viewModel = serviceProvider.GetRequiredService<SettingsViewModel>();

        DataContext = _viewModel;

        // 订阅视图模型事件
        _viewModel.DialogCloseRequested += OnDialogCloseRequested;
        _viewModel.HotkeyCapture += OnHotkeyCapture;

        // 设置窗口属性
        Owner = Application.Current.MainWindow;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        _logger.LogInformation("设置对话框已初始化");
    }

    /// <summary>
    /// 窗口加载完成事件
    /// </summary>
    private async void SettingsDialog_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await _viewModel.InitializeAsync();
            _logger.LogInformation("设置数据加载完成");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载设置数据时发生错误");
            MessageBox.Show("加载设置数据时发生错误：" + ex.Message, "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 窗口关闭事件
    /// </summary>
    private async void SettingsDialog_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        try
        {
            // 检查是否有未保存的更改
            if (_viewModel.HasUnsavedChanges)
            {
                var result = MessageBox.Show(
                    "您有未保存的更改，是否要保存？",
                    "未保存的更改",
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Question);

                switch (result)
                {
                    case MessageBoxResult.Yes:
                        e.Cancel = true;
                        await _viewModel.SaveSettingsAsync();
                        break;
                    case MessageBoxResult.Cancel:
                        e.Cancel = true;
                        return;
                    case MessageBoxResult.No:
                        break;
                }
            }

            // 清理资源
            _viewModel.DialogCloseRequested -= OnDialogCloseRequested;
            _viewModel.HotkeyCapture -= OnHotkeyCapture;

            _logger.LogInformation("设置对话框已关闭");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "关闭设置对话框时发生错误");
        }
    }

    /// <summary>
    /// 处理视图模型的关闭请求
    /// </summary>
    private void OnDialogCloseRequested(object? sender, bool? dialogResult)
    {
        DialogResult = dialogResult;
        Close();
    }

    /// <summary>
    /// 处理热键捕获事件
    /// </summary>
    private void OnHotkeyCapture(object? sender, string hotkeyType)
    {
        var captureWindow = new HotkeyCaptureWindow(hotkeyType);
        captureWindow.Owner = this;
        var result = captureWindow.ShowDialog();

        if (result == true && !string.IsNullOrEmpty(captureWindow.CapturedHotkey))
        {
            _viewModel.SetHotkey(hotkeyType, captureWindow.CapturedHotkey);
        }
    }

    /// <summary>
    /// 搜索框文本变化事件
    /// </summary>
    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // 实时搜索功能在视图模型中处理
    }

    /// <summary>
    /// 标签页选择变化事件
    /// </summary>
    private void SettingsTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source == SettingsTabControl && e.AddedItems.Count > 0)
        {
            var selectedTab = e.AddedItems[0] as TabItem;
            _logger.LogDebug("切换到设置页面: {TabHeader}", selectedTab?.Header);
        }
    }

    /// <summary>
    /// 键盘快捷键处理
    /// </summary>
    private void SettingsDialog_KeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+F 聚焦搜索框
        if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            SearchTextBox.Focus();
            SearchTextBox.SelectAll();
            e.Handled = true;
        }
        // Escape 清除搜索
        else if (e.Key == Key.Escape && SearchTextBox.IsFocused)
        {
            SearchTextBox.Clear();
            e.Handled = true;
        }
        // Enter 应用设置
        else if (e.Key == Key.Enter && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            if (_viewModel.ApplyCommand.CanExecute(null))
            {
                _viewModel.ApplyCommand.Execute(null);
            }
            e.Handled = true;
        }
    }

    /// <summary>
    /// 窗口状态变化事件
    /// </summary>
    private void SettingsDialog_StateChanged(object sender, EventArgs e)
    {
        // 确保对话框不会最小化
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }
    }

    /// <summary>
    /// 拖放文件处理
    /// </summary>
    private void SettingsDialog_Drop(object sender, DragEventArgs e)
    {
        try
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0)
                {
                    var file = files[0];
                    if (Path.GetExtension(file).Equals(".json", StringComparison.OrdinalIgnoreCase))
                    {
                        _viewModel.ImportSettingsFromFile(file);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "拖放文件处理失败");
            MessageBox.Show("导入设置文件失败：" + ex.Message, "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// 拖拽悬停事件
    /// </summary>
    private void SettingsDialog_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length > 0 && Path.GetExtension(files[0]).Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }

        e.Handled = true;
    }
}

/// <summary>
/// 热键捕获窗口
/// </summary>
public partial class HotkeyCaptureWindow : Window
{
    private readonly string _hotkeyType;
    private readonly List<Key> _pressedKeys = new();
    private readonly ILogger<HotkeyCaptureWindow> _logger;

    /// <summary>
    /// 捕获到的热键字符串
    /// </summary>
    public string? CapturedHotkey { get; private set; }

    /// <summary>
    /// 初始化热键捕获窗口
    /// </summary>
    public HotkeyCaptureWindow(string hotkeyType)
    {
        _hotkeyType = hotkeyType;
        _logger = ((App)Application.Current).ServiceProvider.GetRequiredService<ILogger<HotkeyCaptureWindow>>();

        Title = $"设置{hotkeyType}热键";

        // 设置窗口属性
        WindowStyle = WindowStyle.ToolWindow;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Width = 300;
        Height = 150;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        CreateContent();
    }

    /// <summary>
    /// 创建窗口内容
    /// </summary>
    private void CreateContent()
    {
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 提示文本
        var textBlock = new TextBlock
        {
            Text = $"请按下{_hotkeyType}热键组合\n\n支持 Ctrl、Alt、Shift 和功能键的组合\n按 Escape 取消",
            TextAlignment = TextAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(20),
            TextWrapping = TextWrapping.Wrap
        };
        Grid.SetRow(textBlock, 0);
        grid.Children.Add(textBlock);

        // 按钮面板
        var buttonPanel = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center,
            Margin = new Thickness(0, 0, 0, 15)
        };

        var cancelButton = new Button
        {
            Content = "取消",
            Margin = new Thickness(5),
            Padding = new Thickness(20, 5, 20, 5),
            IsCancel = true
        };
        cancelButton.Click += (s, e) => { DialogResult = false; Close(); };

        buttonPanel.Children.Add(cancelButton);
        Grid.SetRow(buttonPanel, 1);
        grid.Children.Add(buttonPanel);

        Content = grid;
    }

    /// <summary>
    /// 键盘按下事件
    /// </summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Escape 取消
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
            return;
        }

        // 记录按下的键
        if (!_pressedKeys.Contains(e.Key))
        {
            _pressedKeys.Add(e.Key);
        }

        // 检查是否是完整的热键组合
        if (IsValidHotkeyCombo())
        {
            CapturedHotkey = GetHotkeyString();
            _logger.LogInformation("捕获到热键: {Hotkey}", CapturedHotkey);
            DialogResult = true;
            Close();
        }

        e.Handled = true;
    }

    /// <summary>
    /// 键盘松开事件
    /// </summary>
    protected override void OnKeyUp(KeyEventArgs e)
    {
        _pressedKeys.Remove(e.Key);
        e.Handled = true;
    }

    /// <summary>
    /// 检查是否是有效的热键组合
    /// </summary>
    private bool IsValidHotkeyCombo()
    {
        // 必须包含至少一个修饰键和一个主键
        bool hasModifier = _pressedKeys.Any(k => k == Key.LeftCtrl || k == Key.RightCtrl ||
                                                 k == Key.LeftAlt || k == Key.RightAlt ||
                                                 k == Key.LeftShift || k == Key.RightShift);

        bool hasMainKey = _pressedKeys.Any(k => k != Key.LeftCtrl && k != Key.RightCtrl &&
                                               k != Key.LeftAlt && k != Key.RightAlt &&
                                               k != Key.LeftShift && k != Key.RightShift &&
                                               k != Key.LWin && k != Key.RWin);

        return hasModifier && hasMainKey;
    }

    /// <summary>
    /// 获取热键字符串表示
    /// </summary>
    private string GetHotkeyString()
    {
        var parts = new List<string>();

        if (_pressedKeys.Any(k => k == Key.LeftCtrl || k == Key.RightCtrl))
            parts.Add("Ctrl");
        if (_pressedKeys.Any(k => k == Key.LeftAlt || k == Key.RightAlt))
            parts.Add("Alt");
        if (_pressedKeys.Any(k => k == Key.LeftShift || k == Key.RightShift))
            parts.Add("Shift");

        // 添加主键
        var mainKey = _pressedKeys.FirstOrDefault(k => k != Key.LeftCtrl && k != Key.RightCtrl &&
                                                      k != Key.LeftAlt && k != Key.RightAlt &&
                                                      k != Key.LeftShift && k != Key.RightShift &&
                                                      k != Key.LWin && k != Key.RWin);

        if (mainKey != Key.None)
        {
            parts.Add(GetKeyDisplayName(mainKey));
        }

        return string.Join("+", parts);
    }

    /// <summary>
    /// 获取键的显示名称
    /// </summary>
    private static string GetKeyDisplayName(Key key)
    {
        return key switch
        {
            Key.Space => "Space",
            Key.Tab => "Tab",
            Key.Enter => "Enter",
            Key.Back => "Backspace",
            Key.Delete => "Delete",
            Key.Insert => "Insert",
            Key.Home => "Home",
            Key.End => "End",
            Key.PageUp => "PageUp",
            Key.PageDown => "PageDown",
            Key.Up => "↑",
            Key.Down => "↓",
            Key.Left => "←",
            Key.Right => "→",
            >= Key.F1 and <= Key.F24 => key.ToString(),
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            >= Key.A and <= Key.Z => ((char)('A' + (key - Key.A))).ToString(),
            _ => key.ToString()
        };
    }
}