# 语音功能改进详细计划

> 创建时间: 2025-10-02
> 状态: 实施中

## 改进目标

1. **统一配置架构** - 移除旧的废弃配置，消除混乱
2. **添加文件验证** - 提升配置可靠性和用户体验
3. **实现文件管理** - 将外部文件纳入系统管理
4. **启动时验证** - 确保配置的文件始终有效

---

## Phase 1: 统一配置架构 + 添加文件验证

### 任务 1.1: 从 AppConfig.cs 删除旧的语音配置

**文件**: `src/DirectorySnapshot.App/AppConfig.cs`

**需要删除的配置**:
```csharp
// Line 39-40 (待删除)
public string NotificationSoundPath { get; set; } = ""; // 空表示使用系统默认声音（已废弃，保留用于兼容）
public bool NotificationPlaySound { get; set; } = true;
```

**保留的配置**:
```csharp
// Line 42-46 (保留)
// 独立的成功通知语音设置
public string SaveSuccessSoundPath { get; set; } = ""; // 保存成功语音，空表示使用系统默认声音
public string RestoreSuccessSoundPath { get; set; } = ""; // 恢复成功语音，空表示使用系统默认声音
public bool PlaySaveSuccessSound { get; set; } = true; // 是否播放保存成功语音
public bool PlayRestoreSuccessSound { get; set; } = true; // 是否播放恢复成功语音
```

**影响**:
- 移除混乱的配置
- 简化配置管理
- 可能影响现有配置文件（需要迁移逻辑）

---

### 任务 1.2: 修改 NotificationWindow.xaml.cs 移除语音播放逻辑

**文件**: `src/DirectorySnapshot.App/NotificationWindow.xaml.cs`

**当前实现** (Lines 233-250):
```csharp
public static void ShowNotification(string title, string message)
{
    System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        // 从配置读取设置
        var config = AppConfig.Load();
        var position = (NotificationPosition)config.NotificationPosition;
        var soundPath = config.NotificationSoundPath;  // ❌ 删除
        var playSound = config.NotificationPlaySound;   // ❌ 删除

        var notification = new NotificationWindow(title, message, position, 3, soundPath);
        if (playSound)  // ❌ 删除
        {
            notification.PlayNotificationSound();  // ❌ 删除
        }
        notification.Show();
    });
}
```

**修改为**:
```csharp
public static void ShowNotification(string title, string message)
{
    System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        // 从配置读取设置
        var config = AppConfig.Load();
        var position = (NotificationPosition)config.NotificationPosition;

        // 不再播放语音，由调用方控制
        var notification = new NotificationWindow(title, message, position, 3, "");
        notification.Show();
    });
}
```

**同时修改** (Lines 255-269):
```csharp
public static void ShowNotification(string title, string message, NotificationPosition position, int displayDurationSeconds, bool playSound)
{
    System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        var config = AppConfig.Load();
        var soundPath = config.NotificationSoundPath;  // ❌ 删除这行

        var notification = new NotificationWindow(title, message, position, displayDurationSeconds, "");
        if (playSound)
        {
            notification.PlayNotificationSound();
        }
        notification.Show();
    });
}
```

**修改为**:
```csharp
public static void ShowNotification(string title, string message, NotificationPosition position, int displayDurationSeconds, bool playSound)
{
    System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        // 不播放语音，由调用方控制
        var notification = new NotificationWindow(title, message, position, displayDurationSeconds, "");
        // 移除语音播放逻辑
        notification.Show();
    });
}
```

**简化构造函数** (可选):
由于不再使用 soundPath 参数，可以考虑简化构造函数，移除 soundPath 参数。

---

### 任务 1.3: 修改 SettingsWindow.xaml.cs 移除旧配置的加载和保存

**文件**: `src/DirectorySnapshot.App/SettingsWindow.xaml.cs`

**需要删除的代码段**:

