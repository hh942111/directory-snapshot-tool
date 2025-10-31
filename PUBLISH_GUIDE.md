# DirectorySnapshot 发布指南

## 概述

本项目提供了增强的本地发布脚本 `publish-release.bat`，支持完整的版本管理功能。

## 快速开始

### 基本用法

```bash
# 自动生成版本号并发布
publish-release.bat

# 使用指定版本号
publish-release.bat 1.0.0

# 发布并清理所有旧版本
publish-release.bat 1.2.3 -clean

# 发布并创建 "Latest" 副本
publish-release.bat 2.0.0 -latest

# 组合使用
publish-release.bat 1.5.0 -clean -latest
```

## 版本号规则

### 自动生成版本号

如果不提供版本号参数，脚本会自动生成版本号：

**格式**: `yyyy.MM.dd.HHMM-commit`

**示例**:
- `2025.10.31.1430-60d5142` (有 Git 仓库)
- `2025.10.31.1430` (无 Git 信息)

**生成规则**:
- 年月日：当前日期
- 时分：当前时间（24小时制）
- commit：Git 短哈希（7位）

### 手动指定版本号

支持任何自定义版本号格式：

```bash
# 语义化版本
publish-release.bat 1.0.0
publish-release.bat 2.1.3-beta

# 日期版本
publish-release.bat 2025.10.31

# 自定义格式
publish-release.bat v1.0-stable
```

## 参数说明

### `-clean` 清理旧版本

发布前删除所有旧的发布包（`publish\DirectorySnapshot-*` 和 `*.zip`）

```bash
publish-release.bat -clean
publish-release.bat 2.0.0 -clean
```

**注意**: 此操作不可恢复，请谨慎使用！

### `-latest` 创建最新版本副本

创建一个固定名称的副本 `publish\DirectorySnapshot-Latest\`，方便引用最新版本

```bash
publish-release.bat -latest
publish-release.bat 1.0.0 -latest
```

**用途**:
- 提供固定路径供外部脚本引用
- 快速访问最新构建版本

## 输出结构

### 标准输出

```
publish/
├── DirectorySnapshot-1.0.0/          # 版本化目录
│   ├── DirectorySnapshot.App.exe     # 主程序（单文件）
│   └── version.txt                   # 版本信息文件
├── DirectorySnapshot-1.0.0.zip       # 压缩包
├── DirectorySnapshot-1.1.0/          # 可以保留多个版本
├── DirectorySnapshot-1.1.0.zip
└── DirectorySnapshot-Latest/         # 最新版本副本（可选）
```

### version.txt 内容示例

```
DirectorySnapshot 版本信息
================================
版本号: 1.0.0
构建日期: 2025-10-31 14:30:25
构建机器: DESKTOP-ABC123
Git Commit: 60d5142
Git Branch: 001-windows-directory-snapshot
================================
```

## 发布流程

脚本执行的 6 个步骤：

1. **解析参数** - 处理版本号和选项
2. **生成/验证版本号** - 自动生成或使用指定版本
3. **清理检查** - 清理旧版本或检查覆盖
4. **执行 dotnet publish** - 编译并发布单文件包
5. **清理临时文件** - 删除 XML/PDB 文件
6. **生成版本信息** - 创建 version.txt 和 ZIP 包

## 版本嵌入

版本号会嵌入到以下位置：

- **程序集版本**: `AssemblyVersion`
- **文件版本**: `FileVersion`
- **产品版本**: `Version`
- **信息版本**: `InformationalVersion`
- **文件名**: 输出目录和 ZIP 文件名
- **版本文件**: `version.txt`

## 与 CI/CD 的对比

| 特性 | 本地脚本 | GitHub Actions |
|------|---------|----------------|
| 版本生成 | 日期+时间+commit | 日期+构建号+分支 |
| 安装包类型 | Portable (ZIP) | MSI, ClickOnce, Portable |
| 自动测试 | 无 | 单元测试 + 集成测试 |
| 安全扫描 | 无 | Trivy 漏洞扫描 |
| 代码签名 | 无 | 支持（需配置） |
| 部署 | 手动 | 自动部署到环境 |
| 适用场景 | 本地测试、快速构建 | 正式发布、生产环境 |

## 常见问题

### Q: 如何查看已发布的版本？

```bash
dir /b publish\DirectorySnapshot-*
```

### Q: 如何回滚到旧版本？

直接使用对应版本目录中的可执行文件，或解压对应的 ZIP 包。

### Q: 版本号中的 commit 哈希不匹配？

确保在 Git 仓库中运行脚本，并且已提交最新更改。

### Q: 如何只生成版本号但不发布？

可以修改脚本，在执行 `dotnet publish` 前添加 `exit /b 0`。

### Q: 发布失败怎么办？

1. 检查 .NET 8.0 SDK 是否安装
2. 确保项目文件路径正确
3. 查看详细的错误信息
4. 尝试先运行 `dotnet restore` 和 `dotnet build`

## 高级用法

### 批量发布多个版本

```bash
@echo off
for %%v in (1.0.0 1.1.0 1.2.0) do (
    call publish-release.bat %%v
)
```

### 自动上传到服务器

在脚本末尾添加：

```bash
REM 上传到文件服务器
xcopy "!OUTPUT_DIR!" "\\server\share\releases\!VERSION!\" /E /I /Y
```

### 集成到其他构建工具

```bash
# 从 PowerShell 调用
& .\publish-release.bat "1.0.0" "-clean"

# 获取生成的版本号
$version = & { .\publish-release.bat | Select-String "版本号:" }
```

## 最佳实践

1. **发布前提交代码** - 确保 Git commit 哈希准确
2. **使用语义化版本** - 正式发布时使用 `X.Y.Z` 格式
3. **定期清理旧版本** - 使用 `-clean` 避免磁盘空间浪费
4. **保留重要版本** - 重要里程碑版本单独备份
5. **版本号与 Git 标签对应** - 正式版本打 Git tag

## 示例工作流

### 开发测试

```bash
# 快速构建测试（自动版本）
publish-release.bat

# 运行测试
.\publish\DirectorySnapshot-2025.10.31.1430-60d5142\DirectorySnapshot.App.exe
```

### 正式发布

```bash
# 1. 提交所有更改
git add .
git commit -m "feat: 准备发布 v1.0.0"

# 2. 打标签
git tag v1.0.0

# 3. 清理并发布
publish-release.bat 1.0.0 -clean -latest

# 4. 验证版本
type publish\DirectorySnapshot-1.0.0\version.txt

# 5. 推送到远程
git push origin v1.0.0
```

## 相关文件

- `publish-release.bat` - 发布脚本
- `src/DirectorySnapshot.App/DirectorySnapshot.App.csproj` - 项目配置
- `.github/workflows/build-and-deploy.yml` - CI/CD 工作流
- `CLAUDE.md` - 项目开发指南

## 支持

如有问题，请查看：
- 项目 README
- GitHub Issues
- CLAUDE.md 开发文档
