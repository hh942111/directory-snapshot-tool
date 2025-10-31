# 游戏手柄快捷键集成指南

本指南说明如何在应用中集成XInput游戏手柄快捷键支持。

## 概述

手柄快捷键系统基于XInput API，支持Xbox控制器和兼容设备。主要组件包括：

- `IGamepadService` - 手柄快捷键服务接口
- `XInputGamepadService` - XInput实现
- `GamepadButtons` - 按钮标志枚举
- 配置扩展 - ConfigurationSettings中的手柄设置

## 支持的按钮

### 面部按钮
- A, B, X, Y

### 肩部和扳机
- LB (Left Shoulder / L1)
- RB (Right Shoulder / R1)
- LT (Left Trigger / L2) - 数字化阈值 50%
- RT (Right Trigger / R2) - 数字化阈值 50%

### 方向键
- DPadUp, DPadDown, DPadLeft, DPadRight

### 菜单按钮
- Start (Menu)
- Back (View/Select)

### 摇杆按下
- LeftThumb (L3)
- RightThumb (R3)

## 集成步骤

### 1. 在MainWindow中添加服务实例

```csharp
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Infrastructure.Gamepads;
using Microsoft.Extensions.Logging;

public partial class MainWindow : Window
{
    private readonly GlobalHotkeyService _hotkeyService;
    private readonly XInputGamepadService? _gamepadService;  // 添加这个

    public MainWindow()
    {
        InitializeComponent();

        // 初始化键盘快捷键服务
        _hotkeyService = new GlobalHotkeyService();

        // 初始化手柄服务（如果启用）
        if (_appConfig.EnableGamepadHotkeys)
        {
            var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
            var logger = loggerFactory.CreateLogger<XInputGamepadService>();
            _gamepadService = new XInputGamepadService(logger);

            // 订阅事件
            _gamepadService.GamepadConnected += OnGamepadConnected;
            _gamepadService.GamepadDisconnected += OnGamepadDisconnected;
        }

        // 注册快捷键
        RegisterHotkeys();
    }
}
```

### 2. 注册手柄快捷键

```csharp
private async Task RegisterHotkeys()
{
    try
    {
        // 注册键盘快捷键（现有代码）
        await RegisterKeyboardHotkeys();

        // 注册手柄快捷键
        if (_gamepadService != null && _appConfig.EnableGamepadHotkeys)
        {
            await RegisterGamepadHotkeys();
        }
    }
    catch (Exception ex)
    {
        MessageBox.Show($"Error registering hotkeys: {ex.Message}", "Error",
            MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

private async Task RegisterGamepadHotkeys()
{
    // 解析并注册保存快捷键
    if (!string.IsNullOrEmpty(_appConfig.GamepadHotkeysSave))
    {
        var components = _gamepadService!.ParseGamepadButtonString(_appConfig.GamepadHotkeysSave);
        if (components.IsValid)
        {
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "save",
                components.Buttons,
                OnGamepadSavePressed
            );
        }
    }

    // 解析并注册恢复快捷键
    if (!string.IsNullOrEmpty(_appConfig.GamepadHotkeysRestore))
    {
        var components = _gamepadService!.ParseGamepadButtonString(_appConfig.GamepadHotkeysRestore);
        if (components.IsValid)
        {
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "restore",
                components.Buttons,
                OnGamepadRestorePressed
            );
        }
    }

    // 快速保存
    if (!string.IsNullOrEmpty(_appConfig.GamepadHotkeysQuickSave))
    {
        var components = _gamepadService!.ParseGamepadButtonString(_appConfig.GamepadHotkeysQuickSave);
        if (components.IsValid)
        {
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "quicksave",
                components.Buttons,
                OnGamepadQuickSavePressed
            );
        }
    }

    // 快速恢复
    if (!string.IsNullOrEmpty(_appConfig.GamepadHotkeysQuickRestore))
    {
        var components = _gamepadService!.ParseGamepadButtonString(_appConfig.GamepadHotkeysQuickRestore);
        if (components.IsValid)
        {
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "quickrestore",
                components.Buttons,
                OnGamepadQuickRestorePressed
            );
        }
    }
}
```

### 3. 实现回调方法

```csharp
private void OnGamepadSavePressed()
{
    Dispatcher.Invoke(() =>
    {
        // 触发保存操作
        SaveSnapshotButton_Click(null, null);
    });
}

private void OnGamepadRestorePressed()
{
    Dispatcher.Invoke(() =>
    {
        // 触发恢复操作
        RestoreSnapshotButton_Click(null, null);
    });
}

private void OnGamepadQuickSavePressed()
{
    Dispatcher.Invoke(async () =>
    {
        // 实现快速保存逻辑
        await PerformQuickSave();
    });
}

private void OnGamepadQuickRestorePressed()
{
    Dispatcher.Invoke(async () =>
    {
        // 实现快速恢复逻辑
        await PerformQuickRestore();
    });
}
```

### 4. 处理手柄连接事件