1. **LoadSettings() 中删除** (Lines 90-107):
```csharp
// ❌ 删除这段代码
// 加载新的独立语音配置
if (!_config.PlaySaveSuccessSound)
{
    SaveSuccessSoundPathTextBox.Text = "DISABLED";
}
else
{
    SaveSuccessSoundPathTextBox.Text = _config.SaveSuccessSoundPath;
}

if (!_config.PlayRestoreSuccessSound)
{
    RestoreSuccessSoundPathTextBox.Text = "DISABLED";
}
else
{
    RestoreSuccessSoundPathTextBox.Text = _config.RestoreSuccessSoundPath;
}
```

**保留并使用新的加载逻辑**:
```csharp
// ✅ 保留并简化
// 加载独立语音配置
SaveSuccessSoundPathTextBox.Text = !_config.PlaySaveSuccessSound ? "DISABLED" : _config.SaveSuccessSoundPath;
RestoreSuccessSoundPathTextBox.Text = !_config.PlayRestoreSuccessSound ? "DISABLED" : _config.RestoreSuccessSoundPath;
```

2. **SaveButton_Click() 中删除** (Lines 382-408):
保留新的语音配置保存逻辑，确保没有引用旧的 NotificationSoundPath。

---

### 任务 1.4-1.6: 在 ValidateSettings() 添加语音文件验证

**文件**: `src/DirectorySnapshot.App/SettingsWindow.xaml.cs`

**位置**: ValidateSettings() 方法末尾，return true 之前

**添加的验证代码**:

```csharp
// 验证语音文件配置
var audioFiles = new (string Name, string Path, bool IsEnabled)[]
{
    ("保存成功语音", SaveSuccessSoundPathTextBox.Text.Trim(),
        SaveSuccessSoundPathTextBox.Text.Trim() != "DISABLED"),
    ("恢复成功语音", RestoreSuccessSoundPathTextBox.Text.Trim(),
        RestoreSuccessSoundPathTextBox.Text.Trim() != "DISABLED")
};

foreach (var (name, path, isEnabled) in audioFiles)
{
    // 跳过禁用的语音
    if (!isEnabled || path == "DISABLED")
        continue;

    // 空路径表示使用系统默认声音，允许
    if (string.IsNullOrWhiteSpace(path))
        continue;

    // 任务 1.4: 验证文件存在性
    if (!File.Exists(path))
    {
        var result = System.Windows.MessageBox.Show(
            $"【{name}】文件不存在：\n\n{path}\n\n" +
            "是否继续保存配置？（将使用系统默认声音）",
            "语音文件缺失",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result == MessageBoxResult.No)
            return false;

        // 用户选择继续，跳到下一个文件
        continue;
    }

    // 任务 1.5: 验证文件格式
    var extension = Path.GetExtension(path).ToLower();
    if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
    {
        System.Windows.MessageBox.Show(
            $"【{name}】格式不支持：{extension}\n\n" +
            "仅支持以下格式：\n" +
            "• WAV (.wav)\n" +
            "• MP3 (.mp3)\n" +
            "• M4A (.m4a)\n\n" +
            "请选择正确格式的音频文件。",
            "语音格式错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        return false;
    }

    // 任务 1.6: 验证文件可读性
    try
    {
        using (var fs = File.OpenRead(path))
        {
            // 尝试读取文件头，验证文件可读
            var buffer = new byte[Math.Min(1024, fs.Length)];
            fs.Read(buffer, 0, buffer.Length);
        }
    }
    catch (UnauthorizedAccessException)
    {
        System.Windows.MessageBox.Show(
            $"【{name}】无访问权限：\n\n{path}\n\n" +
            "请检查文件权限设置。",
            "文件访问错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        return false;
    }
    catch (Exception ex)
    {
        System.Windows.MessageBox.Show(
            $"【{name}】无法读取：\n\n{path}\n\n" +
            $"错误信息：{ex.Message}",
            "文件读取错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        return false;
    }
}
```

---

## Phase 2: 实现文件管理 + 启动验证

### 任务 2.1: 在 AppConfig.cs 添加 GetAudioResourcesPath() 方法

