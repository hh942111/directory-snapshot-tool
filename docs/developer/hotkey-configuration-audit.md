# 快捷键配置指南

> 文档最后更新时间: 2025-10-02
> 版本: 2.0
> 作者: 系统架构团队

## 目录

- [快捷键概述](#快捷键概述)
- [系统中的快捷键](#系统中的快捷键)
- [热键模式配置](#热键模式配置)
- [配置方式说明](#配置方式说明)
- [验证机制](#验证机制)
- [架构设计](#架构设计)
- [故障排查](#故障排查)
- [开发参考](#开发参考)

---

## 快捷键概述

DirectorySnapshot 提供了 **5 个全局快捷键**，支持在任何应用（包括游戏）中快速执行快照操作。

### 设计理念

- **F功能键优先**: 使用 F5-F9 作为默认快捷键，避免与常用应用冲突
- **快速与极速**: 区分带对话框确认的"快速"操作和无确认的"极速"操作
- **游戏模式**: 支持在全屏游戏中使用热键（通过低级键盘钩子实现）
- **完全可配置**: 所有快捷键都可以通过设置界面自定义

### 快捷键分类

| 类型 | 快捷键 | 默认值 | 特点 |
|------|--------|--------|------|
| 快速保存 | QuickSaveHotkey | **F5** | 弹出对话框，可填写标题和描述 |
| 极速保存 | SuperQuickSaveHotkey | **F7** | 直接保存，自动命名 |
| 快速恢复 | QuickRestoreHotkey | **F8** | 弹出对话框，可选择快照和恢复选项 |
| 极速恢复 | SuperQuickRestoreHotkey | **F9** | 直接恢复最新快照或优先快照 |
| 显示/隐藏窗口 | ShowHideWindowHotkey | **Ctrl+Alt+D** | 切换主窗口显示状态 |

> 💡 **提示**: F5-F9 功能键在大多数游戏中不会冲突，可以放心使用

---

## 系统中的快捷键

### 1. QuickSaveHotkey (快速保存)

- **默认值**: `F5`
- **功能**: 弹出保存快照对话框，可自定义标题和描述
- **适用场景**: 需要为快照添加说明信息时
- **配置位置**: `AppConfig.cs:23`
- **注册位置**: `MainWindow.xaml.cs:1707-1740`
- **UI显示**: `MainWindow.xaml:325-328`

**使用示例**:
```
游戏中按 F5 → 弹出保存对话框 → 输入"第5关存档点" → 确认保存
```

### 2. SuperQuickSaveHotkey (极速保存)

- **默认值**: `F7`
- **功能**: 直接保存快照，无需任何确认，自动命名
- **适用场景**: 游戏中需要快速存档，无暇填写信息
- **配置位置**: `AppConfig.cs:24`
- **注册位置**: `MainWindow.xaml.cs:1743-1769`
- **UI显示**: `MainWindow.xaml:329-332`

**使用示例**:
```
游戏中按 F7 → 立即保存快照，命名为 "Quick_2025-10-02_15-30-45"
```

### 3. QuickRestoreHotkey (快速恢复)

- **默认值**: `F8`
- **功能**: 弹出恢复快照对话框，可选择要恢复的快照和恢复选项
- **适用场景**: 需要选择特定快照恢复时
- **配置位置**: `AppConfig.cs:25`
- **注册位置**: `MainWindow.xaml.cs:1772-1789`
- **UI显示**: `MainWindow.xaml:335-338`

**使用示例**:
```
游戏中按 F8 → 弹出恢复对话框 → 选择"第5关存档点" → 选择覆盖模式 → 确认恢复
```

### 4. SuperQuickRestoreHotkey (极速恢复)

- **默认值**: `F9`
- **功能**: 直接恢复最新快照或优先快照，无需确认
- **适用场景**: 游戏失败需要快速读档时
- **配置位置**: `AppConfig.cs:26`
- **注册位置**: `MainWindow.xaml.cs:1792-1807`
- **UI显示**: `MainWindow.xaml:339-342`

**恢复优先级**:
1. 如果设置了优先快照（⭐标记），恢复优先快照
2. 否则恢复最新的快照

**使用示例**:
```
游戏中按 F9 → 立即恢复到最近的存档点
```

### 5. ShowHideWindowHotkey (显示/隐藏窗口)

- **默认值**: `Ctrl+Alt+D`
- **功能**: 切换主窗口的显示/隐藏状态
- **适用场景**: 需要临时显示主窗口查看状态或管理快照
- **配置位置**: `AppConfig.cs:27`
- **注册位置**: `MainWindow.xaml.cs:1810-1825`
- **UI显示**: `MainWindow.xaml:343-346` ✅ (已修复)

**使用示例**:
```
游戏中按 Ctrl+Alt+D → 显示主窗口 → 查看快照列表 → 再按 Ctrl+Alt+D 隐藏窗口
```

---

## 热键模式配置

### HotkeyMode (热键模式)

- **配置位置**: `AppConfig.cs:32`
- **可选值**: `"Standard"` 或 `"GameMode"`
- **默认值**: `"GameMode"`

### 模式对比

| 模式 | 实现方式 | 优势 | 劣势 | 推荐场景 |
|------|----------|------|------|----------|
| **Standard** | RegisterHotKey API | • 兼容性好<br>• 系统资源占用低<br>• 稳定性高 | • 全屏游戏中无效<br>• 某些应用可能拦截 | 普通桌面应用使用 |
| **GameMode** | 低级键盘钩子<br>(Low-level hook) | • 游戏中有效<br>• 全屏模式可用<br>• 响应速度快 | • 可能被安全软件拦截<br>• 资源占用稍高 | **游戏使用（推荐）** |

### 模式切换

1. 打开设置窗口
2. 在"热键模式"区域选择模式
3. 保存设置
4. **重启应用**（必须）

> ⚠️ **重要**: 切换热键模式后必须重启应用才能生效

### 技术实现

#### Standard 模式
```csharp
// 使用 Win32 API RegisterHotKey
[DllImport("user32.dll")]
static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

// 在窗口消息循环中处理 WM_HOTKEY 消息
protected override void OnSourceInitialized(EventArgs e)
{
    HwndSource source = HwndSource.FromHwnd(windowHandle);
    source.AddHook(WndProc);
}
```

#### GameMode 模式
```csharp
// 使用低级键盘钩子
[DllImport("user32.dll")]
static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc callback,
    IntPtr hInstance, uint threadId);

// 全局钩子，可拦截所有键盘事件
private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
{
    if (nCode >= 0 && wParam == WM_KEYDOWN)
    {
        // 检查是否匹配已注册的热键
        // 如果匹配，触发相应的操作
    }
    return CallNextHookEx(_hookID, nCode, wParam, lParam);
}
```

---

## 配置方式说明

### ✅ 完全可配置

所有快捷键都通过配置文件管理，无硬编码。

#### 配置文件结构

**AppConfig.cs** - 配置类定义
```csharp
public class AppConfig
{
    // 快捷键设置
    public string QuickSaveHotkey { get; set; } = "F5";
    public string SuperQuickSaveHotkey { get; set; } = "F7";
    public string QuickRestoreHotkey { get; set; } = "F8";
    public string SuperQuickRestoreHotkey { get; set; } = "F9";
    public string ShowHideWindowHotkey { get; set; } = "Ctrl+Alt+D";

    // 热键模式
    public string HotkeyMode { get; set; } = "GameMode";
}
```

**appsettings.json** - 持久化存储
```json
{
  "QuickSaveHotkey": "F5",
  "SuperQuickSaveHotkey": "F7",
  "QuickRestoreHotkey": "F8",
  "SuperQuickRestoreHotkey": "F9",
  "ShowHideWindowHotkey": "Ctrl+Alt+D",
  "HotkeyMode": "GameMode"
}
```

### 配置界面

**SettingsWindow** 提供完整的配置 UI：

1. **加载配置** (`LoadSettings()` - Lines 32-108)
   ```csharp
   QuickSaveHotkeyTextBox.Text = _config.QuickSaveHotkey;
   SuperQuickSaveHotkeyTextBox.Text = _config.SuperQuickSaveHotkey;
   QuickRestoreHotkeyTextBox.Text = _config.QuickRestoreHotkey;
   SuperQuickRestoreHotkeyTextBox.Text = _config.SuperQuickRestoreHotkey;
   ShowHideWindowHotkeyTextBox.Text = _config.ShowHideWindowHotkey;
   ```

2. **保存配置** (`SaveButton_Click()` - Lines 311-457)
   - 验证快捷键配置
   - 检测变化
   - 提示重启（如需要）

3. **热键输入** (`HotkeyInputDialog`)
   - 点击"设置"按钮
   - 按下组合键
   - 自动识别并显示

### 热键字符串格式

系统使用以下格式表示快捷键组合：

**格式**: `Modifier+Modifier+Key`

**示例**:
- 单键: `F5`, `F7`, `F8`, `F9`
- 组合键: `Ctrl+Alt+S`, `Ctrl+Shift+R`, `Alt+F4`
- 多修饰键: `Ctrl+Alt+Shift+F1`

**支持的修饰键**:
- `Ctrl` - Control 键
- `Alt` - Alt 键
- `Shift` - Shift 键
- `Win` - Windows 键

**解析方法**: `GlobalHotkeyService.ParseHotkeyString()`

---

## 验证机制

### 配置验证

在保存设置时，系统会进行以下验证（`SettingsWindow.xaml.cs:496-540`）:

#### 1. 空值检查 ✅ NEW

检查所有快捷键是否都已配置：

```csharp
var hotkeys = new (string Name, string Value)[]
{
    ("快速保存", QuickSaveHotkeyTextBox.Text.Trim()),
    ("极速保存", SuperQuickSaveHotkeyTextBox.Text.Trim()),
    ("快速恢复", QuickRestoreHotkeyTextBox.Text.Trim()),
    ("极速恢复", SuperQuickRestoreHotkeyTextBox.Text.Trim()),
    ("显示/隐藏窗口", ShowHideWindowHotkeyTextBox.Text.Trim())
};

foreach (var (name, value) in hotkeys)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        MessageBox.Show(
            $"请设置【{name}】快捷键！\n\n快捷键不能为空，请点击"设置"按钮配置快捷键。",
            "快捷键配置错误");
        return false;
    }
}
```

**错误提示示例**:
```
请设置【快速保存】快捷键！

快捷键不能为空，请点击"设置"按钮配置快捷键。
```

#### 2. 重复检查 ✅ NEW

检查是否有多个功能使用了相同的快捷键：

```csharp
var duplicates = hotkeys
    .GroupBy(h => h.Value.ToLower())
    .Where(g => g.Count() > 1)
    .Select(g => new {
        Hotkey = g.Key,
        Names = string.Join("、", g.Select(x => x.Name))
    })
    .ToList();

if (duplicates.Any())
{
    var message = "检测到重复的快捷键配置：\n\n";
    foreach (var dup in duplicates)
    {
        message += $"快捷键 [{dup.Hotkey}] 被以下功能重复使用：{dup.Names}\n";
    }
    message += "\n每个快捷键只能绑定一个功能，请修改配置。";
    MessageBox.Show(message, "快捷键重复");
    return false;
}
```

**错误提示示例**:
```
检测到重复的快捷键配置：

快捷键 [F5] 被以下功能重复使用：快速保存、极速保存

每个快捷键只能绑定一个功能，请修改配置。
```

### 注册验证

在注册热键时，系统会检测冲突（`MainWindow.xaml.cs:1834-1856`）:

```csharp
// 记录成功和失败的热键
var successHotkeys = new List<string>();
var failedHotkeys = new List<string>();

// 注册每个热键
if (RegisterHotkeyUnified(id, modifiers, key, action, description))
    successHotkeys.Add($"{hotkeyString} ({description})");
else
    failedHotkeys.Add($"{hotkeyString} ({description})");

// 如果有失败的热键，显示警告
if (failedHotkeys.Count > 0)
{
    MessageBox.Show(
        $"以下热键注册失败（可能被其他应用占用）：\n\n" +
        string.Join("\n", failedHotkeys) + "\n\n" +
        "建议：\n" +
        "1. 关闭可能占用这些热键的应用\n" +
        "2. 在设置中更改为其他快捷键组合\n" +
        "3. 尝试切换热键模式\n\n" +
        "是否打开设置修改快捷键？");
}
```

**冲突提示示例**:
```
[游戏模式] 以下热键注册失败（可能被其他应用占用）：

F5 (快速保存)
F7 (极速保存)

提示：您正在使用游戏模式。如果仍有热键冲突，可能是其他使用低级钩子的应用占用了这些热键。

建议：
1. 关闭可能占用这些热键的应用（如游戏、其他工具）
2. 在设置中更改为其他快捷键组合
3. 尝试切换热键模式（标准模式 ↔ 游戏模式）

是否打开设置修改快捷键？
```

---

## 架构设计

### 统一注册接口

所有热键都通过 `RegisterHotkeyUnified()` 方法注册：

```csharp
private bool RegisterHotkeyUnified(int id, ModifierKeys modifiers, Key key,
    Action action, string description)
{
    if (_appConfig.HotkeyMode == "GameMode")
    {
        // 游戏模式：使用低级键盘钩子
        return _lowLevelHotkeyService.RegisterHotkey(modifiers, key, action, description);
    }
    else
    {
        // 标准模式：使用 RegisterHotKey API
        return _hotkeyService.RegisterHotkey(id, modifiers, key, action);
    }
}
```

**优势**:
- 统一的接口，便于维护
- 自动根据模式选择实现
- 统一的错误处理

### UI 动态更新

主窗口会动态显示当前配置的快捷键：

```csharp
private void UpdateHotkeyDisplay()
{
    QuickSaveHotkeyRun.Text = _appConfig.QuickSaveHotkey;            // "F5"
    SuperQuickSaveHotkeyRun.Text = _appConfig.SuperQuickSaveHotkey;  // "F7"
    QuickRestoreHotkeyRun.Text = _appConfig.QuickRestoreHotkey;      // "F8"
    SuperQuickRestoreHotkeyRun.Text = _appConfig.SuperQuickRestoreHotkey; // "F9"
    ShowHideWindowHotkeyRun.Text = _appConfig.ShowHideWindowHotkey;  // "Ctrl+Alt+D"
}
```

**调用时机**: 窗口加载时 (`MainWindow.xaml.cs:1623`)

### 配置变更流程

```mermaid
graph TD
    A[用户在设置窗口修改快捷键] --> B[点击保存]
    B --> C{验证快捷键}
    C -->|有空值| D[提示错误]
    C -->|有重复| E[提示重复]
    C -->|通过| F[保存到配置文件]
    F --> G{检测是否有变化}
    G -->|有变化| H[提示重启应用]
    G -->|无变化| I[显示保存成功]
    H --> J{用户选择}
    J -->|是| K[重启应用]
    J -->|否| L[稍后手动重启]
    K --> M[重新加载配置]
    M --> N[重新注册热键]
```

---

## 故障排查

### 常见问题

#### 1. 热键在游戏中不起作用

**原因**:
- 当前使用 Standard 模式
- 游戏拦截了热键

**解决方案**:
1. 打开设置窗口
2. 切换到"游戏模式"
3. 重启应用

#### 2. 热键注册失败

**原因**:
- 其他应用占用了相同的热键
- 系统快捷键冲突
- 安全软件拦截

**解决方案**:
1. 检查是否有其他应用使用了相同热键
2. 尝试更改为其他组合键
3. 如果使用 GameMode，尝试切换到 Standard
4. 检查安全软件是否拦截了键盘钩子

#### 3. 修改快捷键后不生效

**原因**: 未重启应用

**解决方案**: 保存设置后必须重启应用

#### 4. 提示"快捷键不能为空"

**原因**: 某个快捷键配置被清空了

**解决方案**:
1. 点击对应的"设置"按钮
2. 按下想要的组合键
3. 保存设置

#### 5. 提示"快捷键重复"

**原因**: 多个功能配置了相同的快捷键

**解决方案**:
1. 查看错误提示中列出的重复功能
2. 为其中一个功能重新配置快捷键
3. 确保每个快捷键唯一

### 调试技巧

#### 查看热键注册日志

```csharp
System.Diagnostics.Debug.WriteLine("[HOTKEY] 使用游戏模式 (低级键盘钩子)");
System.Diagnostics.Debug.WriteLine($"[HOTKEY] 注册成功: F5 (快速保存)");
System.Diagnostics.Debug.WriteLine($"[HOTKEY] 注册失败: F7 (极速保存) - 已被占用");
```

在 Visual Studio 的"输出"窗口中查看这些日志。

#### 测试热键

1. 启动应用
2. 查看状态栏的热键注册信息
3. 在不同应用中测试热键响应
4. 检查是否触发了正确的操作

---

## 开发参考

### 添加新的热键

如需添加新的全局热键，请按以下步骤操作：

#### 1. 在 AppConfig.cs 中添加属性

```csharp
public string NewFeatureHotkey { get; set; } = "F10";
```

#### 2. 在 MainWindow.xaml 中添加 UI 显示

```xaml
<TextBlock FontSize="10" Foreground="#666666" Margin="2">
    <Run Text="🆕 新功能: "/>
    <Run x:Name="NewFeatureHotkeyRun" Text="F10"/>
</TextBlock>
```

#### 3. 在 MainWindow.xaml.cs 中注册热键

```csharp
// 在 RegisterHotkeys() 方法中添加
var newFeatureHotkey = GlobalHotkeyService.ParseHotkeyString(_appConfig.NewFeatureHotkey);
if (newFeatureHotkey.HasValue)
{
    bool success = RegisterHotkeyUnified(hotkeyId++,
        newFeatureHotkey.Value.modifiers,
        newFeatureHotkey.Value.key,
        () => {
            Dispatcher.Invoke(() => {
                // 执行新功能的逻辑
                NewFeatureAction();
            });
        },
        "新功能");

    if (success)
        successHotkeys.Add($"{_appConfig.NewFeatureHotkey} (新功能)");
    else
        failedHotkeys.Add($"{_appConfig.NewFeatureHotkey} (新功能)");
}

// 在 UpdateHotkeyDisplay() 方法中添加
NewFeatureHotkeyRun.Text = _appConfig.NewFeatureHotkey;
```

#### 4. 在 SettingsWindow.xaml 中添加配置控件

```xaml
<TextBox x:Name="NewFeatureHotkeyTextBox" />
<Button Content="设置" Click="SetNewFeatureHotkeyButton_Click" />
```

#### 5. 在 SettingsWindow.xaml.cs 中添加配置逻辑

```csharp
// LoadSettings()
NewFeatureHotkeyTextBox.Text = _config.NewFeatureHotkey;

// SaveButton_Click()
_config.NewFeatureHotkey = NewFeatureHotkeyTextBox.Text;

// 添加到验证数组
var hotkeys = new (string Name, string Value)[]
{
    // ... existing hotkeys ...
    ("新功能", NewFeatureHotkeyTextBox.Text.Trim())
};

// 添加设置按钮处理
private void SetNewFeatureHotkeyButton_Click(object sender, RoutedEventArgs e)
{
    SetHotkey(NewFeatureHotkeyTextBox);
}
```

### 相关文件清单

#### 配置相关
- `src/DirectorySnapshot.App/AppConfig.cs` - 配置类定义
- `appsettings.json` - 配置持久化文件

#### UI 相关
- `src/DirectorySnapshot.App/MainWindow.xaml` - 主窗口 UI
- `src/DirectorySnapshot.App/MainWindow.xaml.cs` - 主窗口逻辑（注册、更新显示）
- `src/DirectorySnapshot.App/SettingsWindow.xaml` - 设置窗口 UI
- `src/DirectorySnapshot.App/SettingsWindow.xaml.cs` - 设置窗口逻辑（配置、验证）
- `src/DirectorySnapshot.App/HotkeyInputDialog.xaml[.cs]` - 热键输入对话框

#### 服务相关
- `src/DirectorySnapshot.App/Services/GlobalHotkeyService.cs` - 热键服务（Standard 模式）
- `src/DirectorySnapshot.App/Services/LowLevelHotkeyService.cs` - 低级键盘钩子服务（GameMode）

---

## 更新日志

### Version 2.0 (2025-10-02)

#### 重大变更
- ✅ **更新默认快捷键**: 改用 F5-F9 功能键，避免与常用应用冲突
  - 快速保存: `Ctrl+Alt+S` → `F5`
  - 极速保存: `Ctrl+Shift+S` → `F7`
  - 快速恢复: `Ctrl+Alt+R` → `F8`
  - 极速恢复: `Ctrl+Shift+R` → `F9`
  - 显示/隐藏窗口: 保持 `Ctrl+Alt+D`

- ✅ **完善 UI 显示**: 在主窗口添加"显示/隐藏窗口"快捷键提示
  - 添加 `ShowHideWindowHotkeyRun` UI 元素
  - 更新 `UpdateHotkeyDisplay()` 方法

- ✅ **增强验证机制**: 添加快捷键配置验证
  - 空值检查：确保所有快捷键都已配置
  - 重复检查：防止多个功能使用相同快捷键
  - 详细的错误提示信息

- ✅ **完善文档**: 全面更新快捷键配置指南
  - 添加设计理念说明
  - 添加使用示例
  - 添加故障排查指南
  - 添加开发参考

### Version 1.0 (2025-10-02)

- 初始审计报告
- 基础配置说明
- 架构设计文档

---

## 附录

### 推荐快捷键组合

如果默认快捷键冲突，推荐以下替代方案：

#### 方案 A: Alt + 功能键
- 快速保存: `Alt+F5`
- 极速保存: `Alt+F7`
- 快速恢复: `Alt+F8`
- 极速恢复: `Alt+F9`

#### 方案 B: Ctrl + 数字键
- 快速保存: `Ctrl+1`
- 极速保存: `Ctrl+2`
- 快速恢复: `Ctrl+3`
- 极速恢复: `Ctrl+4`

#### 方案 C: 小键盘
- 快速保存: `NumPad1`
- 极速保存: `NumPad2`
- 快速恢复: `NumPad3`
- 极速恢复: `NumPad4`

### 与游戏常见快捷键的兼容性

| 游戏 | F5 | F7 | F8 | F9 | 兼容性 |
|------|----|----|----|----|--------|
| **主流 FPS 游戏** | 通常无冲突 | 通常无冲突 | 通常无冲突 | 通常无冲突 | ✅ 良好 |
| **MOBA 游戏** | 可能用于购买装备 | 通常无冲突 | 通常无冲突 | 通常无冲突 | ⚠️ 需注意 F5 |
| **策略游戏** | 可能用于快速存档 | 通常无冲突 | 可能用于快速读档 | 通常无冲突 | ⚠️ 需注意 F5/F8 |
| **RPG 游戏** | 通常无冲突 | 通常无冲突 | 通常无冲突 | 通常无冲突 | ✅ 良好 |

> 💡 **提示**: 如果与特定游戏冲突，可以在设置中为该游戏单独配置快捷键

---

## 许可证

本文档遵循项目许可证。详见 LICENSE 文件。

## 联系方式

如有问题或建议，请通过以下方式联系：

- 项目 Issues: [GitHub Issues](https://github.com/your-repo/issues)
- 文档贡献: 欢迎提交 Pull Request

---

**文档结束**
