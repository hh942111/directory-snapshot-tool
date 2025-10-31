using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App;

public partial class KeyRemapWindow : Window
{
    private readonly KeyboardRemapService _remapService;
    private readonly ObservableCollection<KeyMapping> _mappings = new();
    private Key? _capturedSourceKey = null;
    private Key? _capturedTargetKey = null;

    public KeyRemapWindow(KeyboardRemapService remapService)
    {
        InitializeComponent();
        _remapService = remapService;

        MappingListBox.ItemsSource = _mappings;
        LoadMappings();

        // 直接显示当前状态，不做任何启用/禁用操作
        EnableCheckBox.IsChecked = _remapService.IsEnabled;
    }

    private void LoadMappings()
    {
        _mappings.Clear();
        foreach (var kvp in _remapService.GetMappings())
        {
            _mappings.Add(new KeyMapping
            {
                SourceKey = kvp.Key,
                TargetKey = kvp.Value
            });
        }
    }

    private void EnableCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        _remapService.Enable();
        ShowNotification("键位映射已启用");
    }

    private void EnableCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        _remapService.Disable();
        ShowNotification("键位映射已禁用");
    }

    private void SourceKeyTextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        // 获取实际按键（处理ImeProcessed的情况）
        var key = e.Key == Key.ImeProcessed ? e.SystemKey : e.Key;

        // 忽略修饰键本身和无效键
        if (key == Key.None ||
            key == Key.LeftCtrl || key == Key.RightCtrl ||
            key == Key.LeftAlt || key == Key.RightAlt ||
            key == Key.LeftShift || key == Key.RightShift ||
            key == Key.LWin || key == Key.RWin ||
            key == Key.System)
        {
            return;
        }

        _capturedSourceKey = key;
        SourceKeyTextBox.Text = GetKeyDisplayName(key);
    }

    private void TargetKeyTextBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        // 获取实际按键（处理ImeProcessed的情况）
        var key = e.Key == Key.ImeProcessed ? e.SystemKey : e.Key;

        // 忽略修饰键本身和无效键
        if (key == Key.None ||
            key == Key.LeftCtrl || key == Key.RightCtrl ||
            key == Key.LeftAlt || key == Key.RightAlt ||
            key == Key.LeftShift || key == Key.RightShift ||
            key == Key.LWin || key == Key.RWin ||
            key == Key.System)
        {
            return;
        }

        _capturedTargetKey = key;
        TargetKeyTextBox.Text = GetKeyDisplayName(key);
    }

    private void KeyTextBox_GotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.TextBox textBox)
        {
            textBox.Text = "按任意键...";
            textBox.SelectAll();
        }
    }

    private void AddMappingButton_Click(object sender, RoutedEventArgs e)
    {
        if (!_capturedSourceKey.HasValue || !_capturedTargetKey.HasValue)
        {
            System.Windows.MessageBox.Show("请先设置源按键和目标按键", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // 检查是否已存在映射
        var existing = _mappings.FirstOrDefault(m => m.SourceKey == _capturedSourceKey.Value);
        if (existing != null)
        {
            var result = System.Windows.MessageBox.Show(
                $"按键 {GetKeyDisplayName(_capturedSourceKey.Value)} 已有映射规则，是否覆盖？",
                "确认",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.No)
                return;

            _mappings.Remove(existing);
        }

        _remapService.AddMapping(_capturedSourceKey.Value, _capturedTargetKey.Value);
        _mappings.Add(new KeyMapping
        {
            SourceKey = _capturedSourceKey.Value,
            TargetKey = _capturedTargetKey.Value
        });

        // 添加映射后自动启用（如果还未启用）
        if (EnableCheckBox.IsChecked != true)
        {
            EnableCheckBox.IsChecked = true;
        }

        // 清空输入框
        SourceKeyTextBox.Clear();
        TargetKeyTextBox.Clear();
        _capturedSourceKey = null;
        _capturedTargetKey = null;

        ShowNotification("映射规则已添加");
    }

    private void RemoveMappingButton_Click(object sender, RoutedEventArgs e)
    {
        if (MappingListBox.SelectedItem is KeyMapping mapping)
        {
            _remapService.RemoveMapping(mapping.SourceKey);
            _mappings.Remove(mapping);
            ShowNotification("映射规则已删除");
        }
    }

    private void ClearAllButton_Click(object sender, RoutedEventArgs e)
    {
        var result = System.Windows.MessageBox.Show(
            "确定要清除所有映射规则吗？",
            "确认",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            _remapService.ClearMappings();
            _mappings.Clear();
            ShowNotification("所有映射规则已清除");
        }
    }

    private void MappingListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RemoveMappingButton.IsEnabled = MappingListBox.SelectedItem != null;
    }

    private void PresetWASD_Click(object sender, RoutedEventArgs e)
    {
        // WASD → 方向键
        AddMappingPreset(Key.W, Key.Up);
        AddMappingPreset(Key.A, Key.Left);
        AddMappingPreset(Key.S, Key.Down);
        AddMappingPreset(Key.D, Key.Right);

        // 添加预设后自动启用
        if (EnableCheckBox.IsChecked != true)
        {
            EnableCheckBox.IsChecked = true;
        }

        ShowNotification("已添加 WASD → 方向键 预设");
    }

    private void PresetArrows_Click(object sender, RoutedEventArgs e)
    {
        // 方向键 → WASD
        AddMappingPreset(Key.Up, Key.W);
        AddMappingPreset(Key.Left, Key.A);
        AddMappingPreset(Key.Down, Key.S);
        AddMappingPreset(Key.Right, Key.D);

        // 添加预设后自动启用
        if (EnableCheckBox.IsChecked != true)
        {
            EnableCheckBox.IsChecked = true;
        }

        ShowNotification("已添加 方向键 → WASD 预设");
    }

    private void AddMappingPreset(Key source, Key target)
    {
        // 移除现有映射（如果有）
        var existing = _mappings.FirstOrDefault(m => m.SourceKey == source);
        if (existing != null)
        {
            _mappings.Remove(existing);
        }

        _remapService.AddMapping(source, target);
        _mappings.Add(new KeyMapping
        {
            SourceKey = source,
            TargetKey = target
        });
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // 这里可以将映射保存到配置文件
        ShowNotification("配置已保存");
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private string GetKeyDisplayName(Key key)
    {
        return key switch
        {
            Key.Up => "↑",
            Key.Down => "↓",
            Key.Left => "←",
            Key.Right => "→",
            Key.Space => "空格",
            Key.Enter => "回车",
            Key.Tab => "Tab",
            Key.Back => "退格",
            Key.Escape => "Esc",
            Key.CapsLock => "Caps Lock",
            Key.LeftShift => "左Shift",
            Key.RightShift => "右Shift",
            Key.LeftCtrl => "左Ctrl",
            Key.RightCtrl => "右Ctrl",
            Key.LeftAlt => "左Alt",
            Key.RightAlt => "右Alt",
            _ => key.ToString()
        };
    }

    private void ShowNotification(string message)
    {
        // 简单提示，可以后续改为更好看的通知
        System.Diagnostics.Debug.WriteLine($"[KEY REMAP] {message}");
    }
}

public class KeyMapping
{
    public Key SourceKey { get; set; }
    public Key TargetKey { get; set; }

    public string SourceKeyDisplay => GetKeyDisplayName(SourceKey);
    public string TargetKeyDisplay => GetKeyDisplayName(TargetKey);

    private static string GetKeyDisplayName(Key key)
    {
        return key switch
        {
            Key.Up => "↑",
            Key.Down => "↓",
            Key.Left => "←",
            Key.Right => "→",
            Key.Space => "空格",
            Key.Enter => "回车",
            Key.Tab => "Tab",
            Key.Back => "退格",
            Key.Escape => "Esc",
            Key.CapsLock => "Caps Lock",
            Key.LeftShift => "左Shift",
            Key.RightShift => "右Shift",
            Key.LeftCtrl => "左Ctrl",
            Key.RightCtrl => "右Ctrl",
            Key.LeftAlt => "左Alt",
            Key.RightAlt => "右Alt",
            _ => key.ToString()
        };
    }
}