**文件**: `src/DirectorySnapshot.App/AppConfig.cs`

**添加的方法** (在类的末尾):

```csharp
/// <summary>
/// 获取音频资源存储路径
/// </summary>
/// <returns>音频资源目录的完整路径</returns>
public static string GetAudioResourcesPath()
{
    var path = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DirectorySnapshot",
        "Audio");

    // 确保目录存在
    if (!Directory.Exists(path))
    {
        Directory.CreateDirectory(path);
    }

    return path;
}

/// <summary>
/// 检查音频文件路径是否有效
/// </summary>
/// <param name="soundPath">音频文件路径</param>
/// <returns>文件是否存在且格式有效</returns>
public static bool IsAudioFileValid(string soundPath)
{
    // 空路径或DISABLED表示使用系统默认声音，视为有效
    if (string.IsNullOrWhiteSpace(soundPath) || soundPath == "DISABLED")
        return true;

    // 检查文件是否存在
    if (!File.Exists(soundPath))
        return false;

    // 检查文件格式
    var extension = Path.GetExtension(soundPath).ToLower();
    return extension == ".wav" || extension == ".mp3" || extension == ".m4a";
}
```

---

### 任务 2.2-2.3: 在 SettingsWindow 添加导入功能

#### 任务 2.2: 修改 SettingsWindow.xaml 添加导入按钮

**文件**: `src/DirectorySnapshot.App/SettingsWindow.xaml`

**需要修改的区域**: Lines 506-551 (保存成功语音设置)

**当前结构**:
```xaml
<Label Content="保存成功语音" FontWeight="Bold" Margin="0,0,0,5"/>
<Grid>
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*"/>
        <ColumnDefinition Width="Auto"/>
        <ColumnDefinition Width="Auto"/>
        <ColumnDefinition Width="Auto"/>
    </Grid.ColumnDefinitions>

    <TextBox x:Name="SaveSuccessSoundPathTextBox" Grid.Column="0" ... />
    <Button Content="浏览" Grid.Column="1" ... Click="BrowseSaveSoundButton_Click"/>
    <Button Content="测试" Grid.Column="2" ... Click="TestSaveSoundButton_Click"/>
    <Button Content="禁用" Grid.Column="3" ... Click="ClearSaveSoundButton_Click"/>
</Grid>
```

**修改为** (添加导入按钮):
```xaml
<Label Content="保存成功语音" FontWeight="Bold" Margin="0,0,0,5"/>
<Grid>
    <Grid.ColumnDefinitions>
        <ColumnDefinition Width="*"/>
        <ColumnDefinition Width="Auto"/>
        <ColumnDefinition Width="Auto"/>
        <ColumnDefinition Width="Auto"/>
        <ColumnDefinition Width="Auto"/>  <!-- 新增 -->
    </Grid.ColumnDefinitions>

    <TextBox x:Name="SaveSuccessSoundPathTextBox" Grid.Column="0" ... />
    <Button Content="浏览" Grid.Column="1" ... Click="BrowseSaveSoundButton_Click"/>

    <!-- 新增导入按钮 -->
    <Button Content="导入"
            Grid.Column="2"
            Width="60"
            Margin="5,0,0,0"
            ToolTip="将外部文件复制到应用数据目录"
            Click="ImportSaveSoundButton_Click"/>

    <Button Content="测试" Grid.Column="3" ... Click="TestSaveSoundButton_Click"/>
    <Button Content="禁用" Grid.Column="4" ... Click="ClearSaveSoundButton_Click"/>
</Grid>
```

**同样修改恢复成功语音区域** (Lines 554-599):
添加 ImportRestoreSoundButton_Click 按钮。

#### 任务 2.3: 实现导入功能

**文件**: `src/DirectorySnapshot.App/SettingsWindow.xaml.cs`

**添加的方法**:

```csharp
/// <summary>
/// 导入保存成功语音文件到应用数据目录
/// </summary>
private void ImportSaveSoundButton_Click(object sender, RoutedEventArgs e)
{
    var openFileDialog = new Microsoft.Win32.OpenFileDialog
    {
        Title = "选择保存成功语音文件",
        Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a|所有文件 (*.*)|*.*",
        FilterIndex = 1
    };

    if (openFileDialog.ShowDialog() == true)
    {
        ImportAudioFile(openFileDialog.FileName, "save_success", SaveSuccessSoundPathTextBox);
    }
}

/// <summary>
/// 导入恢复成功语音文件到应用数据目录
/// </summary>
private void ImportRestoreSoundButton_Click(object sender, RoutedEventArgs e)
{
    var openFileDialog = new Microsoft.Win32.OpenFileDialog
    {
        Title = "选择恢复成功语音文件",
        Filter = "音频文件 (*.wav;*.mp3;*.m4a)|*.wav;*.mp3;*.m4a|所有文件 (*.*)|*.*",
        FilterIndex = 1
    };

    if (openFileDialog.ShowDialog() == true)
    {
        ImportAudioFile(openFileDialog.FileName, "restore_success", RestoreSuccessSoundPathTextBox);
    }
}

/// <summary>
/// 导入音频文件的通用方法
/// </summary>
/// <param name="sourceFile">源文件路径</param>
/// <param name="filePrefix">文件名前缀</param>
/// <param name="targetTextBox">目标文本框</param>
private void ImportAudioFile(string sourceFile, string filePrefix, System.Windows.Controls.TextBox targetTextBox)
{
    try
    {
        // 验证源文件
        if (!File.Exists(sourceFile))
        {
            System.Windows.MessageBox.Show("选择的文件不存在！", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        // 验证文件格式
        var extension = Path.GetExtension(sourceFile).ToLower();
        if (extension != ".wav" && extension != ".mp3" && extension != ".m4a")
        {
            System.Windows.MessageBox.Show(
                $"不支持的文件格式：{extension}\n\n仅支持 WAV、MP3 和 M4A 格式。",
                "格式错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        // 获取音频资源目录
        var audioDir = AppConfig.GetAudioResourcesPath();

        // 生成目标文件名（保留原扩展名）
        var fileName = Path.GetFileName(sourceFile);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var targetFileName = $"{filePrefix}_{timestamp}{extension}";
        var targetFile = Path.Combine(audioDir, targetFileName);

        // 检查目标文件是否已存在
        if (File.Exists(targetFile))
        {
            var result = System.Windows.MessageBox.Show(
                $"目标文件已存在：\n{targetFileName}\n\n是否覆盖？",
                "确认覆盖",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.No)
                return;
        }

        // 复制文件
        File.Copy(sourceFile, targetFile, overwrite: true);

        // 更新文本框
        targetTextBox.Text = targetFile;

        // 显示成功消息
        System.Windows.MessageBox.Show(
            $"文件已成功导入：\n\n{targetFileName}\n\n存储位置：\n{audioDir}",
            "导入成功",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }
    catch (Exception ex)
    {
        System.Windows.MessageBox.Show(
            $"导入文件失败：\n\n{ex.Message}",
            "导入错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }
}
```

---

### 任务 2.4: 在 MainWindow.xaml.cs 添加启动时音频验证

**文件**: `src/DirectorySnapshot.App/MainWindow.xaml.cs`

**位置**: 构造函数中，在加载配置后调用

**添加的方法**:

