# 任务清单：Windows目录快照工具

**输入源**: 来自 `/specs/001-windows-directory-snapshot/` 的设计文档
**前置条件**: plan.md（必需）、research.md、data-model.md、contracts/

## 执行流程 (main)
```
1. 从特性目录加载 plan.md
   → 提取：技术栈（C# .NET 8、WPF、Win32 API）、库、结构
2. 加载可选设计文档：
   → data-model.md：提取实体（Snapshot、DirectoryConfiguration等）
   → contracts/：4个服务接口 → 合约测试任务
   → research.md：提取技术决策 → 设置任务
3. 按类别生成任务：
   → 设置：项目初始化、依赖、代码检查
   → 测试：合约测试、集成测试
   → 核心：模型、服务、UI组件
   → 集成：Win32 API、文件操作、热键
   → 完善：单元测试、性能、文档
4. 应用任务规则：
   → 不同文件 = 标记[P]并行执行
   → 相同文件 = 顺序执行（无[P]）
   → 测试优先于实现（TDD）
5. 按顺序编号任务（T001、T002...）
6. 生成依赖图
7. 创建并行执行示例
8. 成功：37个任务准备执行
```

## 格式：`[ID] [P?] 描述`
- **[P]**：可并行运行（不同文件，无依赖）
- 描述中包含确切的文件路径

## 路径约定
- **桌面项目**：仓库根目录下的 `src/DirectorySnapshot.[模块]/`、`tests/`
- 基于 plan.md 中的模块化库设计

## 阶段 3.1：设置
- [ ] T001 根据实施计划在src/创建.NET解决方案和项目结构
- [ ] T002 初始化DirectorySnapshot.Core类库，目标框架为.NET 8
- [ ] T003 [P] 配置EditorConfig和代码分析（StyleCop、FxCop）以保持格式一致
- [ ] T004 [P] 添加NuGet包引用：System.Text.Json、CommunityToolkit.Mvvm、Serilog
- [ ] T005 [P] 为每个模块设置MSTest测试项目

## 阶段 3.2：测试优先（TDD）⚠️ 必须在3.3之前完成
**重要：这些测试必须编写完成并且必须失败，然后才能进行任何实现**
- [ ] T006 [P] ISnapshotService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/SnapshotServiceContractTests.cs
- [ ] T007 [P] IDirectoryConfigService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/DirectoryConfigServiceContractTests.cs
- [ ] T008 [P] IScreenshotService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/ScreenshotServiceContractTests.cs
- [ ] T009 [P] IHotkeyService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/HotkeyServiceContractTests.cs
- [ ] T010 [P] 快照保存工作流集成测试，位于tests/DirectorySnapshot.Integration.Tests/SnapshotWorkflowTests.cs
- [ ] T011 [P] 快照恢复工作流集成测试，位于tests/DirectorySnapshot.Integration.Tests/RestoreWorkflowTests.cs
- [ ] T012 [P] 热键注册集成测试，位于tests/DirectorySnapshot.Integration.Tests/HotkeyIntegrationTests.cs

## 阶段 3.3：核心模型（仅在测试失败后）
- [ ] T013 [P] 带验证的Snapshot模型，位于src/DirectorySnapshot.Core/Models/Snapshot.cs
- [ ] T014 [P] DirectoryConfiguration模型，位于src/DirectorySnapshot.Core/Models/DirectoryConfiguration.cs
- [ ] T015 [P] SnapshotMetadata模型，位于src/DirectorySnapshot.Core/Models/SnapshotMetadata.cs
- [ ] T016 [P] ConfigurationSettings模型，位于src/DirectorySnapshot.Core/Models/ConfigurationSettings.cs

## 阶段 3.4：服务接口和结果类
- [ ] T017 复制ISnapshotService接口到src/DirectorySnapshot.Core/Interfaces/ISnapshotService.cs
- [ ] T018 复制IDirectoryConfigService接口到src/DirectorySnapshot.Core/Interfaces/IDirectoryConfigService.cs
- [ ] T019 复制IScreenshotService接口到src/DirectorySnapshot.Core/Interfaces/IScreenshotService.cs
- [ ] T020 复制IHotkeyService接口到src/DirectorySnapshot.Core/Interfaces/IHotkeyService.cs

## 阶段 3.5：服务实现
- [ ] T021 SnapshotService实现，位于src/DirectorySnapshot.Core/Services/SnapshotService.cs
- [ ] T022 DirectoryConfigService实现，位于src/DirectorySnapshot.Core/Services/DirectoryConfigService.cs
- [ ] T023 文件操作服务，位于src/DirectorySnapshot.Infrastructure/FileSystem/FileOperationsService.cs
- [ ] T024 JSON存储服务，位于src/DirectorySnapshot.Infrastructure/Storage/JsonStorageService.cs

