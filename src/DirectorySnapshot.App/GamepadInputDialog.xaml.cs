using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Infrastructure.Gamepads;
using MessageBox = System.Windows.MessageBox;

namespace DirectorySnapshot.App;

public partial class GamepadInputDialog : Window
{
    public string? GamepadButtonString { get; private set; }

    private readonly XInputGamepadService? _gamepadService;
    private GamepadButtons _pressedButtons = GamepadButtons.None;
    private CancellationTokenSource? _pollingCancellation;
    private bool _isGamepadConnected = false;

    public GamepadInputDialog(XInputGamepadService? gamepadService)
    {
        InitializeComponent();
        _gamepadService = gamepadService;

        Loaded += GamepadInputDialog_Loaded;
        Closing += GamepadInputDialog_Closing;
    }

    private async void GamepadInputDialog_Loaded(object sender, RoutedEventArgs e)
    {
        if (_gamepadService == null)
        {
            StatusText.Text = "手柄服务未启用";
            StatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 107, 107));
            return;
        }

        // 开始轮询手柄状态
        _pollingCancellation = new CancellationTokenSource();
        await StartGamepadPolling(_pollingCancellation.Token);
    }

    private void GamepadInputDialog_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // 停止轮询
        _pollingCancellation?.Cancel();
    }

    private async Task StartGamepadPolling(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                // 检查手柄连接状态
                var connected = CheckGamepadConnection();

                if (connected && !_isGamepadConnected)
                {
                    _isGamepadConnected = true;
                    Dispatcher.Invoke(() =>
                    {
                        StatusText.Text = "手柄已连接，请按下按钮";
                        StatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(46, 204, 113));
                    });
                }
                else if (!connected && _isGamepadConnected)
                {
                    _isGamepadConnected = false;
                    Dispatcher.Invoke(() =>
                    {
                        StatusText.Text = "手柄已断开连接";
                        StatusText.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(255, 107, 107));
                    });
                }

                if (connected)
                {
                    // 获取当前按下的按钮
                    var currentButtons = GetPressedButtons();

                    // 如果有按钮按下且与上次不同
                    if (currentButtons != GamepadButtons.None && currentButtons != _pressedButtons)
                    {
                        _pressedButtons = currentButtons;
                        Dispatcher.Invoke(() => UpdateDisplay());
                    }
                }

                await Task.Delay(50, cancellationToken); // 20Hz 轮询
            }
            catch (TaskCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                // 忽略轮询错误
            }
        }
    }

    private bool CheckGamepadConnection()
    {
        if (_gamepadService == null) return false;
        return _gamepadService.IsAnyGamepadConnected();
    }

    private GamepadButtons GetPressedButtons()
    {
        if (_gamepadService == null) return GamepadButtons.None;
        return _gamepadService.GetCurrentlyPressedButtons();
    }

    private void UpdateDisplay()
    {
        if (_pressedButtons == GamepadButtons.None)
        {
            ButtonDisplay.Text = "等待输入...";
            OKButton.IsEnabled = false;
            return;
        }

        // 将按钮枚举转换为字符串列表
        var buttonNames = GetButtonNames(_pressedButtons);

        if (buttonNames.Count == 0)
        {
            ButtonDisplay.Text = "等待输入...";
            OKButton.IsEnabled = false;
            return;
        }

        ButtonDisplay.Text = string.Join("+", buttonNames);
        OKButton.IsEnabled = true;
    }

    private List<string> GetButtonNames(GamepadButtons buttons)
    {
        var names = new List<string>();

        // 肩部按钮优先
        if ((buttons & GamepadButtons.LeftShoulder) != 0) names.Add("LB");
        if ((buttons & GamepadButtons.RightShoulder) != 0) names.Add("RB");
        if ((buttons & GamepadButtons.LeftTrigger) != 0) names.Add("LT");
        if ((buttons & GamepadButtons.RightTrigger) != 0) names.Add("RT");

        // 面部按钮
        if ((buttons & GamepadButtons.A) != 0) names.Add("A");
        if ((buttons & GamepadButtons.B) != 0) names.Add("B");
        if ((buttons & GamepadButtons.X) != 0) names.Add("X");
        if ((buttons & GamepadButtons.Y) != 0) names.Add("Y");

        // 方向键
        if ((buttons & GamepadButtons.DPadUp) != 0) names.Add("DPadUp");
        if ((buttons & GamepadButtons.DPadDown) != 0) names.Add("DPadDown");
        if ((buttons & GamepadButtons.DPadLeft) != 0) names.Add("DPadLeft");
        if ((buttons & GamepadButtons.DPadRight) != 0) names.Add("DPadRight");

        // 其他按钮
        if ((buttons & GamepadButtons.Start) != 0) names.Add("Start");
        if ((buttons & GamepadButtons.Back) != 0) names.Add("Back");
        if ((buttons & GamepadButtons.LeftThumb) != 0) names.Add("L3");
        if ((buttons & GamepadButtons.RightThumb) != 0) names.Add("R3");

        return names;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        _pressedButtons = GamepadButtons.None;
        UpdateDisplay();
    }

    private void OKButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pressedButtons == GamepadButtons.None)
        {
            MessageBox.Show("请先按下手柄按钮", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // 生成按钮字符串
        var buttonNames = GetButtonNames(_pressedButtons);
        GamepadButtonString = string.Join("+", buttonNames);

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
