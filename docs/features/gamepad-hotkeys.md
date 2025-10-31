# 游戏手柄快捷键功能

## 概述

游戏手柄快捷键功能为DirectorySnapshot应用添加了对Xbox控制器和兼容游戏手柄的支持，允许用户使用手柄按钮组合来触发快照保存和恢复操作。

## 功能特性

### ✅ 已实现

1. **XInput API集成**
   - 原生支持Xbox控制器
   - 支持最多4个手柄同时连接
   - 60Hz轮询频率，响应迅速

2. **完整的按钮支持**
   - 面部按钮: A, B, X, Y
   - 肩部按钮: LB, RB
   - 扳机按钮: LT, RT (数字化，50%阈值)
   - 方向键: 上下左右
   - 菜单按钮: Start, Back
   - 摇杆按下: L3, R3

3. **按钮组合**
   - 支持多按钮组合 (如 LB+A, RB+X)
   - 灵活的按钮映射
   - 精确的按键检测

4. **配置管理**
   - ConfigurationSettings扩展
   - 持久化配置支持
   - 启用/禁用开关

5. **事件系统**
   - 手柄连接/断开事件
   - 按钮按下事件
   - 线程安全的回调机制

## 架构组件

### 核心接口

**IGamepadService** (`DirectorySnapshot.Core.Interfaces`)
- 定义手柄服务契约
- 注册/注销快捷键
- 解析按钮字符串
- 事件通知

### 实现类

**XInputGamepadService** (`DirectorySnapshot.Infrastructure.Gamepads`)
- XInput API封装
- 后台轮询任务
- 按钮状态跟踪
- 自动资源管理

### 数据模型

**GamepadButtons** 枚举
```csharp
[Flags]
public enum GamepadButtons : ushort
{
    A = 0x1000,
    B = 0x2000,
    X = 0x4000,
    Y = 0x8000,
    LeftShoulder = 0x0100,
    RightShoulder = 0x0200,
    // ... 更多按钮
}
```

**ConfigurationSettings** 扩展
- `EnableGamepadHotkeys`: 启用标志
- `GamepadHotkeysSave`: 保存快捷键
- `GamepadHotkeysRestore`: 恢复快捷键
- `GamepadHotkeysQuickSave`: 快速保存
- `GamepadHotkeysQuickRestore`: 快速恢复

## 使用示例

### 基本用法

```csharp
// 创建服务
var loggerFactory = LoggerFactory.Create(builder => builder.AddConsole());
var logger = loggerFactory.CreateLogger<XInputGamepadService>();
var gamepadService = new XInputGamepadService(logger);

// 注册快捷键 - 保存: LB + A
var components = gamepadService.ParseGamepadButtonString("LB+A");
if (components.IsValid)
{
    await gamepadService.RegisterGamepadHotkeyAsync(
        "save",
        components.Buttons,
        () => Console.WriteLine("Save triggered!")
    );
}

// 订阅事件
gamepadService.GamepadConnected += (s, e) =>
{
    Console.WriteLine($"Gamepad {e.GamepadIndex} connected");
};

// 使用完毕后清理
gamepadService.Dispose();
```

### 高级用法

```csharp
// 检查手柄连接
if (await gamepadService.IsGamepadConnectedAsync())
{
    int count = await gamepadService.GetConnectedGamepadCountAsync();
    Console.WriteLine($"{count} gamepad(s) connected");
}

// 获取已注册的快捷键
var hotkeys = await gamepadService.GetRegisteredGamepadHotkeysAsync();
foreach (var hotkey in hotkeys)
{
    Console.WriteLine($"{hotkey.Id}: {hotkey.DisplayString}");
}

// 动态更新快捷键
await gamepadService.UnregisterGamepadHotkeyAsync("save");
await gamepadService.RegisterGamepadHotkeyAsync("save", GamepadButtons.RB | GamepadButtons.A, SaveAction);
```

## 配置格式

### appsettings.json

