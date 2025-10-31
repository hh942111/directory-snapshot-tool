@echo off
chcp 65001 > nul
setlocal enabledelayedexpansion

REM ================================================
REM   DirectorySnapshot 发布脚本（支持版本管理）
REM ================================================
REM
REM 用法:
REM   publish-release.bat [版本号] [选项]
REM
REM 参数:
REM   版本号      可选，如 1.0.0 或 2025.10.31
REM               不提供则自动生成 (格式: yyyy.MM.dd.HHMM-commit)
REM
REM 选项:
REM   -clean      发布前清理所有旧版本
REM   -latest     同时创建 "latest" 符号链接
REM
REM 示例:
REM   publish-release.bat              (自动版本)
REM   publish-release.bat 1.0.0        (手动指定版本)
REM   publish-release.bat 1.0.0 -clean (清理旧版本)
REM ================================================

echo ================================================
echo   DirectorySnapshot 发布脚本
echo ================================================
echo.

REM ===== 第 1 步：解析参数 =====
set "VERSION="
set "CLEAN_OLD=0"
set "CREATE_LATEST=0"

:parse_args
if "%~1"=="" goto :args_done
if /i "%~1"=="-clean" (
    set "CLEAN_OLD=1"
    shift
    goto :parse_args
)
if /i "%~1"=="-latest" (
    set "CREATE_LATEST=1"
    shift
    goto :parse_args
)
if "!VERSION!"=="" (
    set "VERSION=%~1"
    shift
    goto :parse_args
)
shift
goto :parse_args

:args_done

REM ===== 第 2 步：生成版本号 =====
if "!VERSION!"=="" (
    echo [1/6] 自动生成版本号...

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
        set "VERSION=!DATE_PART!.!TIME_PART!"
        echo     生成版本号: !VERSION! (无 git 信息)
    ) else (
        set "VERSION=!DATE_PART!.!TIME_PART!-!GIT_COMMIT!"
        echo     生成版本号: !VERSION!
    )
) else (
    echo [1/6] 使用指定版本号: !VERSION!
)

REM 定义输出目录和文件名
set "OUTPUT_DIR=publish\DirectorySnapshot-!VERSION!"
set "ZIP_FILE=publish\DirectorySnapshot-!VERSION!.zip"
set "LATEST_DIR=publish\DirectorySnapshot-Latest"

echo.

REM ===== 第 3 步：清理旧版本（可选） =====
if "!CLEAN_OLD!"=="1" (
    echo [2/6] 清理所有旧版本...
    if exist "publish\DirectorySnapshot-*" (
        for /d %%d in (publish\DirectorySnapshot-*) do (
            echo     删除: %%d
            rd /s /q "%%d" 2>nul
        )
    )
    if exist "publish\*.zip" (
        del /q "publish\*.zip" 2>nul
    )
    echo     清理完成
) else (
    echo [2/6] 检查输出目录...
    if exist "!OUTPUT_DIR!" (
        echo     警告: 版本 !VERSION! 已存在，将覆盖
        rd /s /q "!OUTPUT_DIR!"
    )
    if exist "!ZIP_FILE!" (
        del /q "!ZIP_FILE!"
    )
)

echo.

REM ===== 第 4 步：执行发布 =====
echo [3/6] 创建单文件发布包 (版本: !VERSION!)...
dotnet publish src/DirectorySnapshot.App/DirectorySnapshot.App.csproj ^
  -c Release ^
  -o "!OUTPUT_DIR!" ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:DebugType=None ^
  -p:DebugSymbols=false ^
  -p:Version=!VERSION! ^
  -p:AssemblyVersion=!VERSION! ^
  -p:FileVersion=!VERSION! ^
  -p:InformationalVersion=!VERSION!

if errorlevel 1 (
    echo.
    echo ================================================
    echo   发布失败！
    echo ================================================
    pause
    exit /b 1
)

echo.

REM ===== 第 5 步：清理不需要的文件 =====
echo [4/6] 清理不需要的文件...
del /Q "!OUTPUT_DIR!\*.xml" 2>nul
del /Q "!OUTPUT_DIR!\*.pdb" 2>nul
echo     清理完成

echo.

REM ===== 第 6 步：生成版本信息文件 =====
echo [5/6] 生成版本信息文件...
(
    echo DirectorySnapshot 版本信息
    echo ================================
    echo 版本号: !VERSION!
    echo 构建日期: %DATE% %TIME%
    echo 构建机器: %COMPUTERNAME%
    if not "!GIT_COMMIT!"=="" (
        echo Git Commit: !GIT_COMMIT!
        for /f "delims=" %%i in ('git branch --show-current 2^>nul') do echo Git Branch: %%i
    )
    echo ================================
) > "!OUTPUT_DIR!\version.txt"

echo     已创建: version.txt

echo.

REM ===== 第 7 步：创建 ZIP 压缩包 =====
echo [6/6] 创建 ZIP 压缩包...
powershell -Command "Compress-Archive -Path '!OUTPUT_DIR!\*' -DestinationPath '!ZIP_FILE!' -Force"

if errorlevel 1 (
    echo     警告: ZIP 打包失败
) else (
    echo     已创建: !ZIP_FILE!
)

REM ===== 可选：创建 Latest 链接 =====
if "!CREATE_LATEST!"=="1" (
    echo.
    echo [额外] 创建 Latest 符号链接...
    if exist "!LATEST_DIR!" rd /s /q "!LATEST_DIR!"
    xcopy "!OUTPUT_DIR!" "!LATEST_DIR!\" /E /I /Q >nul
    echo     已创建: !LATEST_DIR!
)

echo.
echo ================================================
echo   发布完成！
echo ================================================
echo.
echo 版本信息:
echo   版本号: !VERSION!
echo.
echo 发布包位置:
echo   - 文件夹: !OUTPUT_DIR!
echo   - ZIP包:  !ZIP_FILE!
echo.
echo 文件列表:
dir /b "!OUTPUT_DIR!"
echo.
echo 文件大小:
for %%F in ("!OUTPUT_DIR!\DirectorySnapshot.App.exe") do echo   主程序: %%~zF 字节
for %%F in ("!ZIP_FILE!") do echo   ZIP包:   %%~zF 字节
echo.
pause
