# 游戏手柄快捷键使用指南

## 概述

DirectorySnapshot现在支持使用游戏手柄（Xbox控制器等）作为第二套快捷键！你可以同时使用键盘快捷键和手柄快捷键来控制应用。

## 特性

✅ **双套快捷键系统**
- 键盘快捷键（主要）：F5/F7/F8/F9等
- 手柄快捷键（可选）：LB+A, RB+B等
- 两套快捷键可以同时工作

✅ **支持的设备**
- Xbox 360 控制器
- Xbox One 控制器
- Xbox Series X|S 控制器
- 所有XInput兼容手柄
- PS手柄（需要DS4Windows工具）

✅ **支持的操作**
- 快速保存（F5）- 打开保存对话框
- 极速保存（F7）- 直接保存，无对话框
- 快速恢复（F8）- 打开恢复对话框
- 极速恢复（F9）- 恢复最新快照
- 显示/隐藏窗口（可选）

## 快速开始

### 1. 启用手柄支持

编辑配置文件（通常在 `%LOCALAPPDATA%\DirectorySnapshot\config.json`）：

```json
{
  "EnableGamepadHotkeys": true,
  "GamepadQuickSaveHotkey": "LB+A",
  "GamepadSuperQuickSaveHotkey": "RB+A",
  "GamepadQuickRestoreHotkey": "LB+B",
  "GamepadSuperQuickRestoreHotkey": "RB+B",
  "GamepadShowHideWindowHotkey": ""
}
```

### 2. 连接手柄

1. 通过USB或蓝牙连接Xbox控制器
2. 启动DirectorySnapshot应用
3. 在状态栏会显示"手柄 X 已连接"

### 3. 使用手柄快捷键

默认配置：
- **LB + A** = 快速保存（打开保存对话框）
- **RB + A** = 极速保存（直接保存）
- **LB + B** = 快速恢复（打开恢复对话框）
- **RB + B** = 极速恢复（恢复最新快照）

## 支持的按钮

### 面部按钮
- A, B, X, Y

### 肩部按钮
- LB (Left Bumper)
- RB (Right Bumper)

### 扳机
- LT (Left Trigger)
- RT (Right Trigger)

### 方向键
- DPadUp, DPadDown, DPadLeft, DPadRight

### 其他
- Start (菜单按钮)
- Back (视图按钮)
- L3 (左摇杆按下)
- R3 (右摇杆按下)

## 按钮组合格式

在配置文件中，使用 `+` 连接多个按钮：

```json
"GamepadQuickSaveHotkey": "LB+A"       // LB和A同时按下
"GamepadQuickSaveHotkey": "LB+RB+A"   // LB、RB和A同时按下
"GamepadQuickSaveHotkey": "Start"     // 单个按钮
"GamepadQuickSaveHotkey": ""          // 不配置（留空）
```

## 推荐配置

### 方案1: 标准配置（默认）
```json
{
  "EnableGamepadHotkeys": true,
  "GamepadQuickSaveHotkey": "LB+A",
  "GamepadSuperQuickSaveHotkey": "RB+A",
  "GamepadQuickRestoreHotkey": "LB+B",
  "GamepadSuperQuickRestoreHotkey": "RB+B"
}
```

### 方案2: 单手操作
```json
{
  "EnableGamepadHotkeys": true,
  "GamepadQuickSaveHotkey": "LB+DPadUp",
  "GamepadSuperQuickSaveHotkey": "LB+DPadRight",
  "GamepadQuickRestoreHotkey": "LB+DPadDown",
  "GamepadSuperQuickRestoreHotkey": "LB+DPadLeft"
}
```

### 方案3: 极简配置
```json
{
  "EnableGamepadHotkeys": true,
  "GamepadQuickSaveHotkey": "",
  "GamepadSuperQuickSaveHotkey": "LB+A",
  "GamepadQuickRestoreHotkey": "",
  "GamepadSuperQuickRestoreHotkey": "LB+B"
}
```

