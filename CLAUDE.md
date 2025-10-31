# CLAUDE.md

这个文件为 Claude Code (claude.ai/code) 在这个仓库中工作时提供指导。

## 全局要求
任何时候都记得用中文回答。每次都用审视的目光，仔细看我输入的潜在问题，你要指出我的问题，并给出明显在我思考框架之外的建议。

## 项目概述

Directory Snapshot Tool (auto-sl) 是一个 Windows 桌面应用程序，用于捕获、管理和恢复完整的目录快照，支持视觉上下文、全局热键和游戏自动化脚本功能。

## 技术栈

- **.NET 8.0** (目标框架: net8.0-windows)
- **WPF** (Windows Presentation Foundation) - UI框架
- **C# 12** 启用 nullable 引用类型
- **Windows Forms** (部分组件使用)
- 测试框架: xUnit

## 项目结构

```
src/
├── DirectorySnapshot.Core/          # 领域模型和接口（业务逻辑核心）
├── DirectorySnapshot.Infrastructure/ # 数据访问和外部服务实现
├── DirectorySnapshot.UI/            # 共享的 WPF UI 组件
├── DirectorySnapshot.Hotkeys/       # 全局热键管理（使用 Win32 API）
├── DirectorySnapshot.Desktop/       # 主 WPF 应用程序（已废弃或未使用）
└── DirectorySnapshot.App/           # 主应用程序入口点和窗口
    ├── Services/
    │   ├── ScriptEngine.cs         # 脚本执行引擎（游戏自动化）
    │   ├── InputSimulator.cs       # 底层键鼠模拟（SendInput API）
    │   ├── ExtensionPointManager.cs # 扩展点管理器
    │   └── ...其他服务
    └── Models/
        └── ExtensionPoint.cs        # 扩展点模型

tests/
├── DirectorySnapshot.Core.Tests/
├── DirectorySnapshot.Infrastructure.Tests/
├── DirectorySnapshot.Integration.Tests/
└── DirectorySnapshot.UI.Tests/
```

**架构模式**: 清晰分层架构，关注点分离
- **Core**: 领域逻辑、接口定义
- **Infrastructure**: 具体实现（文件系统、截图、快照服务）
- **App**: 表现层（WPF窗口、用户交互）

## 常用命令

### 构建和运行

```bash
# 恢复依赖
dotnet restore DirectorySnapshotTool.sln

# 构建整个解决方案
dotnet build DirectorySnapshotTool.sln --configuration Release

# 运行主应用程序（调试模式）
dotnet run --project src/DirectorySnapshot.App/DirectorySnapshot.App.csproj

# 运行主应用程序（从构建输出）
./src/DirectorySnapshot.App/bin/Debug/net8.0-windows/DirectorySnapshot.App.exe
```

### 测试

```bash
# 运行所有测试
dotnet test DirectorySnapshotTool.sln --verbosity normal

# 运行特定测试项目
dotnet test tests/DirectorySnapshot.Core.Tests/DirectorySnapshot.Core.Tests.csproj

# 运行测试并收集代码覆盖率
dotnet test --collect:"XPlat Code Coverage"
```

### 发布

```bash
# 发布为自包含的单文件应用程序
dotnet publish src/DirectorySnapshot.App/DirectorySnapshot.App.csproj \
  --configuration Release \
  --runtime win-x64 \
  --self-contained true \
  --output ./publish/DirectorySnapshot-Release

# 使用发布脚本（如果存在）
./publish-release.bat
```

## 核心功能架构

### 1. 扩展点系统

应用程序使用扩展点机制执行快照保存/恢复后的自动化脚本：

- **扩展点定义**: `Models/ExtensionPoint.cs`
- **管理器**: `Services/ExtensionPointManager.cs`
- **注册的扩展点**:
  - `snapshot_after_save`: 快照保存后触发
  - `snapshot_after_restore`: 快照恢复后触发

