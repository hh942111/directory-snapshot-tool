# DirectInput支持方案（PS手柄原生支持）

## 概述

为了原生支持PlayStation手柄（PS4/PS5），需要添加DirectInput实现作为XInput的补充。

## 技术方案

### 架构设计

```
IGamepadService (接口)
    ├── XInputGamepadService (Xbox手柄)
    └── DirectInputGamepadService (PS手柄、其他)
    └── CompositeGamepadService (统一管理)
```

### DirectInput vs XInput

| 特性 | XInput | DirectInput |
|-----|--------|------------|
| 支持设备 | Xbox控制器 | 所有游戏手柄 |
| 最大数量 | 4个 | 无限制 |
| API复杂度 | 简单 | 复杂 |
| 按钮映射 | 标准化 | 设备特定 |
| 性能 | 优秀 | 良好 |

### 实现要点

#### 1. DirectInput API封装

```csharp
// 需要引用 SharpDX.DirectInput 或使用P/Invoke
public class DirectInputGamepadService : IGamepadService
{
    private DirectInput _directInput;
    private List<Joystick> _joysticks;

    public DirectInputGamepadService()
    {
        _directInput = new DirectInput();
        DiscoverDevices();
    }

    private void DiscoverDevices()
    {
        // 枚举所有游戏控制器
        var devices = _directInput.GetDevices(
            DeviceClass.GameControl,
            DeviceEnumerationFlags.AttachedOnly);

        foreach (var device in devices)
        {
            var joystick = new Joystick(_directInput, device.InstanceGuid);
            joystick.Acquire();
            _joysticks.Add(joystick);
        }
    }
}
```

#### 2. PS5手柄按钮映射

PS5 DualSense按钮需要映射到通用枚举：

```csharp
// DirectInput按钮索引 -> GamepadButtons
private GamepadButtons MapPS5Buttons(JoystickState state)
{
    var buttons = GamepadButtons.None;

    // PS5按钮映射（索引基于DualSense）
    if (state.Buttons[0]) buttons |= GamepadButtons.X;      // ×按钮 -> X
    if (state.Buttons[1]) buttons |= GamepadButtons.A;      // ○按钮 -> A
    if (state.Buttons[2]) buttons |= GamepadButtons.B;      // □按钮 -> B
    if (state.Buttons[3]) buttons |= GamepadButtons.Y;      // △按钮 -> Y
    if (state.Buttons[4]) buttons |= GamepadButtons.LeftShoulder;   // L1
    if (state.Buttons[5]) buttons |= GamepadButtons.RightShoulder;  // R1
    if (state.Buttons[6]) buttons |= GamepadButtons.LeftTrigger;    // L2
    if (state.Buttons[7]) buttons |= GamepadButtons.RightTrigger;   // R2
    if (state.Buttons[8]) buttons |= GamepadButtons.Back;   // Share
    if (state.Buttons[9]) buttons |= GamepadButtons.Start;  // Options
    if (state.Buttons[10]) buttons |= GamepadButtons.LeftThumb;  // L3
    if (state.Buttons[11]) buttons |= GamepadButtons.RightThumb; // R3

    // D-Pad (POV)
    int pov = state.PointOfViewControllers[0];
    if (pov >= 0)
    {
        if (pov >= 31500 || pov <= 4500) buttons |= GamepadButtons.DPadUp;
        if (pov >= 4500 && pov <= 13500) buttons |= GamepadButtons.DPadRight;
        if (pov >= 13500 && pov <= 22500) buttons |= GamepadButtons.DPadDown;
        if (pov >= 22500 && pov <= 31500) buttons |= GamepadButtons.DPadLeft;
    }

    return buttons;
}
```

#### 3. 统一服务

