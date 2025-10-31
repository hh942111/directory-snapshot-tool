# 语音提示功能审计报告

> 文档生成时间: 2025-10-02
> 审计目的: 检查系统中语音提示功能的使用位置、配置管理和存在的问题

## 目录

- [执行摘要](#执行摘要)
- [语音功能概述](#语音功能概述)
- [配置架构](#配置架构)
- [使用位置分析](#使用位置分析)
- [发现的问题](#发现的问题)
- [改进建议](#改进建议)
- [技术实现](#技术实现)

---

## 执行摘要

### 审计发现

- ✅ **支持的格式**: WAV, MP3, M4A
- ✅ **配置可选**: 所有语音都可以禁用或自定义
- ⚠️ **配置混乱**: 存在新旧两套配置系统
- ❌ **文件验证缺失**: 未对外部语音文件进行有效性验证
- ❌ **文件管理缺失**: 外部文件未纳入系统管理

### 总体评价

**整体状态**: ⚠️ **需要改进**

系统的语音功能基本可用，但存在配置架构不一致、文件管理缺失等问题，建议进行重构和完善。

---

## 语音功能概述

DirectorySnapshot 在以下场景会播放语音提示：

### 1. 保存快照成功
- **触发场景**:
  - 快速保存（带对话框）成功后
  - 极速保存（直接保存）成功后
- **配置项**:
  - `PlaySaveSuccessSound` (bool) - 是否播放
  - `SaveSuccessSoundPath` (string) - 语音文件路径
- **默认行为**: 播放系统默认声音

### 2. 恢复快照成功
- **触发场景**:
  - 快速恢复（带对话框）成功后
  - 极速恢复（直接恢复）成功后
  - 通过UI恢复成功后
- **配置项**:
  - `PlayRestoreSuccessSound` (bool) - 是否播放
  - `RestoreSuccessSoundPath` (string) - 语音文件路径
- **默认行为**: 播放系统默认声音

### 3. 通知窗口显示（已废弃但仍在使用）
- **触发场景**: 显示任何通知窗口时
- **配置项**:
  - `NotificationPlaySound` (bool) - 是否播放
  - `NotificationSoundPath` (string) - 语音文件路径 ⚠️ **已标记为废弃**
- **默认行为**: 播放系统默认声音
- **问题**: 标记为废弃但代码仍在使用

---

## 配置架构

### 当前配置 (AppConfig.cs)

```csharp
// 旧的通用通知语音配置（已废弃但仍在使用）
public string NotificationSoundPath { get; set; } = ""; // ⚠️ 已废弃，保留用于兼容
public bool NotificationPlaySound { get; set; } = true;

// 新的独立成功通知语音设置
public string SaveSuccessSoundPath { get; set; } = ""; // 保存成功语音，空表示使用系统默认声音
public string RestoreSuccessSoundPath { get; set; } = ""; // 恢复成功语音，空表示使用系统默认声音
public bool PlaySaveSuccessSound { get; set; } = true; // 是否播放保存成功语音
public bool PlayRestoreSuccessSound { get; set; } = true; // 是否播放恢复成功语音
```

### 配置值说明

| 配置项 | 类型 | 默认值 | 说明 |
|--------|------|--------|------|
| **NotificationSoundPath** | string | "" | ⚠️ 已废弃，通知窗口语音路径 |
| **NotificationPlaySound** | bool | true | ⚠️ 旧配置，是否播放通知声音 |
| **SaveSuccessSoundPath** | string | "" | 保存成功语音文件路径（空=系统默认） |
| **PlaySaveSuccessSound** | bool | true | 是否播放保存成功语音 |
| **RestoreSuccessSoundPath** | string | "" | 恢复成功语音文件路径（空=系统默认） |
| **PlayRestoreSuccessSound** | bool | true | 是否播放恢复成功语音 |

### 配置值含义

**路径配置 (xxxSoundPath)**:
- **空字符串 `""`**: 使用系统默认声音 (SystemSounds.Asterisk)
- **有效路径**: 播放指定的音频文件
- **无效路径**: 回退到系统默认声音（无错误提示）
- **"DISABLED"**: 在设置UI中用于表示禁用状态

**开关配置 (PlayxxxSound)**:
- **true**: 播放语音
- **false**: 完全禁用，不播放任何声音

---

## 使用位置分析

### 保存快照成功语音

#### 位置 1: QuickSaveSnapshot() - 极速保存
**文件**: `MainWindow.xaml.cs:1975-1979`

```csharp
// 播放保存成功语音
if (_appConfig.PlaySaveSuccessSound)
{
    Helpers.AudioHelper.PlayNotificationSound(_appConfig.SaveSuccessSoundPath);
}
```

**触发条件**: 极速保存成功
**配置使用**: ✅ 正确使用新配置
**问题**: 无

---

#### 位置 2: CreateSnapshotAsync() - 带进度的保存
**文件**: `MainWindow.xaml.cs:2533-2537`

```csharp
// 播放保存成功语音
if (_appConfig.PlaySaveSuccessSound)
{
    Helpers.AudioHelper.PlayNotificationSound(_appConfig.SaveSuccessSoundPath);
}
```

**触发条件**: 通过对话框保存快照成功
**配置使用**: ✅ 正确使用新配置
**问题**: 无

---

### 恢复快照成功语音

#### 位置 1: RestoreSnapshotWithOptions() - 通用恢复
**文件**: `MainWindow.xaml.cs:714-718`

```csharp
// 播放恢复成功语音
if (_appConfig.PlayRestoreSuccessSound)
{
    Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
}
```

**触发条件**: 恢复快照成功（UI操作）
**配置使用**: ✅ 正确使用新配置
**问题**: 无

---

#### 位置 2: RestoreSnapshotAsync() - 带进度的恢复
**文件**: `MainWindow.xaml.cs:924-928`

```csharp
// 播放恢复成功语音
if (_appConfig.PlayRestoreSuccessSound)
{
    Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
}
```

**触发条件**: 通过对话框恢复快照成功
**配置使用**: ✅ 正确使用新配置
**问题**: 无

---

#### 位置 3: QuickRestoreSnapshot() - 极速恢复
**文件**: `MainWindow.xaml.cs:2203-2207`

```csharp
// 播放恢复成功语音
if (_appConfig.PlayRestoreSuccessSound)
{
    Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
}
```

**触发条件**: 极速恢复成功
**配置使用**: ✅ 正确使用新配置
**问题**: 无

---

### 通知窗口语音

#### 位置: NotificationWindow.ShowNotification()
**文件**: `NotificationWindow.xaml.cs:233-250`

```csharp
public static void ShowNotification(string title, string message)
{
    // 从配置读取设置
    var config = AppConfig.Load();
    var soundPath = config.NotificationSoundPath;  // ⚠️ 使用已废弃的配置
    var playSound = config.NotificationPlaySound;

    var notification = new NotificationWindow(title, message, position, 3, soundPath);
    if (playSound)
    {
        notification.PlayNotificationSound();
    }
    notification.Show();
}
```

**触发条件**: 显示任何通知窗口
**配置使用**: ❌ 使用已废弃的配置 `NotificationSoundPath`
**问题**:
- 配置标记为废弃但仍在使用
- 与新的独立配置不一致
- 可能导致用户困惑

---

## 发现的问题

### 问题 1: 配置架构不一致 🔴 严重

**描述**: 存在新旧两套语音配置系统

**详细说明**:
- **旧系统**: `NotificationSoundPath` + `NotificationPlaySound`
  - 用途: 通知窗口语音
  - 状态: 标记为"已废弃，保留用于兼容"
  - 实际: 仍在 `NotificationWindow.xaml.cs` 中使用

- **新系统**: 独立的保存/恢复语音配置
  - 用途: 保存成功和恢复成功语音
  - 状态: 正在使用
  - 优势: 更细粒度的控制

**影响**:
- 配置混乱，难以理解
- 用户可能不知道应该配置哪个
- 维护困难

**建议**:
1. 完全废弃旧配置，删除 `NotificationSoundPath` 和 `NotificationPlaySound`
2. 统一使用新的独立配置
3. 或者保留旧配置但作为通知窗口的独立配置（不标记为废弃）

---

### 问题 2: 外部文件验证缺失 🔴 严重

**描述**: 用户配置的外部语音文件未进行有效性验证

**当前行为**:
```csharp
// AudioHelper.cs:26-31
if (!File.Exists(soundPath))
{
    SystemSounds.Asterisk.Play();  // 静默回退到系统声音
    return;
}
```

**问题**:
1. **设置时不验证**: 用户在设置窗口选择文件后，系统不验证文件是否可用
2. **运行时静默失败**: 文件不存在时静默回退，用户不知道配置失败
3. **格式未验证**: 只在播放时检查扩展名，设置时不验证
4. **文件移动/删除**: 用户移动或删除文件后，系统不会提醒

**影响**:
- 用户以为配置成功，但实际播放的是系统默认声音
- 难以排查问题
- 用户体验差

**建议**:
1. 设置时验证文件存在性和格式
2. 提供文件预览/测试功能（已有，但需要改进）
3. 配置保存时检查文件可访问性
4. 应用启动时检查配置的文件是否仍然存在

---

### 问题 3: 外部文件管理缺失 🟡 中等

**描述**: 外部语音文件未纳入系统管理

**当前行为**:
- 用户可以选择任何位置的音频文件
- 文件路径直接存储在配置中
- 系统不复制或管理这些文件

**潜在问题**:
1. **文件移动**: 用户移动文件后配置失效
2. **文件删除**: 用户删除文件后配置失效
3. **路径失效**: 外部驱动器路径可能失效（如U盘）
4. **配置迁移**: 迁移配置到其他机器时，文件路径可能无效
5. **相对路径**: 不支持相对路径，不便于配置共享

**建议**:
1. 提供"导入"功能，将外部文件复制到应用数据目录
2. 支持相对路径（相对于应用目录或数据目录）
3. 提供内置语音库供用户选择
4. 启动时检查文件有效性，提示用户重新配置

---

### 问题 4: 设置界面验证不足 🟡 中等

**描述**: 设置窗口的验证逻辑不完整

**当前实现** (`SettingsWindow.xaml.cs:609-635`):

```csharp
private void TestSaveSoundButton_Click(object sender, RoutedEventArgs e)
{
    var soundPath = SaveSuccessSoundPathTextBox.Text.Trim();

    if (string.IsNullOrWhiteSpace(soundPath))
    {
        // 测试系统默认声音
        Helpers.AudioHelper.PlayNotificationSound("");
        MessageBox.Show("正在播放系统默认声音", "测试保存成功声音");
    }
    else if (!File.Exists(soundPath))
    {
        MessageBox.Show("声音文件不存在！", "错误"); // ✅ 有验证
    }
    else
    {
        var extension = Path.GetExtension(soundPath).ToLower();
        if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
        {
            MessageBox.Show("仅支持 WAV、MP3 和 M4A 格式！", "错误"); // ✅ 有验证
        }
        else
        {
            Helpers.AudioHelper.PlayNotificationSound(soundPath);
        }
    }
}
```

**缺少的验证**:
1. **保存时验证**: `SaveButton_Click()` 没有验证语音文件配置
2. **格式验证**: 只在测试时验证，保存时不验证
3. **文件权限**: 未检查文件是否可读
4. **文件大小**: 未限制文件大小，可能导致内存问题

**建议**:
在 `ValidateSettings()` 方法中添加语音文件验证逻辑

---

### 问题 5: 重复播放风险 🟢 轻微

**描述**: 可能出现语音重复播放的情况

**场景**:
```csharp
// MainWindow.xaml.cs:712
NotificationWindow.ShowNotification("快照恢复成功", $"已恢复: {snapshot.Title}");

// MainWindow.xaml.cs:715-718
if (_appConfig.PlayRestoreSuccessSound)
{
    Helpers.AudioHelper.PlayNotificationSound(_appConfig.RestoreSuccessSoundPath);
}
```

**问题分析**:
- 通知窗口自己会播放语音（使用 `NotificationSoundPath`）
- 恢复成功后又播放一次语音（使用 `RestoreSuccessSoundPath`）
- 如果两个配置都启用，会播放两次声音

**当前缓解措施**:
- 旧配置 `NotificationSoundPath` 默认为空字符串
- 如果用户没有单独配置，只会播放一次

**建议**:
1. 明确职责：通知窗口不播放语音，由调用方控制
2. 或者：移除手动播放代码，完全由通知窗口负责

---

### 问题 6: 无文档说明 🟢 轻微

**描述**: 缺少用户文档和开发文档

**缺少的内容**:
1. 用户指南：如何配置语音、支持的格式、推荐设置
2. 开发文档：如何添加新的语音提示点
3. 故障排查：语音不播放时如何诊断

**建议**:
创建 `docs/user/audio-notifications.md` 用户指南

---

## 改进建议

### 优先级 1: 统一配置架构 🔴

**目标**: 消除配置混乱，建立清晰的配置体系

**方案 A: 完全移除旧配置（推荐）**

```csharp
// AppConfig.cs - 移除旧配置
// ❌ 删除
// public string NotificationSoundPath { get; set; } = "";
// public bool NotificationPlaySound { get; set; } = true;

// ✅ 保留新配置
public string SaveSuccessSoundPath { get; set; } = "";
public bool PlaySaveSuccessSound { get; set; } = true;
public string RestoreSuccessSoundPath { get; set; } = "";
public bool PlayRestoreSuccessSound { get; set; } = true;
```

```csharp
// NotificationWindow.xaml.cs - 移除语音播放逻辑
public static void ShowNotification(string title, string message)
{
    // ❌ 删除语音播放代码
    // var soundPath = config.NotificationSoundPath;
    // var playSound = config.NotificationPlaySound;

    var notification = new NotificationWindow(title, message, position, 3, "");
    // ✅ 不播放语音，由调用方控制
    notification.Show();
}
```

**方案 B: 保留旧配置作为通用通知语音**

```csharp
// AppConfig.cs - 重命名并明确用途
public string GeneralNotificationSoundPath { get; set; } = ""; // 通用通知语音（非成功类）
public bool PlayGeneralNotificationSound { get; set; } = true;

public string SaveSuccessSoundPath { get; set; } = "";
public bool PlaySaveSuccessSound { get; set; } = true;
public string RestoreSuccessSoundPath { get; set; } = "";
public bool PlayRestoreSuccessSound { get; set; } = true;
```

**推荐**: 方案 A，简化配置

---

### 优先级 2: 添加文件验证 🔴

**实现位置**: `SettingsWindow.xaml.cs:ValidateSettings()`

```csharp
private bool ValidateSettings()
{
    // ... 现有验证代码 ...

    // 验证语音文件配置
    var audioFiles = new (string Name, string Path, bool Enabled)[]
    {
        ("保存成功语音", SaveSuccessSoundPathTextBox.Text.Trim(), true),
        ("恢复成功语音", RestoreSuccessSoundPathTextBox.Text.Trim(), true)
    };

    foreach (var (name, path, enabled) in audioFiles)
    {
        // 跳过禁用的语音
        if (path == "DISABLED") continue;

        // 空路径表示使用系统默认声音，允许
        if (string.IsNullOrWhiteSpace(path)) continue;

        // 验证文件存在
        if (!File.Exists(path))
        {
            var result = MessageBox.Show(
                $"{name}文件不存在：\n{path}\n\n是否继续保存配置？（将使用系统默认声音）",
                "语音文件缺失",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.No)
                return false;

            continue;
        }

        // 验证文件格式
        var extension = Path.GetExtension(path).ToLower();
        if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
        {
            MessageBox.Show(
                $"{name}格式不支持：{extension}\n\n仅支持 WAV、MP3 和 M4A 格式。",
                "语音格式错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return false;
        }

        // 验证文件可读性
        try
        {
            using (var fs = File.OpenRead(path))
            {
                // 文件可读
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"{name}无法读取：\n{ex.Message}",
                "文件访问错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return false;
        }
    }

    return true;
}
```

---

### 优先级 3: 实现文件管理 🟡

**目标**: 将外部语音文件纳入系统管理

#### 3.1 创建语音资源目录

```csharp
// AppConfig.cs 添加方法
public static string GetAudioResourcesPath()
{
    var path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DirectorySnapshot",
        "Audio");

    if (!Directory.Exists(path))
        Directory.CreateDirectory(path);

    return path;
}
```

#### 3.2 添加导入功能

```csharp
// SettingsWindow.xaml.cs 添加方法
private void ImportSaveSoundButton_Click(object sender, RoutedEventArgs e)
{
    var openFileDialog = new Microsoft.Win32.OpenFileDialog
    {
        Title = "选择保存成功声音文件",
        Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a",
        FilterIndex = 1
    };

    if (openFileDialog.ShowDialog() == true)
    {
        var sourceFile = openFileDialog.FileName;

        // 复制到应用数据目录
        var audioDir = AppConfig.GetAudioResourcesPath();
        var fileName = Path.GetFileName(sourceFile);
        var targetFile = Path.Combine(audioDir, $"save_success_{fileName}");

        try
        {
            File.Copy(sourceFile, targetFile, overwrite: true);
            SaveSuccessSoundPathTextBox.Text = targetFile;
            MessageBox.Show($"语音文件已导入到：\n{targetFile}", "导入成功");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"导入失败：{ex.Message}", "错误");
        }
    }
}
```

#### 3.3 启动时验证

```csharp
// MainWindow.xaml.cs 构造函数中添加
private void ValidateAudioFiles()
{
    var issues = new List<string>();

    // 检查保存成功语音
    if (_appConfig.PlaySaveSuccessSound &&
        !string.IsNullOrEmpty(_appConfig.SaveSuccessSoundPath) &&
        _appConfig.SaveSuccessSoundPath != "DISABLED")
    {
        if (!File.Exists(_appConfig.SaveSuccessSoundPath))
        {
            issues.Add($"保存成功语音文件缺失：{_appConfig.SaveSuccessSoundPath}");
            _appConfig.SaveSuccessSoundPath = ""; // 回退到系统默认
        }
    }

    // 检查恢复成功语音
    if (_appConfig.PlayRestoreSuccessSound &&
        !string.IsNullOrEmpty(_appConfig.RestoreSuccessSoundPath) &&
        _appConfig.RestoreSuccessSoundPath != "DISABLED")
    {
        if (!File.Exists(_appConfig.RestoreSuccessSoundPath))
        {
            issues.Add($"恢复成功语音文件缺失：{_appConfig.RestoreSuccessSoundPath}");
            _appConfig.RestoreSuccessSoundPath = ""; // 回退到系统默认
        }
    }

    if (issues.Any())
    {
        var message = "检测到以下语音配置问题：\n\n" +
                      string.Join("\n", issues) +
                      "\n\n已自动回退到系统默认声音。";
        MessageBox.Show(message, "语音配置警告", MessageBoxButton.OK, MessageBoxImage.Warning);
        _appConfig.Save();
    }
}
```

---

### 优先级 4: 提供内置语音库 🟢

**目标**: 为用户提供开箱即用的语音选项

#### 实现方案

1. **内置语音资源**:
   - 将常用语音文件嵌入到程序资源中
   - 提供多种风格：简洁、友好、专业

2. **UI 改进**:
   - 添加"选择内置语音"下拉框
   - 预置选项：系统默认、简洁提示音、成功提示音等

3. **资源管理**:
   ```csharp
   public enum BuiltInSound
   {
       SystemDefault,
       SimpleBeep,
       SuccessChime,
       Notification,
       Custom
   }
   ```

---

## 技术实现

### AudioHelper.PlayNotificationSound()

**位置**: `Helpers/AudioHelper.cs:15-81`

**功能**: 播放通知声音，支持 WAV、MP3、M4A 格式

**实现逻辑**:

```csharp
public static void PlayNotificationSound(string soundPath)
{
    try
    {
        // 1. 空路径 → 系统默认声音
        if (string.IsNullOrWhiteSpace(soundPath))
        {
            SystemSounds.Asterisk.Play();
            return;
        }

        // 2. 文件不存在 → 系统默认声音（静默回退）
        if (!File.Exists(soundPath))
        {
            SystemSounds.Asterisk.Play();
            return;
        }

        var extension = Path.GetExtension(soundPath).ToLower();

        // 3. WAV文件 → SoundPlayer
        if (extension == ".wav")
        {
            using (var player = new SoundPlayer(soundPath))
            {
                player.Play();
            }
        }
        // 4. MP3/M4A文件 → MediaPlayer + 3秒定时器
        else if (extension == ".mp3" || extension == ".m4a")
        {
            var mediaPlayer = new MediaPlayer();
            mediaPlayer.Open(new Uri(soundPath, UriKind.Absolute));
            mediaPlayer.Play();

            // 创建定时器，3秒后停止播放
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            timer.Tick += (s, e) =>
            {
                timer.Stop();
                mediaPlayer.Stop();
                mediaPlayer.Close();
            };
            timer.Start();
        }
        // 5. 不支持的格式 → 系统默认声音
        else
        {
            SystemSounds.Asterisk.Play();
        }
    }
    catch
    {
        // 6. 播放失败 → 系统默认声音
        try
        {
            SystemSounds.Asterisk.Play();
        }
        catch
        {
            // 静默处理
        }
    }
}
```

**特点**:
- ✅ 容错性强：任何错误都回退到系统声音
- ✅ 格式支持广泛：WAV、MP3、M4A
- ✅ 防止长时间播放：MP3/M4A 最多播放 3 秒
- ⚠️ 静默失败：文件不存在时不提示错误

---

### 配置持久化

**格式**: JSON

**示例** (`appsettings.json`):

```json
{
  "SaveSuccessSoundPath": "",
  "PlaySaveSuccessSound": true,
  "RestoreSuccessSoundPath": "C:\\Users\\user\\Music\\success.mp3",
  "PlayRestoreSuccessSound": true,
  "NotificationSoundPath": "",
  "NotificationPlaySound": true
}
```

**加载**: `AppConfig.Load()`
**保存**: `AppConfig.Save()`

---

## 测试建议

### 单元测试

```csharp
[TestClass]
public class AudioHelperTests
{
    [TestMethod]
    public void PlayNotificationSound_WithEmptyPath_PlaysSystemSound()
    {
        // Arrange & Act
        AudioHelper.PlayNotificationSound("");

        // Assert: Should not throw, should play system sound
    }

    [TestMethod]
    public void PlayNotificationSound_WithNonExistentFile_PlaysSystemSound()
    {
        // Arrange
        var path = "C:\\non_existent_file.wav";

        // Act
        AudioHelper.PlayNotificationSound(path);

        // Assert: Should not throw, should play system sound
    }

    [TestMethod]
    public void PlayNotificationSound_WithValidWavFile_PlaysFile()
    {
        // Arrange
        var testWavPath = CreateTestWavFile();

        // Act
        AudioHelper.PlayNotificationSound(testWavPath);

        // Assert: Should play without error
    }
}
```

### 集成测试

1. **配置保存测试**: 验证配置正确保存到文件
2. **配置加载测试**: 验证配置正确从文件加载
3. **文件验证测试**: 验证设置窗口的文件验证逻辑
4. **播放测试**: 验证各种场景下语音正确播放

---

## 总结

### 现状评估

| 方面 | 评价 | 说明 |
|------|------|------|
| **功能完整性** | ⭐⭐⭐⭐☆ | 基本功能齐全，支持多种格式 |
| **配置管理** | ⭐⭐☆☆☆ | 配置混乱，新旧两套系统 |
| **文件管理** | ⭐☆☆☆☆ | 缺乏文件验证和管理 |
| **用户体验** | ⭐⭐⭐☆☆ | 可用但不够友好 |
| **代码质量** | ⭐⭐⭐☆☆ | 逻辑清晰但需重构 |
| **文档完整性** | ⭐☆☆☆☆ | 缺少文档 |

### 优先改进项

1. 🔴 **统一配置架构** - 消除新旧配置混乱
2. 🔴 **添加文件验证** - 提升配置可靠性
3. 🟡 **实现文件管理** - 改善用户体验
4. 🟢 **提供内置语音** - 降低配置门槛
5. 🟢 **完善文档** - 帮助用户使用

### 推荐实施顺序

**Phase 1** (立即执行):
1. 统一配置架构
2. 添加文件验证

**Phase 2** (短期):
3. 实现文件管理
4. 启动时验证音频文件

**Phase 3** (中期):
5. 提供内置语音库
6. 完善用户文档

---

## 附录

### 相关文件清单

**核心实现**:
- `src/DirectorySnapshot.App/Helpers/AudioHelper.cs` - 语音播放核心逻辑
- `src/DirectorySnapshot.App/AppConfig.cs` - 配置定义
- `src/DirectorySnapshot.App/NotificationWindow.xaml.cs` - 通知窗口（含语音）

**使用位置**:
- `src/DirectorySnapshot.App/MainWindow.xaml.cs` - 5处语音播放调用
- `src/DirectorySnapshot.App/SettingsWindow.xaml.cs` - 语音配置界面

**配置文件**:
- `appsettings.json` - 配置持久化

### 支持的音频格式

| 格式 | 扩展名 | 实现方式 | 限制 |
|------|--------|----------|------|
| **WAV** | .wav | SoundPlayer | 无 |
| **MP3** | .mp3 | MediaPlayer | 最多3秒 |
| **M4A** | .m4a | MediaPlayer | 最多3秒 |

### 系统默认声音

使用 `SystemSounds.Asterisk` (系统星号提示音)

---

**文档结束**
