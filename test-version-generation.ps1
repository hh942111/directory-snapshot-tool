# 版本号生成测试脚本 (PowerShell)

Write-Host "================================================" -ForegroundColor Cyan
Write-Host "  版本号生成测试脚本" -ForegroundColor Cyan
Write-Host "================================================" -ForegroundColor Cyan
Write-Host ""

# 测试 1: 自动生成版本号
Write-Host "[测试 1] 自动生成版本号（无参数）" -ForegroundColor Yellow
Write-Host "------------------------------------------------"

# 生成日期时间部分 (yyyy.MM.dd.HHMM)
$date = Get-Date
$datePart = $date.ToString("yyyy.MM.dd")
$timePart = $date.ToString("HHmm")

# 尝试获取 git commit 短哈希
$gitCommit = $null
try {
    $gitCommit = git rev-parse --short HEAD 2>$null
    $gitBranch = git branch --show-current 2>$null
} catch {
    # Git 不可用
}

if ($gitCommit) {
    $autoVersion = "$datePart.$timePart-$gitCommit"
    Write-Host "  版本号: $autoVersion" -ForegroundColor Green
    Write-Host "  Git Commit: $gitCommit"
    Write-Host "  Git Branch: $gitBranch"
} else {
    $autoVersion = "$datePart.$timePart"
    Write-Host "  版本号: $autoVersion (无 Git 信息)" -ForegroundColor Yellow
}

Write-Host ""

# 测试 2: 手动指定版本号
Write-Host "[测试 2] 手动指定版本号" -ForegroundColor Yellow
Write-Host "------------------------------------------------"
$manualVersion = "1.0.0"
Write-Host "  版本号: $manualVersion" -ForegroundColor Green
Write-Host ""

# 测试 3: 输出目录和文件名格式
Write-Host "[测试 3] 输出目录和文件名格式" -ForegroundColor Yellow
Write-Host "------------------------------------------------"
Write-Host "  自动版本输出目录: publish\DirectorySnapshot-$autoVersion"
Write-Host "  自动版本 ZIP 文件: publish\DirectorySnapshot-$autoVersion.zip"
Write-Host "  手动版本输出目录: publish\DirectorySnapshot-$manualVersion"
Write-Host "  手动版本 ZIP 文件: publish\DirectorySnapshot-$manualVersion.zip"
Write-Host ""

# 测试 4: 模拟 version.txt 内容
Write-Host "[测试 4] 模拟 version.txt 内容" -ForegroundColor Yellow
Write-Host "------------------------------------------------"
Write-Host "  --- version.txt 内容预览 ---" -ForegroundColor Cyan
Write-Host "  DirectorySnapshot 版本信息"
Write-Host "  ================================"
Write-Host "  版本号: $autoVersion"
Write-Host "  构建日期: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
Write-Host "  构建机器: $env:COMPUTERNAME"
if ($gitCommit) {
    Write-Host "  Git Commit: $gitCommit"
    Write-Host "  Git Branch: $gitBranch"
}
Write-Host "  ================================"
Write-Host ""

# 测试 5: 检查现有发布版本
Write-Host "[测试 5] 检查现有发布版本" -ForegroundColor Yellow
Write-Host "------------------------------------------------"
if (Test-Path "publish") {
    $existingVersions = Get-ChildItem "publish" -Directory -Filter "DirectorySnapshot-*" -ErrorAction SilentlyContinue
    if ($existingVersions) {
        Write-Host "  现有版本:"
        foreach ($version in $existingVersions) {
            $size = (Get-ChildItem -Path $version.FullName -Recurse | Measure-Object -Property Length -Sum).Sum
            $sizeStr = if ($size -gt 1MB) { "{0:N2} MB" -f ($size/1MB) } else { "{0:N2} KB" -f ($size/1KB) }
            Write-Host "    - $($version.Name) ($sizeStr)"
        }
    } else {
        Write-Host "  （无现有版本）"
    }
} else {
    Write-Host "  publish 目录不存在"
}
Write-Host ""

# 测试 6: dotnet 环境检查
Write-Host "[测试 6] 构建环境检查" -ForegroundColor Yellow
Write-Host "------------------------------------------------"
try {
    $dotnetVersion = dotnet --version
    Write-Host "  .NET SDK: $dotnetVersion" -ForegroundColor Green
} catch {
    Write-Host "  .NET SDK: 未安装" -ForegroundColor Red
}

try {
    $gitVersion = git --version
    Write-Host "  Git: $gitVersion" -ForegroundColor Green
} catch {
    Write-Host "  Git: 未安装" -ForegroundColor Yellow
}
Write-Host ""

# 总结
Write-Host "================================================" -ForegroundColor Cyan
Write-Host "  测试完成！" -ForegroundColor Cyan
Write-Host "================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "可以使用以下命令进行实际发布:" -ForegroundColor White
Write-Host "  .\publish-release.bat                    (自动版本: $autoVersion)" -ForegroundColor Gray
Write-Host "  .\publish-release.bat 1.0.0              (手动版本)" -ForegroundColor Gray
Write-Host "  .\publish-release.bat 1.0.0 -clean       (清理旧版本)" -ForegroundColor Gray
Write-Host "  .\publish-release.bat 1.0.0 -latest      (创建 Latest 副本)" -ForegroundColor Gray
Write-Host ""