```json
{
  "EnableGamepadHotkeys": true,
  "GamepadHotkeysSave": "LB+A",
  "GamepadHotkeysRestore": "LB+B",
  "GamepadHotkeysQuickSave": "RB+A",
  "GamepadHotkeysQuickRestore": "RB+B"
}
```

### 按钮名称

支持的按钮名称（不区分大小写）：

| 按钮类型 | 可用名称 |
|---------|---------|
| 面部按钮 | A, B, X, Y |
| 肩部按钮 | LB, RB, L1, R1, LeftShoulder, RightShoulder |
| 扳机按钮 | LT, RT, L2, R2, LeftTrigger, RightTrigger |
| 菜单按钮 | Start, Menu, Back, View, Select |
| 摇杆 | L3, R3, LeftThumb, RightThumb, LSB, RSB |
| 方向键 | DPadUp, DPadDown, DPadLeft, DPadRight, Up, Down, Left, Right |

## 性能特性

- **轮询频率**: 60Hz (16ms间隔)
- **内存占用**: 极低 (~几KB)
- **CPU使用**: 最小化，仅在按钮状态变化时触发
- **响应延迟**: <20ms
- **线程模型**: 单独后台轮询线程，UI线程回调

## 兼容性

### 支持的设备
- ✅ Xbox 360 控制器
- ✅ Xbox One 控制器
- ✅ Xbox Series X|S 控制器
- ✅ 所有XInput兼容手柄

### 系统要求
- Windows 7 或更高版本
- xinput1_4.dll (通常随DirectX安装)
- .NET 8.0 或更高版本

## 限制

1. **仅Windows平台**: 依赖XInput API
2. **最多4个手柄**: XInput规范限制
3. **扳机为数字**: 扳机按钮被视为数字输入(>50% = 按下)
4. **无摇杆方向**: 仅支持摇杆按下，不支持方向
5. **无振动反馈**: 当前实现不包含振动功能

## 故障排除

### 手柄未检测到

1. 检查手柄是否正确连接到PC
2. 在Windows设置中验证手柄已识别
3. 确认设备管理器中有"Xbox 外设"
4. 测试手柄在其他游戏中是否工作

### 快捷键不响应

1. 确认 `EnableGamepadHotkeys` 为 `true`
2. 检查按钮字符串格式是否正确
3. 验证没有按钮名称拼写错误
4. 查看应用日志中的错误信息

### 延迟或卡顿

1. 检查是否有其他应用占用手柄
2. 更新手柄驱动程序
3. 减少系统后台进程
4. 确认PC性能足够

## 未来改进

### 计划功能
- [ ] UI配置界面（Settings窗口集成）
- [ ] 手柄按钮录制对话框
- [ ] 振动反馈支持
- [ ] 摇杆方向作为修饰符
- [ ] 自定义轮询频率
- [ ] 多语言按钮显示名称

### 可能的增强
- DirectInput支持（更多设备）
- 按钮映射配置文件
- 宏功能（按钮序列）
- 手柄LED控制
- 电池状态检测

## 开发者资源

- [集成指南](../developer/gamepad-integration-guide.md)
- [API参考](../api/IGamepadService.md)
- [示例代码](../examples/gamepad-examples.md)

## 文件清单

### 核心文件
- `src/DirectorySnapshot.Core/Interfaces/IGamepadService.cs` - 服务接口
- `src/DirectorySnapshot.Infrastructure/Gamepads/XInputGamepadService.cs` - 实现
- `src/DirectorySnapshot.Core/Models/ConfigurationSettings.cs` - 配置扩展

### 文档文件
- `docs/features/gamepad-hotkeys.md` - 本文档
- `docs/developer/gamepad-integration-guide.md` - 集成指南

## 许可与归属

本功能基于XInput API实现，是微软DirectX的一部分。

## 版本历史

- **v1.0** (2025-10) - 初始实现
  - XInput API集成
  - 基本按钮支持
  - 配置系统
  - 文档和示例

## 联系与支持

如有问题或建议，请：
- 提交GitHub Issue
- 查看故障排除部分
- 阅读集成指南
