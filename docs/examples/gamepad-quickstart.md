# 手柄快捷键快速入门

## 5分钟上手指南

### 1. 最简示例

```csharp
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Infrastructure.Gamepads;
using Microsoft.Extensions.Logging;

// 创建logger
var loggerFactory = LoggerFactory.Create(builder =>
{
    builder.AddConsole().SetMinimumLevel(LogLevel.Debug);
});
var logger = loggerFactory.CreateLogger<XInputGamepadService>();

// 创建服务
using var gamepadService = new XInputGamepadService(logger);

// 注册按钮A - 显示消息
await gamepadService.RegisterGamepadHotkeyAsync(
    "button_a",
    GamepadButtons.A,
    () => Console.WriteLine("A button pressed!")
);

// 注册LB+A组合 - 执行操作
await gamepadService.RegisterGamepadHotkeyAsync(
    "save",
    GamepadButtons.LeftShoulder | GamepadButtons.A,
    () => Console.WriteLine("Saving snapshot...")
);

Console.WriteLine("Press gamepad buttons. Press Enter to exit.");
Console.ReadLine();
```

### 2. 在MainWindow中集成

**Step 1: 添加服务字段**

```csharp
public partial class MainWindow : Window
{
    private readonly XInputGamepadService? _gamepadService;

    // ... 其他字段
}
```

**Step 2: 在构造函数中初始化**

```csharp
public MainWindow()
{
    InitializeComponent();

    // 加载配置
    _appConfig = AppConfig.Load();

    // 创建手柄服务
    if (_appConfig.EnableGamepadHotkeys)
    {
        var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
        var logger = loggerFactory.CreateLogger<XInputGamepadService>();
        _gamepadService = new XInputGamepadService(logger);

        // 订阅事件
        _gamepadService.GamepadConnected += (s, e) =>
        {
            Dispatcher.Invoke(() =>
                UpdateStatus($"Gamepad {e.GamepadIndex} connected"));
        };
    }
}
```

**Step 3: 注册快捷键**

```csharp
private async Task RegisterGamepadHotkeysAsync()
{
    if (_gamepadService == null) return;

    // 保存 - LB+A
    if (!string.IsNullOrEmpty(_appConfig.GamepadHotkeysSave))
    {
        var parsed = _gamepadService.ParseGamepadButtonString(
            _appConfig.GamepadHotkeysSave);

        if (parsed.IsValid)
        {
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "save",
                parsed.Buttons,
                () => Dispatcher.Invoke(() => SaveSnapshotButton_Click(null, null))
            );
        }
    }

    // 恢复 - LB+B
    if (!string.IsNullOrEmpty(_appConfig.GamepadHotkeysRestore))
    {
        var parsed = _gamepadService.ParseGamepadButtonString(
            _appConfig.GamepadHotkeysRestore);

        if (parsed.IsValid)
        {
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "restore",
                parsed.Buttons,
                () => Dispatcher.Invoke(() => RestoreSnapshotButton_Click(null, null))
            );
        }
    }
}
```

**Step 4: 清理资源**

```csharp
private void MainWindow_Closing(object sender, CancelEventArgs e)
{
    // 清理手柄服务
    _gamepadService?.Dispose();

    // 其他清理...
}
```

### 3. 推荐的按钮映射

```csharp
// 主要操作
"LB+A"          → 保存快照
"LB+B"          → 恢复快照
"RB+A"          → 快速保存
"RB+B"          → 快速恢复

// 导航
"DPadUp"        → 向上滚动
"DPadDown"      → 向下滚动
"Start"         → 打开设置
"Back"          → 返回/取消

// 组合操作
"LB+RB+Start"   → 应用退出
"LB+X"          → 删除快照
"RB+Y"          → 刷新列表
```

### 4. 配置文件模板

**appsettings.json**

```json
{
  "HotkeysSave": "Ctrl+Alt+S",
  "HotkeysRestore": "Ctrl+Alt+R",
  "HotkeysQuickSave": "Ctrl+Alt+Shift+S",
  "HotkeysQuickRestore": "Ctrl+Alt+Shift+R",

  "EnableGamepadHotkeys": true,
  "GamepadHotkeysSave": "LB+A",
  "GamepadHotkeysRestore": "LB+B",
  "GamepadHotkeysQuickSave": "RB+A",
  "GamepadHotkeysQuickRestore": "RB+B"
}
```

### 5. 常见场景

#### 场景A: 游戏中快速保存/恢复

```csharp
// 用户在玩游戏时，可以使用手柄快速保存当前目录状态
"RB+A" → 快速保存当前状态
"RB+B" → 快速恢复到最近的保存点
```

#### 场景B: 沙发模式操作

```csharp
// 在大屏电视上使用，无需键盘
"LB+A"        → 保存快照
"LB+B"        → 恢复快照
"Start"       → 打开菜单
"DPad"        → 导航列表
"A"           → 确认选择
"B"           → 取消/返回
```

#### 场景C: 辅助功能

```csharp
// 为行动不便的用户提供替代输入方式
"A"           → 确认
"B"           → 取消
"X"           → 删除
"Y"           → 刷新
"LB+A"        → 保存
"LB+B"        → 恢复
```