扩展点配置存储在: `%LOCALAPPDATA%\DirectorySnapshot\ExtensionPoints\`

### 2. 脚本自动化引擎

**ScriptEngine** (`Services/ScriptEngine.cs`) 支持以下命令：

#### 基础命令
- `WAIT <ms>` / `SLEEP <ms>` - 延迟等待
- `PRESS <key>` - 按键（VK模式，适合游戏）
- `PRESS_SCAN <key>` - 双重发送模式（适合特殊场景如"按任意键继续"）
- `KEYDOWN <key>` / `KEYUP <key>` - 按下/释放按键
- `TEXT <text>` / `TYPE <text>` - 输入文本

#### 鼠标命令
- `CLICK <x> <y> [L<delay>]` / `LCLICK <x> <y> [L<delay>]` - 左键点击
- `RCLICK <x> <y> [L<delay>]` - 右键点击
- `MCLICK <x> <y> [L<delay>]` - 中键点击
- `MOVE <x> <y>` - 移动鼠标
- 坐标格式支持: 像素值（960）、百分比（50%）、小数比例（0.5）
- 延迟参数格式: `L<数字>` (100-500ms)，例如 `L150`

#### 窗口命令
- `ACTIVATE_WINDOW <title>` - 根据窗口标题激活窗口
- `ACTIVATE_PROCESS <name>` - 根据进程名激活窗口
- `LOG_ACTIVE_WINDOW` - 记录当前激活窗口信息
- `LIST_WINDOWS` - 列出所有可见窗口

#### 控制命令
- `BLOCK` - 阻止用户键鼠输入（需要管理员权限）
- `UNBLOCK` - 恢复用户键鼠输入

### 3. 输入模拟实现

**InputSimulator** (`Services/InputSimulator.cs`) 使用 Win32 `SendInput` API：

- **按键模式差异**:
  - `PressKey()`: VK+扫描码模式（游戏场景标准模式）
  - `PressKeyScanCodeOnly()`: 双重发送模式（VK+扫描码 + 纯扫描码）
- **扫描码转换**: 使用 `MapVirtualKey` API 将虚拟键码转换为硬件扫描码
- **扩展键支持**: 自动检测方向键、Home、End 等扩展键并添加 `KEYEVENTF_EXTENDEDKEY` 标志
- **可配置延迟**:
  - `MouseMoveToClickDelay`: 默认 100ms（鼠标移动到点击的延迟）
  - `MouseDownToUpDelay`: 默认 50ms（鼠标按下到释放的延迟）

### 4. 热键系统

- **GlobalHotkeyService**: 使用 Win32 `RegisterHotKey` API 注册全局热键
- **LowLevelKeyboardHookService**: 低级键盘钩子服务
- **XInputGamepadService**: 游戏手柄支持（通过 Infrastructure 层）
- **KeyboardRemapService**: 键盘按键重映射功能

### 5. 快照服务

- **截图服务**: `ScreenshotService` 使用 Windows.Graphics.Capture API
- **快照元数据**: `SnapshotMetadata` 包含标题、描述、时间戳、文件统计
- **存储位置**: `%LOCALAPPDATA%\DirectorySnapshot\Snapshots\`

## 开发注意事项

### 异步模式

项目大量使用异步编程模式：
- 快照保存/恢复操作是异步的（`async Task<bool>`）
- 脚本执行是异步的（`ScriptEngine.ExecuteAsync`）
- UI 操作需要使用 `Dispatcher.Invoke` 或 `Dispatcher.InvokeAsync`

### 日志系统

使用 `LogService` 进行日志记录：
```csharp
LogService.Info("[Component] 消息");
LogService.Warning("[Component] 警告信息");
LogService.Error("[Component] 错误信息", exception);
LogService.Debug("[Component] 调试信息");
```

### WPF 发布限制

- **不能启用 PublishTrimmed**: WPF 应用程序不支持修剪，会导致运行时错误
- **必须使用 SelfContained=true**: 发布为自包含应用程序
- **RuntimeIdentifier**: 必须指定为 `win-x64`

### 配置管理

- **AppConfig**: 应用程序配置类，支持加载/保存
- **配置文件位置**: 通常在 `%LOCALAPPDATA%\DirectorySnapshot\`
- **支持功能**: 游戏手柄热键、音频提示、扩展点配置等

## 当前开发焦点（参考 PROGRESS.md）

最新功能开发：
1. **后置扩展点**: 在快照保存/恢复后执行自定义脚本
2. **双模式按键支持**: PRESS vs PRESS_SCAN 用于不同游戏场景
3. **游戏手柄快捷键**: XInput 控制器集成
4. **窗口操作命令**: 自动激活和查询窗口信息

当前调试问题：特定按键（E键）在某些游戏的"按任意键继续"界面无响应

## 测试策略

- **单元测试**: 测试核心逻辑和服务
- **集成测试**: 测试组件之间的交互
- **性能测试**: 处理大目录（100k+ 文件）的性能验证

## Git 工作流

- **主分支**: `001-windows-directory-snapshot`（当前开发分支）
- **提交规范**: 使用 feat/fix/debug 前缀
  - 例: `feat: 添加后置扩展点和双模式按键支持`

## CI/CD

GitHub Actions 工作流 (`.github/workflows/build-and-deploy.yml`):
- 自动构建和测试
- 安全扫描（Trivy）
- 生成多种安装包（MSI、ClickOnce、Portable）
- 代码覆盖率报告

## 发布目录

`publish/` 目录包含多个历史版本：
- `DirectorySnapshot-Release/` - 最新发布版本
- 其他命名版本用于特定功能测试

## 重要的 Win32 API 使用

项目中直接使用的 Windows API：
- `SendInput` - 键盘和鼠标输入模拟
- `RegisterHotKey` - 全局热键注册
- `MapVirtualKey` - 虚拟键码和扫描码转换
- `SetForegroundWindow` - 窗口激活
- `FindWindow` - 窗口查找
- `BlockInput` - 输入阻止（需要管理员权限）
- `GetCursorPos` / `SetCursorPos` - 鼠标位置操作

## 调试技巧

1. **脚本执行日志**: 查看 `LogService` 输出以跟踪脚本命令执行
2. **窗口信息**: 使用 `LIST_WINDOWS` 命令列出所有窗口
3. **活动窗口检查**: 使用 `LOG_ACTIVE_WINDOW` 验证窗口焦点
4. **测试脚本**: 创建简单的 `.txt` 脚本文件进行快速测试

## 代码风格

- 遵循标准 C# 命名约定
- 使用 StyleCop 进行静态分析（配置文件: `stylecop.json`）
- 启用 nullable 引用类型
- 异步方法使用 `Async` 后缀