## 阶段 3.6：平台特定实现
- [ ] T025 使用Windows.Graphics.Capture的截屏捕获服务，位于src/DirectorySnapshot.Infrastructure/Screenshots/ScreenshotCaptureService.cs
- [ ] T026 使用Win32 RegisterHotKey的全局热键服务，位于src/DirectorySnapshot.Hotkeys/Win32/GlobalHotkeyService.cs

## 阶段 3.7：UI组件（WPF）
- [ ] T027 使用MVVM的主应用程序窗口，位于src/DirectorySnapshot.UI/Views/MainWindow.xaml和MainWindow.xaml.cs
- [ ] T028 保存快照对话框，位于src/DirectorySnapshot.UI/Views/SaveSnapshotDialog.xaml
- [ ] T029 恢复快照对话框，位于src/DirectorySnapshot.UI/Views/RestoreSnapshotDialog.xaml

## 阶段 3.8：应用程序集成
- [ ] T030 系统托盘集成，位于src/DirectorySnapshot.App/TrayIcon/SystemTrayManager.cs
- [ ] T031 依赖注入配置，位于src/DirectorySnapshot.App/Program.cs
- [ ] T032 应用程序启动和配置加载，位于src/DirectorySnapshot.App/App.xaml.cs

## 阶段 3.9：完善
- [ ] T033 [P] 模型验证的单元测试，位于tests/DirectorySnapshot.Core.Tests/Models/
- [ ] T034 [P] 大目录处理的性能测试，位于tests/DirectorySnapshot.Integration.Tests/PerformanceTests.cs
- [ ] T035 [P] 所有服务的错误处理和日志记录
- [ ] T036 按照quickstart.md场景执行手动测试
- [ ] T037 代码审查和重构以提高可维护性

## 依赖关系
- 设置（T001-T005）在所有任务之前
- 测试（T006-T012）在实现（T013-T032）之前
- 模型（T013-T016）在服务（T021-T026）之前
- 接口（T017-T020）在实现（T021-T026）之前
- 核心服务在UI组件（T027-T029）之前
- 所有核心组件在应用程序集成（T030-T032）之前
- 实现在完善（T033-T037）之前

## 并行执行示例
```
# 设置完成后一起启动合约测试：
任务："ISnapshotService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/SnapshotServiceContractTests.cs"
任务："IDirectoryConfigService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/DirectoryConfigServiceContractTests.cs"
任务："IScreenshotService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/ScreenshotServiceContractTests.cs"
任务："IHotkeyService合约测试，位于tests/DirectorySnapshot.Core.Tests/Contracts/HotkeyServiceContractTests.cs"

# 并行启动模型创建：
任务："带验证的Snapshot模型，位于src/DirectorySnapshot.Core/Models/Snapshot.cs"
任务："DirectoryConfiguration模型，位于src/DirectorySnapshot.Core/Models/DirectoryConfiguration.cs"
任务："SnapshotMetadata模型，位于src/DirectorySnapshot.Core/Models/SnapshotMetadata.cs"
任务："ConfigurationSettings模型，位于src/DirectorySnapshot.Core/Models/ConfigurationSettings.cs"
```

## 注意事项
- [P]任务 = 不同文件，无依赖
- 在实现服务之前验证合约测试失败
- 严格遵循TDD：红 → 绿 → 重构
- 每个任务都应该产生一个git提交
- UI任务需要WPF/XAML知识
- Win32 API集成需要P/Invoke声明

## 任务生成规则
*在main()执行期间应用*

1. **来自合约**：
   - 每个服务接口 → 合约测试任务[P]
   - 每个接口 → 实现任务

2. **来自数据模型**：
   - 每个实体 → 模型创建任务[P]
   - 关系 → 服务层任务

3. **来自用户故事**：
   - 每个快速入门场景 → 集成测试[P]
   - 保存/恢复工作流 → 工作流测试

4. **排序**：
   - 设置 → 测试 → 模型 → 服务 → UI → 集成 → 完善
   - 严格执行TDD排序

## 验证检查清单
*在main()返回前由GATE检查*

- [x] 所有合约都有对应的测试（T006-T009）
- [x] 所有实体都有模型任务（T013-T016）
- [x] 所有测试都在实现之前（T006-T012在T013+之前）
- [x] 并行任务真正独立（不同文件）
- [x] 每个任务都指定了确切的文件路径
- [x] 没有任务修改与另一个[P]任务相同的文件
- [x] 保持TDD方法（测试在实现前失败）
- [x] 依赖顺序遵循技术约束