### 6. 调试技巧

#### 启用详细日志

```csharp
var loggerFactory = LoggerFactory.Create(builder =>
{
    builder
        .AddConsole()
        .SetMinimumLevel(LogLevel.Debug)  // 显示所有日志
        .AddFilter("DirectorySnapshot", LogLevel.Trace);  // 跟踪级别
});
```

#### 测试手柄连接

```csharp
// 检查手柄状态
if (await _gamepadService.IsGamepadConnectedAsync())
{
    int count = await _gamepadService.GetConnectedGamepadCountAsync();
    MessageBox.Show($"{count} gamepad(s) detected", "Gamepad Status");
}
else
{
    MessageBox.Show("No gamepad detected. Please connect a controller.", "Warning");
}
```

#### 列出已注册的快捷键

```csharp
var hotkeys = await _gamepadService.GetRegisteredGamepadHotkeysAsync();
var hotkeyList = string.Join("\n", hotkeys.Select(h =>
    $"{h.Id}: {h.DisplayString}"));
MessageBox.Show(hotkeyList, "Registered Gamepad Hotkeys");
```

### 7. 错误处理

```csharp
try
{
    // 解析快捷键字符串
    var components = _gamepadService.ParseGamepadButtonString("LB+A");

    if (!components.IsValid)
    {
        MessageBox.Show($"Invalid button combination: {components.ErrorMessage}",
            "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        return;
    }

    // 注册快捷键
    var success = await _gamepadService.RegisterGamepadHotkeyAsync(
        "save", components.Buttons, SaveAction);

    if (!success)
    {
        MessageBox.Show("Failed to register gamepad hotkey. It may already be registered.",
            "Warning", MessageBoxButton.OK, MessageBoxImage.Warning);
    }
}
catch (Exception ex)
{
    MessageBox.Show($"Error: {ex.Message}", "Error",
        MessageBoxButton.OK, MessageBoxImage.Error);
}
```

### 8. 完整示例程序

```csharp
using System;
using System.Windows;
using DirectorySnapshot.Core.Interfaces;
using DirectorySnapshot.Infrastructure.Gamepads;
using Microsoft.Extensions.Logging;

namespace GamepadDemo
{
    public partial class MainWindow : Window
    {
        private XInputGamepadService? _gamepadService;

        public MainWindow()
        {
            InitializeComponent();
            InitializeGamepad();
        }

        private void InitializeGamepad()
        {
            try
            {
                var loggerFactory = LoggerFactory.Create(builder =>
                    builder.AddConsole().SetMinimumLevel(LogLevel.Information));
                var logger = loggerFactory.CreateLogger<XInputGamepadService>();

                _gamepadService = new XInputGamepadService(logger);

                // 订阅事件
                _gamepadService.GamepadConnected += OnGamepadConnected;
                _gamepadService.GamepadDisconnected += OnGamepadDisconnected;
                _gamepadService.GamepadHotkeyPressed += OnGamepadHotkeyPressed;

                // 注册快捷键
                RegisterHotkeysAsync().ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to initialize gamepad support: {ex.Message}");
            }
        }

        private async Task RegisterHotkeysAsync()
        {
            if (_gamepadService == null) return;

            // A按钮 - 保存
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "save",
                GamepadButtons.A,
                () => Dispatcher.Invoke(() =>
                    MessageBox.Show("Save triggered by gamepad!"))
            );

            // LB+A组合 - 快速保存
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "quicksave",
                GamepadButtons.LeftShoulder | GamepadButtons.A,
                () => Dispatcher.Invoke(() =>
                    MessageBox.Show("Quick save triggered!"))
            );

            // Start按钮 - 设置
            await _gamepadService.RegisterGamepadHotkeyAsync(
                "settings",
                GamepadButtons.Start,
                () => Dispatcher.Invoke(OpenSettings)
            );
        }

        private void OnGamepadConnected(object? sender, GamepadConnectionEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = $"Gamepad {e.GamepadIndex} connected!";
            });
        }

        private void OnGamepadDisconnected(object? sender, GamepadConnectionEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = $"Gamepad {e.GamepadIndex} disconnected.";
            });
        }

        private void OnGamepadHotkeyPressed(object? sender, GamepadHotkeyPressedEventArgs e)
        {
            Dispatcher.Invoke(() =>
            {
                StatusText.Text = $"Hotkey pressed: {e.HotkeyId} ({e.Buttons})";
            });
        }

        private void OpenSettings()
        {
            MessageBox.Show("Settings would open here...");
        }

        protected override void OnClosed(EventArgs e)
        {
            _gamepadService?.Dispose();
            base.OnClosed(e);
        }
    }
}
```

## 下一步

- 阅读[完整集成指南](../developer/gamepad-integration-guide.md)
- 查看[功能文档](../features/gamepad-hotkeys.md)
- 浏览[API参考](../api/IGamepadService.md)

## 需要帮助？

- 检查[故障排除部分](../features/gamepad-hotkeys.md#故障排除)
- 查看[常见问题](../user/faq.md)
- 提交[GitHub Issue](https://github.com/...)
