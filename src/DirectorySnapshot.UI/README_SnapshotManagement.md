# 快照管理对话框使用说明

## 概述

快照管理对话框 (`SnapshotManagementDialog`) 是一个功能完整的WPF用户界面，用于管理目录快照。它提供了现代化的UI设计和丰富的功能。

## 文件结构

```
src/DirectorySnapshot.UI/
├── Views/
│   ├── SnapshotManagementDialog.xaml      # 主界面布局
│   └── SnapshotManagementDialog.xaml.cs   # 代码后台逻辑
├── ViewModels/
│   └── SnapshotManagementViewModel.cs     # MVVM业务逻辑
├── Converters/
│   ├── BooleanToVisibilityConverter.cs    # 布尔值到可见性转换器
│   ├── FileSizeConverter.cs               # 文件大小格式化转换器
│   ├── DateTimeConverter.cs               # 日期时间格式化转换器
│   ├── InverseBooleanConverter.cs         # 布尔值取反转换器
│   └── CountToVisibilityConverter.cs      # 数量到可见性转换器
├── Styles/
│   └── SnapshotStyles.xaml                # 样式资源文件
└── Examples/
    └── SnapshotManagementExample.cs       # 使用示例
```

## 主要功能

### 1. 快照列表管理
- **快照展示**: 以卡片形式展示快照，包含缩略图、标题、日期、大小等信息
- **排序**: 支持按创建时间、大小、名称等字段排序
- **选择**: 支持单选和多选模式

### 2. 搜索和筛选
- **文本搜索**: 在标题、描述、标签中搜索
- **日期范围筛选**: 按创建日期范围筛选
- **大小范围筛选**: 按文件大小范围筛选
- **标签筛选**: 按标签筛选（支持多标签，逗号分隔）

### 3. 快照操作
- **恢复快照**: 将选中快照恢复到目标目录
- **删除快照**: 删除单个或多个快照（带确认对话框）
- **导出快照**: 导出快照到指定位置
- **重命名快照**: 重命名快照标题
- **复制快照**: 创建快照副本
- **打开位置**: 在文件管理器中打开快照文件位置

### 4. 批量操作
- **批量选择**: 支持全选/取消全选
- **批量导出**: 一次导出多个快照
- **批量删除**: 一次删除多个快照

### 5. 快照比较
- **比较模式**: 启用比较模式选择两个快照
- **差异对比**: 显示两个快照之间的差异（功能预留）

### 6. 导入导出
- **拖拽导入**: 支持将快照文件拖拽到窗口进行导入
- **文件导入**: 通过文件对话框选择快照文件导入
- **格式支持**: 支持 .snap、.snapshot、.zip 格式

### 7. 快照详情
- **元数据显示**: 显示快照的详细信息
- **预览区域**: 显示快照预览图（功能预留）
- **描述和标签**: 显示和编辑快照描述和标签

### 8. 键盘快捷键
- **F5**: 刷新快照列表
- **Delete**: 删除选中快照
- **F2**: 重命名选中快照
- **Ctrl+A**: 全选快照
- **Ctrl+D**: 取消全选
- **Ctrl+E**: 导出选中快照
- **Ctrl+I**: 导入快照
- **Ctrl+C**: 比较快照（比较模式下）
- **Ctrl+N**: 新建快照
- **Enter**: 恢复选中快照
- **Escape**: 退出比较模式或关闭对话框
- **Space**: 切换选中状态

## 使用方法

### 基本使用

```csharp
using DirectorySnapshot.UI.Views;

// 显示快照管理对话框
var dialog = new SnapshotManagementDialog();
var result = dialog.ShowDialog();

if (result == true)
{
    // 用户完成了操作
}
```

### 使用示例类

```csharp
using DirectorySnapshot.UI.Examples;

// 简单显示
SnapshotManagementExample.ShowSnapshotManagementDialog();

// 在主窗口中显示
SnapshotManagementExample.ShowSnapshotManagementDialog(Application.Current.MainWindow);

// 带预设筛选条件显示
SnapshotManagementExample.ShowWithPresetFilters("项目", "重要,备份");
```

### 自定义集成

```csharp
var dialog = new SnapshotManagementDialog();

// 设置父窗口
dialog.Owner = this;

// 获取ViewModel进行自定义设置
if (dialog.DataContext is SnapshotManagementViewModel viewModel)
{
    // 设置初始搜索条件
    viewModel.SearchText = "搜索关键词";
    viewModel.FilterTags = "标签1,标签2";

    // 启用比较模式
    viewModel.IsCompareMode = true;
}

var result = dialog.ShowDialog();
```

## UI特性

### 现代化设计
- **Material Design 风格**: 使用现代扁平化设计
- **响应式布局**: 支持窗口缩放和不同分辨率
- **动画效果**: 平滑的过渡动画和加载动画
- **深色主题准备**: 预留深色主题支持

### 可访问性
- **键盘导航**: 完整的键盘操作支持
- **工具提示**: 所有按钮和功能都有详细说明
- **屏幕阅读器**: 支持屏幕阅读器访问
- **高对比度**: 支持高对比度模式

### 国际化准备
- **文本资源**: 界面文本易于本地化
- **日期格式**: 使用本地化日期格式
- **文件大小**: 使用本地化单位显示

## 扩展和自定义

### 自定义样式
修改 `Styles/SnapshotStyles.xaml` 文件来自定义界面样式：

```xml
<!-- 自定义主色调 -->
<SolidColorBrush x:Key="PrimaryBrush" Color="#FF007ACC"/>

<!-- 自定义按钮样式 -->
<Style x:Key="CustomButton" TargetType="Button" BasedOn="{StaticResource ModernButton}">
    <Setter Property="Background" Value="YourColor"/>
</Style>
```

### 扩展功能
1. **自定义快照操作**: 在 `SnapshotManagementViewModel` 中添加新的命令
2. **额外筛选条件**: 扩展筛选逻辑
3. **自定义导入导出**: 实现特定格式的导入导出逻辑
4. **插件支持**: 通过接口实现插件化扩展

### 数据源集成
目前使用模拟数据，实际使用时需要：

1. 实现 `GetSnapshotsFromStorage()` 方法
2. 实现实际的快照操作逻辑
3. 集成具体的快照存储系统

## 性能优化

### 虚拟化
- **列表虚拟化**: 大量快照时使用虚拟化列表
- **图片懒加载**: 缩略图按需加载
- **分页加载**: 支持分页加载大量快照

### 内存管理
- **弱引用**: 避免内存泄漏
- **资源释放**: 及时释放不需要的资源
- **缓存机制**: 合理使用缓存提高性能

## 故障排除

### 常见问题

1. **快照加载失败**
   - 检查快照文件路径
   - 验证文件访问权限
   - 查看错误日志

2. **界面响应慢**
   - 启用虚拟化
   - 减少同时显示的快照数量
   - 优化筛选条件

3. **内存占用高**
   - 检查图片缓存设置
   - 清理不需要的数据
   - 使用对象池

## 技术栈

- **框架**: WPF (.NET Framework 4.8+ / .NET 6+)
- **模式**: MVVM (Model-View-ViewModel)
- **UI库**: 原生WPF控件 + 自定义样式
- **数据绑定**: WPF数据绑定
- **命令**: RelayCommand 实现

## 依赖项

- Microsoft.VisualBasic (用于输入对话框)
- System.Windows.Interactivity (可选，用于行为)

## 许可证

本项目遵循项目主许可证。

---

更多信息请参考项目文档和源代码注释。