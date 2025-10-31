@echo off
chcp 65001 > nul
setlocal enabledelayedexpansion

echo ================================================
echo   版本号生成测试脚本
echo ================================================
echo.

echo [测试 1] 自动生成版本号（无参数）
echo ------------------------------------------------

REM 生成日期时间部分 (yyyy.MM.dd.HHMM)
for /f "tokens=1-4 delims=/-. " %%a in ('date /t') do (
    set "DATE_PART=%%a.%%b.%%c"
)
for /f "tokens=1-2 delims=:. " %%a in ('time /t') do (
    set "TIME_PART=%%a%%b"
)

REM 尝试获取 git commit 短哈希
set "GIT_COMMIT="
for /f %%i in ('git rev-parse --short HEAD 2^>nul') do set "GIT_COMMIT=%%i"

if "!GIT_COMMIT!"=="" (
    set "AUTO_VERSION=!DATE_PART!.!TIME_PART!"
    echo   版本号: !AUTO_VERSION! (无 Git 信息)
) else (
    set "AUTO_VERSION=!DATE_PART!.!TIME_PART!-!GIT_COMMIT!"
    echo   版本号: !AUTO_VERSION!
    echo   Git Commit: !GIT_COMMIT!
    for /f "delims=" %%i in ('git branch --show-current 2^>nul') do echo   Git Branch: %%i
)

echo.

echo [测试 2] 手动指定版本号
echo ------------------------------------------------
set "MANUAL_VERSION=1.0.0"
echo   版本号: !MANUAL_VERSION!
echo.

echo [测试 3] 输出目录和文件名格式
echo ------------------------------------------------
echo   自动版本输出目录: publish\DirectorySnapshot-!AUTO_VERSION!
echo   自动版本 ZIP 文件: publish\DirectorySnapshot-!AUTO_VERSION!.zip
echo   手动版本输出目录: publish\DirectorySnapshot-!MANUAL_VERSION!
echo   手动版本 ZIP 文件: publish\DirectorySnapshot-!MANUAL_VERSION!.zip
echo.

echo [测试 4] 模拟 version.txt 内容
echo ------------------------------------------------
echo   --- version.txt 内容预览 ---
echo   DirectorySnapshot 版本信息
echo   ================================
echo   版本号: !AUTO_VERSION!
echo   构建日期: %DATE% %TIME%
echo   构建机器: %COMPUTERNAME%
if not "!GIT_COMMIT!"=="" (
    echo   Git Commit: !GIT_COMMIT!
    for /f "delims=" %%i in ('git branch --show-current 2^>nul') do echo   Git Branch: %%i
)
echo   ================================
echo.

echo [测试 5] 检查现有发布版本
echo ------------------------------------------------
if exist "publish\" (
    echo   现有版本:
    dir /b "publish\DirectorySnapshot-*" 2>nul
    if errorlevel 1 (
        echo   （无现有版本）
    )
) else (
    echo   publish 目录不存在
)
echo.

echo ================================================
echo   测试完成！
echo ================================================
echo.
echo 可以使用以下命令进行实际发布:
echo   publish-release.bat                    (自动版本: !AUTO_VERSION!)
echo   publish-release.bat 1.0.0              (手动版本)
echo   publish-release.bat 1.0.0 -clean       (清理旧版本)
echo   publish-release.bat 1.0.0 -latest      (创建 Latest 副本)
echo.
pause
