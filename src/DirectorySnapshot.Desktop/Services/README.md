# SystemTrayService 使用指南

## 概述

`SystemTrayService` 是一个完整的系统托盘功能实现，为 Directory Snapshot 应用程序提供了企业级的系统托盘集成。

## 主要功能

### ✅ 已实现的功能

1. **系统托盘图标管理**
   - 显示/隐藏托盘图标
   - 动态状态更新（活动/非活动状态）
   - 进度指示器集成
   - 主题感知图标切换

2. **右键上下文菜单**
   - 显示/隐藏主窗口
   - 创建快照
   - 恢复快照
   - 打开设置
   - 退出应用程序
   - 动态菜单项状态更新

3. **气泡通知系统**
   - 支持信息、警告、错误、成功通知类型
   - 进度通知与进度条
   - 可配置超时时间
   - 点击通知显示主窗口

4. **窗口状态管理**
   - 双击托盘图标显示/隐藏窗口
   - 主窗口状态跟踪
   - 窗口可见性控制

5. **主题集成**
   - 支持深色/浅色主题
   - 动态图标切换
   - 主题感知UI元素

6. **热键事件集成**
   - 通过事件系统支持热键集成
   - 解耦设计便于扩展

7. **企业级特性**
   - 完整的错误处理和日志记录
   - 线程安全操作
   - 资源自动清理
   - IDisposable 模式实现
   - 内存泄漏防护

## 技术架构

### 依赖注入集成

服务已在 `ServiceCollectionExtensions.cs` 中注册为单例：

```csharp
services.AddSingleton<ISystemTrayService, SystemTrayService>();
```

### 接口定义

```csharp
public interface ISystemTrayService : IDisposable
{
    // 事件
    event EventHandler? ShowMainWindowRequested;
    event EventHandler? HideMainWindowRequested;
    event EventHandler? CreateSnapshotRequested;
    event EventHandler? RestoreSnapshotRequested;
    event EventHandler? SettingsRequested;
    event EventHandler? ExitApplicationRequested;

    // 属性
    bool IsVisible { get; }
    bool NotificationsEnabled { get; set; }

    // 方法
    Task InitializeAsync();
    void ShowTrayIcon();
    void HideTrayIcon();
    void UpdateTrayIcon(bool isActive, int? progress = null);
    void ShowNotification(string title, string message, NotificationType type = NotificationType.Info, int timeoutMs = 3000);
    void ShowProgressNotification(string title, string message, int progress);
    void UpdateTooltip(string tooltipText);
    void SetThemeIcon(bool isDarkTheme);
    void UpdateContextMenu(bool canCreateSnapshot, bool canRestoreSnapshot, bool isMainWindowVisible);
    void SetEnabled(bool enabled);
}
```

### 通知类型

```csharp
public enum NotificationType
{
    Info,       // 信息通知
    Warning,    // 警告通知
    Error,      // 错误通知
    Success     // 成功通知
}
```

## 使用示例

### 基本初始化

```csharp
public class MainApplication
{
    private readonly ISystemTrayService _systemTrayService;

    public MainApplication(ISystemTrayService systemTrayService)
    {
        _systemTrayService = systemTrayService;
    }

    public async Task InitializeAsync()
    {
        // 订阅事件
        _systemTrayService.ShowMainWindowRequested += OnShowMainWindow;
        _systemTrayService.CreateSnapshotRequested += OnCreateSnapshot;
        _systemTrayService.ExitApplicationRequested += OnExitApplication;

        // 初始化服务
        await _systemTrayService.InitializeAsync();
        _systemTrayService.ShowTrayIcon();

        // 设置初始状态
        _systemTrayService.UpdateTooltip("Directory Snapshot - Ready");
        _systemTrayService.UpdateContextMenu(true, true, true);
    }
}
```

### 显示通知

```csharp
// 简单通知
_systemTrayService.ShowNotification(
    "操作完成",
    "快照创建成功！",
    NotificationType.Success);

// 进度通知
for (int i = 0; i <= 100; i += 10)
{
    _systemTrayService.ShowProgressNotification(
        "处理中",
        "正在创建快照",
        i);
    await Task.Delay(100);
}
```

### 主题切换

```csharp
public void OnThemeChanged(bool isDarkTheme)
{
    _systemTrayService.SetThemeIcon(isDarkTheme);
}
```

### 状态更新

```csharp
// 更新托盘图标状态
_systemTrayService.UpdateTrayIcon(isActive: true, progress: 75);

// 更新上下文菜单
_systemTrayService.UpdateContextMenu(
    canCreateSnapshot: true,
    canRestoreSnapshot: hasSnapshots,
    isMainWindowVisible: window.IsVisible);
```

## 集成检查清单

### ✅ 已完成

- [x] 接口定义 (`ISystemTrayService.cs`)
- [x] 服务实现 (`SystemTrayService.cs`)
- [x] 依赖注入注册
- [x] Windows Forms 支持启用
- [x] 错误处理和日志记录
- [x] 资源清理和 IDisposable 实现
- [x] 线程安全操作
- [x] 事件系统集成

### 📋 待集成

- [ ] 在主应用程序类中初始化服务
- [ ] 连接窗口显示/隐藏逻辑
- [ ] 集成快照创建/恢复功能
- [ ] 连接设置对话框
- [ ] 实现应用程序退出逻辑
- [ ] 添加主题变更监听
- [ ] 配置热键集成
- [ ] 删除示例文件 (`SystemTrayServiceUsageExample.cs` 和本 README)

## 注意事项

1. **线程安全**: 服务内部使用锁机制确保线程安全，可以从任何线程调用
2. **资源管理**: 服务实现了 IDisposable，确保在应用程序关闭时调用 Dispose()
3. **错误处理**: 所有操作都有完整的异常处理和日志记录
4. **性能**: 使用单例模式，避免重复创建系统资源
5. **兼容性**: 需要 Windows Forms 支持，已在项目文件中启用

## 故障排除

### 常见问题

1. **托盘图标不显示**
   - 确保已调用 `InitializeAsync()` 和 `ShowTrayIcon()`
   - 检查 Windows 设置中是否启用了系统托盘图标

2. **通知不显示**
   - 检查 `NotificationsEnabled` 属性
   - 验证 Windows 通知设置

3. **内存泄漏**
   - 确保在应用程序关闭时调用 `Dispose()`
   - 取消订阅事件以防止内存泄漏

## 技术支持

如有问题请查看日志文件，服务会记录详细的操作日志和错误信息。