```csharp
/// <summary>
/// 验证配置中的音频文件是否有效，无效时自动修复
/// </summary>
private void ValidateAudioFiles()
{
    var issues = new List<string>();
    bool needSave = false;

    // 检查保存成功语音
    if (_appConfig.PlaySaveSuccessSound &&
        !string.IsNullOrEmpty(_appConfig.SaveSuccessSoundPath) &&
        _appConfig.SaveSuccessSoundPath != "DISABLED")
    {
        if (!File.Exists(_appConfig.SaveSuccessSoundPath))
        {
            issues.Add($"• 保存成功语音文件缺失：\n  {_appConfig.SaveSuccessSoundPath}");
            _appConfig.SaveSuccessSoundPath = ""; // 回退到系统默认
            needSave = true;
        }
        else if (!AppConfig.IsAudioFileValid(_appConfig.SaveSuccessSoundPath))
        {
            issues.Add($"• 保存成功语音文件格式不支持：\n  {_appConfig.SaveSuccessSoundPath}");
            _appConfig.SaveSuccessSoundPath = ""; // 回退到系统默认
            needSave = true;
        }
    }

    // 检查恢复成功语音
    if (_appConfig.PlayRestoreSuccessSound &&
        !string.IsNullOrEmpty(_appConfig.RestoreSuccessSoundPath) &&
        _appConfig.RestoreSuccessSoundPath != "DISABLED")
    {
        if (!File.Exists(_appConfig.RestoreSuccessSoundPath))
        {
            issues.Add($"• 恢复成功语音文件缺失：\n  {_appConfig.RestoreSuccessSoundPath}");
            _appConfig.RestoreSuccessSoundPath = ""; // 回退到系统默认
            needSave = true;
        }
        else if (!AppConfig.IsAudioFileValid(_appConfig.RestoreSuccessSoundPath))
        {
            issues.Add($"• 恢复成功语音文件格式不支持：\n  {_appConfig.RestoreSuccessSoundPath}");
            _appConfig.RestoreSuccessSoundPath = ""; // 回退到系统默认
            needSave = true;
        }
    }

    // 如果有问题，提示用户并保存修复后的配置
    if (issues.Any())
    {
        var message = "检测到以下语音配置问题：\n\n" +
                      string.Join("\n\n", issues) +
                      "\n\n已自动回退到系统默认声音。\n" +
                      "您可以在设置中重新配置语音文件。";

        System.Windows.MessageBox.Show(
            message,
            "语音配置警告",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);

        if (needSave)
        {
            _appConfig.Save();
        }
    }
}
```

**在构造函数中调用** (在 InitializeComponent() 之后):

```csharp
public MainWindow()
{
    InitializeComponent();

    // ... 现有的初始化代码 ...

    _appConfig = AppConfig.Load();

    // 验证音频文件配置
    ValidateAudioFiles();

    // ... 其他初始化代码 ...
}
```

---

## 实施检查清单

### Phase 1

- [ ] 1.1 从 AppConfig.cs 删除 NotificationSoundPath 和 NotificationPlaySound
- [ ] 1.2 修改 NotificationWindow.xaml.cs 移除语音播放逻辑
- [ ] 1.3 修改 SettingsWindow.xaml.cs 移除旧配置处理
- [ ] 1.4 添加文件存在性验证
- [ ] 1.5 添加文件格式验证
- [ ] 1.6 添加文件可读性验证

### Phase 2

- [ ] 2.1 添加 GetAudioResourcesPath() 和 IsAudioFileValid() 方法
- [ ] 2.2 在 SettingsWindow.xaml 添加导入按钮UI
- [ ] 2.3 实现导入功能方法
- [ ] 2.4 添加启动时音频验证

### 测试

- [ ] 编译项目无错误
- [ ] 测试语音播放功能（保存/恢复）
- [ ] 测试文件验证（不存在、格式错误、权限错误）
- [ ] 测试导入功能
- [ ] 测试启动时验证
- [ ] 测试配置保存和加载

---

## 预期效果

1. ✅ 配置架构清晰统一
2. ✅ 文件验证完整可靠
3. ✅ 外部文件可导入管理
4. ✅ 启动时自动检测并修复
5. ✅ 更好的用户体验和错误提示

---

## 风险评估

**低风险**:
- 所有改动都是向后兼容的
- 旧配置删除不影响新配置
- 添加了充分的错误处理

**需要注意**:
- 确保所有引用旧配置的地方都已修改
- 测试不同的文件路径场景
- 测试权限问题的处理

---

**文档结束**
