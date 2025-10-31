# GitHub 发布指南

## 🔍 当前状态分析

经过检查，发现以下情况：

### ✅ 良好的部分
- ✅ 已有完整的 `.gitignore` 文件（已更新）
- ✅ 有详细的 README.md
- ✅ 无敏感信息（密码、密钥等）
- ✅ 项目结构清晰

### ⚠️ 需要注意的问题
- ⚠️ **Git 仓库太大**：324MB（包含了很多构建输出文件）
- ⚠️ **历史中包含不应提交的文件**：
  - `bin/Debug/` 下的截图文件（每个 1MB+）
  - `publish/` 目录的 DLL 和 EXE
  - 测试项目的构建输出

---

## 🎯 推荐方案：创建干净的新仓库

由于你的仓库是本地的，还未发布到 GitHub，**强烈推荐创建一个干净的新仓库**，避免将 324MB 的无用历史上传到 GitHub。

### 方案 A：创建干净新仓库（推荐）⭐

这是最简单、最干净的方法。

#### 步骤 1：备份当前 Git 历史（可选）

```bash
# 如果你想保留历史记录，先备份
mv .git .git.backup
```

#### 步骤 2：提交当前更改到旧仓库

```bash
# 如果想保留备份，先提交当前更改
git add .
git commit -m "feat: 完成版本管理功能和发布准备"
```

#### 步骤 3：创建全新的 Git 仓库

```bash
# 删除旧的 Git 历史
rm -rf .git

# 初始化新的干净仓库
git init

# 添加所有文件（.gitignore 会自动排除不需要的文件）
git add .

# 查看将要提交的文件（确保没有 bin/Debug、publish/ 等）
git status

# 创建初始提交
git commit -m "feat: 初始化 DirectorySnapshot 项目

- WPF 桌面应用程序，用于目录快照和恢复
- 支持全局热键、游戏手柄控制
- 完整的扩展点系统和脚本自动化
- 包含发布脚本和版本管理功能
"
```

#### 步骤 4：在 GitHub 创建远程仓库