```csharp
public class CompositeGamepadService : IGamepadService
{
    private readonly XInputGamepadService _xinput;
    private readonly DirectInputGamepadService _directInput;

    public CompositeGamepadService(ILogger logger)
    {
        _xinput = new XInputGamepadService(logger);
        _directInput = new DirectInputGamepadService(logger);
    }

    public async Task<bool> RegisterGamepadHotkeyAsync(
        string id, GamepadButtons buttons, Action callback)
    {
        // 同时在两个服务中注册
        var task1 = _xinput.RegisterGamepadHotkeyAsync(id, buttons, callback);
        var task2 = _directInput.RegisterGamepadHotkeyAsync(id, buttons, callback);

        var results = await Task.WhenAll(task1, task2);
        return results.Any(r => r);
    }
}
```

### 依赖选择

#### 选项A: SharpDX.DirectInput (推荐)
```xml
<PackageReference Include="SharpDX.DirectInput" Version="4.2.0" />
```

**优点**：
- 成熟稳定的.NET封装
- 易于使用
- 良好的文档

**缺点**：
- 外部依赖（~200KB）
- SharpDX项目已停止维护

#### 选项B: 原生P/Invoke
```csharp
[DllImport("dinput8.dll")]
private static extern int DirectInput8Create(
    IntPtr hinst, uint dwVersion, ref Guid riidltf,
    out IntPtr ppvOut, IntPtr punkOuter);
```

**优点**：
- 零外部依赖
- 完全控制

**缺点**：
- 实现复杂
- 需要大量底层代码

### 设备识别

```csharp
private bool IsPS5Controller(DeviceInstance device)
{
    // PS5 DualSense VID/PID
    return device.ProductGuid.ToString().Contains("054C") &&  // Sony VID
           device.ProductGuid.ToString().Contains("0CE6");    // DualSense PID
}

private bool IsPS4Controller(DeviceInstance device)
{
    // PS4 DualShock 4 VID/PID
    return device.ProductGuid.ToString().Contains("054C") &&
           device.ProductGuid.ToString().Contains("09CC");
}
```

## 实现工作量估算

| 任务 | 工作量 | 说明 |
|-----|-------|------|
| DirectInput API封装 | 4小时 | P/Invoke或SharpDX |
| 设备枚举和管理 | 2小时 | 发现、连接、断开 |
| 按钮映射 | 3小时 | PS4/PS5/通用映射 |
| 轮询机制 | 2小时 | 后台任务 |
| 统一服务 | 2小时 | CompositeGamepadService |
| 测试 | 3小时 | 各种手柄测试 |
| 文档 | 1小时 | 更新集成指南 |
| **总计** | **17小时** | 约2-3个工作日 |

## 兼容性矩阵

实现后的支持情况：

| 设备 | XInput | DirectInput | 推荐方式 |
|-----|--------|------------|---------|
| Xbox 360 | ✅ | ✅ | XInput |
| Xbox One | ✅ | ✅ | XInput |
| Xbox Series | ✅ | ✅ | XInput |
| PS4 DualShock 4 | ❌ | ✅ | DirectInput |
| PS5 DualSense | ❌ | ✅ | DirectInput |
| Switch Pro | ❌ | ✅ | DirectInput |
| 罗技F310 | ✅ | ✅ | XInput |
| 通用游戏手柄 | ❌ | ✅ | DirectInput |

## 配置增强

```json
{
  "EnableGamepadHotkeys": true,
  "GamepadInputMode": "Auto",  // Auto | XInput | DirectInput | Both
  "GamepadHotkeysSave": "LB+A",
  "GamepadHotkeysRestore": "LB+B"
}
```

## 推荐方案

### 短期（当前）
使用**DS4Windows等第三方工具**：
- 无需修改代码
- 用户体验良好
- 零开发成本

### 长期（如有需求）
实现**DirectInput支持**：
- 原生支持所有手柄
- 更好的用户体验
- 无需第三方工具

## 参考资料

- [DirectInput文档](https://docs.microsoft.com/en-us/previous-versions/windows/desktop/ee416842(v=vs.85))
- [SharpDX.DirectInput](http://sharpdx.org/)
- [PS5 DualSense按钮映射](https://www.psdevwiki.com/ps5/DualSense)