## PlayStation手柄支持

PS4/PS5手柄默认不支持，但可以通过以下方法使用：

### 方法：使用DS4Windows

1. 下载DS4Windows：https://ds4-windows.com/
2. 安装并运行DS4Windows
3. 连接PS手柄（USB或蓝牙）
4. DS4Windows会将PS手柄映射为Xbox控制器
5. DirectorySnapshot自动识别，无需额外配置

## 与键盘快捷键共存

手柄快捷键和键盘快捷键是**完全独立**的：

```
键盘快捷键（总是有效）：
F5  = 快速保存
F7  = 极速保存
F8  = 快速恢复
F9  = 极速恢复

手柄快捷键（启用时有效）：
LB+A = 快速保存
RB+A = 极速保存
LB+B = 快速恢复
RB+B = 极速恢复
```

你可以随时切换使用键盘或手柄，两者互不干扰。

## 故障排除

### 手柄没有响应

1. **检查是否已启用**
   - 打开 `config.json`
   - 确认 `"EnableGamepadHotkeys": true`

2. **检查手柄连接**
   - Windows设置 → 设备 → 蓝牙和其他设备
   - 确认手柄已连接

3. **检查按钮配置**
   - 确认配置文件中的按钮名称正确
   - 使用正确的格式（如 "LB+A"）

4. **重启应用**
   - 完全关闭DirectorySnapshot
   - 重新启动

### 按钮名称不确定

Xbox控制器按钮映射：
```
× 按钮 → A
○ 按钮 → B
□ 按钮 → X
△ 按钮 → Y
L1 → LB (Left Bumper)
R1 → RB (Right Bumper)
L2 → LT (Left Trigger)
R2 → RT (Right Trigger)
```

### 延迟或卡顿

1. 确保手柄驱动程序是最新的
2. 减少其他应用的手柄占用
3. 尝试有线连接而不是蓝牙

## 常见问题

**Q: 可以同时使用多个手柄吗？**
A: 可以。应用支持最多4个手柄，所有手柄的按钮都会触发相同的操作。

**Q: 可以禁用键盘快捷键只用手柄吗？**
A: 可以。在配置文件中将键盘快捷键设置为空字符串。

**Q: Switch Pro手柄支持吗？**
A: 部分支持。需要第三方工具（如Steam大屏模式）将其映射为XInput设备。

**Q: 可以配置振动反馈吗？**
A: 当前版本暂不支持振动反馈，未来版本可能会添加。

## 配置文件位置

配置文件路径：
```
Windows: %LOCALAPPDATA%\DirectorySnapshot\config.json
完整路径: C:\Users\{你的用户名}\AppData\Local\DirectorySnapshot\config.json
```

## 高级配置

### 禁用特定功能的手柄快捷键

不想为某个功能配置手柄快捷键？将其设置为空字符串：

```json
{
  "EnableGamepadHotkeys": true,
  "GamepadQuickSaveHotkey": "LB+A",
  "GamepadSuperQuickSaveHotkey": "",    // 不配置极速保存
  "GamepadQuickRestoreHotkey": "LB+B",
  "GamepadSuperQuickRestoreHotkey": "",  // 不配置极速恢复
  "GamepadShowHideWindowHotkey": ""      // 默认就不配置
}
```

### 完全禁用手柄支持

如果不需要手柄支持，设置为false：

```json
{
  "EnableGamepadHotkeys": false
}
```

## 获取帮助

如有问题：
1. 查看 [GAMEPAD_IMPLEMENTATION.md](GAMEPAD_IMPLEMENTATION.md) 了解技术细节
2. 查看 [docs/developer/gamepad-integration-guide.md](docs/developer/gamepad-integration-guide.md) 了解集成方式
3. 提交Issue到GitHub仓库

## 版本历史

- **v1.0** - 初始实现，支持XInput手柄