1. **访问 GitHub**：登录 [https://github.com](https://github.com)
2. **创建新仓库**：点击右上角的 `+` → `New repository`
3. **填写仓库信息**：
   - **Repository name**: `auto-sl` 或 `directory-snapshot-tool`
   - **Description**: `A Windows desktop app for directory snapshots with hotkey support`
   - **Visibility**: 选择 `Public` 或 `Private`
   - **⚠️ 不要** 勾选 "Add a README file"（你已经有了）
   - **⚠️ 不要** 选择 `.gitignore` 和 `license`（你已经有了）
4. **创建仓库**：点击 `Create repository`

#### 步骤 5：连接本地仓库到 GitHub

GitHub 创建后会显示命令，或者手动执行：

```bash
# 添加远程仓库（替换 YOUR_USERNAME 为你的 GitHub 用户名）
git remote add origin https://github.com/YOUR_USERNAME/auto-sl.git

# 推送到 GitHub
git push -u origin main

# 如果默认分支是 master，改成 main（GitHub 推荐）
# git branch -M main
# git push -u origin main
```

#### 步骤 6：验证发布成功

```bash
# 查看远程仓库状态
git remote -v

# 查看推送结果
git log --oneline
```

访问你的 GitHub 仓库页面，确认文件已成功上传。

---

### 方案 B：清理现有仓库历史（保留提交记录）

如果你希望保留提交历史，需要清理 Git 历史中的大文件。

#### 使用 BFG Repo-Cleaner（推荐工具）

```bash
# 1. 下载 BFG
# 访问 https://rpo-cleaner.github.io/
# 或使用 chocolatey: choco install bfg-repo-cleaner

# 2. 克隆一个镜像副本
git clone --mirror . ../auto-sl-clean.git

# 3. 使用 BFG 清理大文件（所有 >1MB 的文件）
java -jar bfg.jar --strip-blobs-bigger-than 1M ../auto-sl-clean.git

# 4. 清理和压缩仓库
cd ../auto-sl-clean.git
git reflog expire --expire=now --all
git gc --prune=now --aggressive

# 5. 推送到新仓库
cd ../auto-sl
git remote add origin https://github.com/YOUR_USERNAME/auto-sl.git
git push -u origin main
```

**⚠️ 警告**：这个过程复杂，可能导致历史损坏，**不推荐新手使用**。

---

## 📋 发布前检查清单

在推送到 GitHub 前，确保：

- [ ] `.gitignore` 已更新（已完成）
- [ ] 无敏感信息（API 密钥、密码等）（已检查）
- [ ] README.md 内容完整（已有）
- [ ] 构建输出已被排除（`bin/`, `obj/`, `publish/`）
- [ ] Git 仓库大小合理（推荐 <50MB）
- [ ] LICENSE 文件存在（根据 README 应该是 MIT）

### 检查 LICENSE 文件

```bash
# 检查是否有 LICENSE 文件
ls -la | grep -i license
```

如果没有，创建一个：

```bash
# 创建 MIT License（根据你的 README）
cat > LICENSE << 'EOF'
MIT License

Copyright (c) 2025 [你的名字]

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
EOF
```

---

## 🚀 发布后的操作

### 1. 创建第一个 Release

```bash
# 创建并推送标签
git tag -a v1.0.0 -m "Release version 1.0.0"
git push origin v1.0.0
```

在 GitHub 上：
1. 进入仓库页面 → `Releases` → `Create a new release`
2. 选择 tag `v1.0.0`
3. 填写 Release notes（功能介绍、更新内容）
4. 上传构建好的发布包（ZIP 文件）
5. 点击 `Publish release`

### 2. 设置 GitHub Actions（可选）

你已经有了 `.github/workflows/build-and-deploy.yml`，推送后会自动运行。

**注意**：CI/CD 工作流引用了 `deployment/` 目录，但你的项目中可能不存在。需要：

```bash
# 检查是否有 deployment 目录
ls -d deployment/ 2>/dev/null || echo "deployment 目录不存在"
```

如果不存在，可以：
- 选项 1：注释掉 GitHub Actions 中的 installer 构建步骤
- 选项 2：创建简化的 deployment 脚本

### 3. 设置仓库选项

在 GitHub 仓库设置中：

#### 基本设置
- [ ] 添加 Topics：`windows`, `wpf`, `dotnet`, `snapshot`, `backup`, `csharp`
- [ ] 填写 Website（如果有）
- [ ] 启用 Issues（用于 bug 报告）
- [ ] 启用 Discussions（用于问题讨论）

#### 分支保护（可选）
如果是团队项目：
- Settings → Branches → Add rule
- 保护 `main` 分支：要求 PR、代码审查等

#### GitHub Pages（可选）
如果想发布文档：
- Settings → Pages
- Source: GitHub Actions
- 可以部署 API 文档或用户手册

---

## 🔧 常见问题

### Q1: 推送失败，提示文件太大

```
remote: error: File src/path/to/largefile.exe is 123.45 MB; this exceeds GitHub's file size limit of 100.00 MB
```

**解决方案**：
1. 确认 `.gitignore` 已正确配置
2. 使用方案 A 创建干净仓库
3. 如果必须保留历史，使用 BFG 清理

### Q2: 推送失败，认证问题

```
remote: Support for password authentication was removed on August 13, 2021.
```

**解决方案**：使用 Personal Access Token (PAT)

```bash
# 1. 在 GitHub 创建 PAT：
#    Settings → Developer settings → Personal access tokens → Generate new token
#    勾选 repo 权限

# 2. 使用 PAT 作为密码
git remote set-url origin https://YOUR_USERNAME:YOUR_TOKEN@github.com/YOUR_USERNAME/auto-sl.git
git push -u origin main
```

### Q3: 默认分支名称问题

```
error: src refspec main does not match any
```

**解决方案**：检查当前分支名

```bash
# 查看当前分支
git branch

# 如果是 master，改名为 main
git branch -M main

# 或者直接推送到对应分支
git push -u origin master
```

### Q4: 如何验证 .gitignore 是否生效？

```bash
# 查看将要提交的文件
git status

# 查看 gitignore 效果
git status --ignored

# 如果发现不应该的文件，从缓存中移除
git rm --cached -r bin/
git rm --cached -r obj/
git rm --cached -r publish/
git commit -m "chore: 移除构建输出文件"
```

---

## 📊 推荐的仓库结构

发布到 GitHub 后，你的仓库应该看起来像这样：

```
auto-sl/
├── .github/
│   └── workflows/
│       └── build-and-deploy.yml
├── src/                          # 源代码
├── tests/                        # 测试代码
├── .gitignore                    # 已配置
├── CLAUDE.md                     # 开发指南
├── LICENSE                       # 开源协议
├── PROGRESS.md                   # 进度记录
├── PUBLISH_GUIDE.md              # 发布指南
├── GITHUB_PUBLISH_GUIDE.md       # 本文件
├── README.md                     # 项目主页
├── DirectorySnapshotTool.sln     # 解决方案文件
└── publish-release.bat           # 发布脚本

# 不应该包含：
❌ bin/
❌ obj/
❌ publish/
❌ .vs/
❌ *.exe（除了 Git 管理的工具）
❌ *.dll（除了依赖库）
```

---

## ✅ 完整操作步骤（快速参考）

### 方案 A：干净发布（推荐）

```bash
# 1. 提交当前更改到旧仓库（可选备份）
git add .
git commit -m "feat: 准备发布到 GitHub"

# 2. 创建干净仓库
rm -rf .git
git init
git add .
git commit -m "feat: 初始化项目"

# 3. 在 GitHub 创建仓库（通过网页）

# 4. 连接并推送
git remote add origin https://github.com/YOUR_USERNAME/auto-sl.git
git branch -M main
git push -u origin main

# 5. 验证
git remote -v
```

### 方案 B：保留历史（高级）

```bash
# 1. 提交当前更改
git add .
git commit -m "feat: 准备发布到 GitHub"

# 2. 使用 BFG 清理
git clone --mirror . ../auto-sl-clean.git
java -jar bfg.jar --strip-blobs-bigger-than 1M ../auto-sl-clean.git
cd ../auto-sl-clean.git
git reflog expire --expire=now --all
git gc --prune=now --aggressive

# 3. 推送到 GitHub
cd ../auto-sl
git remote add origin https://github.com/YOUR_USERNAME/auto-sl.git
git push --mirror origin
```

---

## 📚 延伸阅读

- [GitHub 官方文档：创建仓库](https://docs.github.com/en/get-started/quickstart/create-a-repo)
- [Git 文档：.gitignore](https://git-scm.com/docs/gitignore)
- [BFG Repo-Cleaner](https://rpo-cleaner.github.io/)
- [GitHub Actions 文档](https://docs.github.com/en/actions)
- [语义化版本](https://semver.org/lang/zh-CN/)

---

## 🆘 需要帮助？

如果遇到问题：

1. **检查文件大小**：`du -sh .git`
2. **查看提交历史**：`git log --oneline --all`
3. **查看远程状态**：`git remote -v`
4. **查看大文件**：上面提供的命令

**祝发布顺利！🎉**