```csharp
private void OnGamepadConnected(object? sender, GamepadConnectionEventArgs e)
{
    Dispatcher.Invoke(() =>
    {
        UpdateStatus($"Gamepad {e.GamepadIndex} connected");
        // 可选：显示通知
        if (_appConfig.ShowNotifications)
        {
            ShowNotification("Gamepad Connected",
                $"Controller #{e.GamepadIndex + 1} is now ready");
        }
    });
}

private void OnGamepadDisconnected(object? sender, GamepadConnectionEventArgs e)
{
    Dispatcher.Invoke(() =>
    {
        UpdateStatus($"Gamepad {e.GamepadIndex} disconnected");
    });
}
```

### 5. 清理资源

```csharp
private void MainWindow_Closing(object sender, CancelEventArgs e)
{
    try
    {
        // 注销键盘快捷键
        _hotkeyService?.Dispose();

        // 注销手柄快捷键
        _gamepadService?.Dispose();

        // 其他清理...
    }
    catch (Exception ex)
    {
        // 记录错误
    }
}
```

## 配置示例

在 `appsettings.json` 或用户配置中：

```json
{
  "EnableGamepadHotkeys": true,
  "GamepadHotkeysSave": "LB+A",
  "GamepadHotkeysRestore": "LB+B",
  "GamepadHotkeysQuickSave": "RB+A",
  "GamepadHotkeysQuickRestore": "RB+B"
}
```

## 按钮组合格式

手柄快捷键字符串使用 `+` 连接多个按钮：

- 单个按钮: `"A"`, `"Start"`, `"LB"`
- 组合按钮: `"LB+A"`, `"RB+X"`, `"LB+RB+Start"`

支持的按钮名称（不区分大小写）：
- A, B, X, Y
- LB, RB (或 L1, R1, LeftShoulder, RightShoulder)
- LT, RT (或 L2, R2, LeftTrigger, RightTrigger)
- Start (或 Menu)
- Back (或 View, Select)
- L3, R3 (或 LeftThumb, RightThumb, LSB, RSB)
- DPadUp, DPadDown, DPadLeft, DPadRight (或 Up, Down, Left, Right)

## 最佳实践

1. **错误处理**: 始终检查 `ParseGamepadButtonString` 返回的 `IsValid` 属性
2. **线程安全**: 手柄回调在后台线程执行，使用 `Dispatcher.Invoke` 更新UI
3. **可选功能**: 通过 `EnableGamepadHotkeys` 标志让用户选择是否启用
4. **资源清理**: 在窗口关闭时调用 `Dispose()` 释放资源
5. **用户反馈**: 在手柄连接/断开时提供视觉或音频反馈

## 故障排除

### 手柄未被检测
- 确保手柄已连接并被Windows识别
- 检查设备管理器中的"Xbox 外设"
- 确认xinput1_4.dll存在于系统中

### 快捷键不触发
- 验证配置字符串格式正确
- 检查 `EnableGamepadHotkeys` 是否为true
- 查看日志输出是否有错误信息
- 确认没有其他应用占用手柄输入

### 性能问题
- 默认轮询频率为60Hz（16ms），已经很高效
- 如需调整，修改 `XInputGamepadService.POLLING_INTERVAL_MS`

## API参考

### IGamepadService 主要方法

```csharp
// 注册快捷键
Task<bool> RegisterGamepadHotkeyAsync(string id, GamepadButtons buttons, Action callback);

// 注销快捷键
Task<bool> UnregisterGamepadHotkeyAsync(string id);

// 获取已注册的快捷键
Task<IEnumerable<GamepadHotkeyInfo>> GetRegisteredGamepadHotkeysAsync();

// 检查手柄连接状态
Task<bool> IsGamepadConnectedAsync();
Task<int> GetConnectedGamepadCountAsync();

// 解析和格式化按钮字符串
GamepadButtonComponents ParseGamepadButtonString(string buttonString);
string FormatGamepadButtonString(GamepadButtons buttons);
```

### GamepadButtons 枚举

```csharp
[Flags]
public enum GamepadButtons : ushort
{
    None = 0x0000,
    DPadUp = 0x0001,
    DPadDown = 0x0002,
    DPadLeft = 0x0004,
    DPadRight = 0x0008,
    Start = 0x0010,
    Back = 0x0020,
    LeftThumb = 0x0040,
    RightThumb = 0x0080,
    LeftShoulder = 0x0100,
    RightShoulder = 0x0200,
    LeftTrigger = 0x0400,
    RightTrigger = 0x0800,
    A = 0x1000,
    B = 0x2000,
    X = 0x4000,
    Y = 0x8000
}
```

## 限制

1. **设备支持**: 仅支持XInput兼容设备（Xbox控制器及兼容手柄）
2. **最大数量**: 同时支持最多4个手柄
3. **扳机阈值**: 扳机被视为数字按钮，阈值为50%
4. **摇杆**: 目前不支持摇杆方向作为快捷键，仅支持摇杆按下
5. **平台**: 仅Windows平台

## 参考资料

- [XInput API文档](https://docs.microsoft.com/en-us/windows/win32/xinput/xinput-game-controller-apis-portal)
- [Xbox控制器按键映射](https://docs.microsoft.com/en-us/windows/win32/xinput/getting-started-with-xinput)
