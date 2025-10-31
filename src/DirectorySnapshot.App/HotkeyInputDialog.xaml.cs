using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using DirectorySnapshot.App.Services;

namespace DirectorySnapshot.App;

public partial class HotkeyInputDialog : Window
{
    public string? HotkeyString { get; private set; }

    private ModifierKeys _modifiers = ModifierKeys.None;
    private Key _key = Key.None;
    private GlobalHotkeyService? _hotkeyService;

    public HotkeyInputDialog(GlobalHotkeyService? hotkeyService = null)
    {
        InitializeComponent();
        _hotkeyService = hotkeyService;

        // 禁用全局快捷键
        _hotkeyService?.DisableAllHotkeys();

        // 窗口关闭时重新启用快捷键
        Closed += (s, e) => _hotkeyService?.EnableAllHotkeys();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        // 获取按下的修饰键
        _modifiers = Keyboard.Modifiers;

        // 获取实际按键（排除修饰键本身）
        var key = e.Key;
        if (key == Key.System)
        {
            key = e.SystemKey;
        }

        // 忽略单独的修饰键
        if (key == Key.LeftCtrl || key == Key.RightCtrl ||
            key == Key.LeftAlt || key == Key.RightAlt ||
            key == Key.LeftShift || key == Key.RightShift ||
            key == Key.LWin || key == Key.RWin)
        {
            return;
        }

        _key = key;

        // 更新显示
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (_key == Key.None)
        {
            HotkeyDisplay.Text = "等待输入...";
            OKButton.IsEnabled = false;
            return;
        }

        var parts = new List<string>();

        if ((_modifiers & ModifierKeys.Control) != 0)
            parts.Add("Ctrl");
        if ((_modifiers & ModifierKeys.Alt) != 0)
            parts.Add("Alt");
        if ((_modifiers & ModifierKeys.Shift) != 0)
            parts.Add("Shift");
        if ((_modifiers & ModifierKeys.Windows) != 0)
            parts.Add("Win");

        parts.Add(_key.ToString());

        HotkeyDisplay.Text = string.Join("+", parts);
        OKButton.IsEnabled = true;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _modifiers = ModifierKeys.None;
        _key = Key.None;
        UpdateDisplay();
    }

    private void OKButton_Click(object sender, RoutedEventArgs e)
    {
        if (_key == Key.None)
        {
            System.Windows.MessageBox.Show("请先设置快捷键", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // 生成快捷键字符串
        var parts = new List<string>();

        if ((_modifiers & ModifierKeys.Control) != 0)
            parts.Add("Ctrl");
        if ((_modifiers & ModifierKeys.Alt) != 0)
            parts.Add("Alt");
        if ((_modifiers & ModifierKeys.Shift) != 0)
            parts.Add("Shift");
        if ((_modifiers & ModifierKeys.Windows) != 0)
            parts.Add("Win");

        parts.Add(_key.ToString());

        HotkeyString = string.Join("+", parts);
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}