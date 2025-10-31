using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace DirectorySnapshot.App;

public class AppConfig
{
    // 工作目录配置
    public List<WorkDirectory> SourceDirectories { get; set; } = new();
    public string CurrentSourceDirectory { get; set; } = "";

    public List<WorkDirectory> TargetDirectories { get; set; } = new();
    public string CurrentTargetDirectory { get; set; } = "";

    // 存储目录配置
    public string SnapshotStorageDirectory { get; set; } = Services.PathManager.SnapshotsDirectory;
    public string BackupStorageDirectory { get; set; } = Services.PathManager.BackupsDirectory;

    // 键盘快捷键设置
    public string QuickSaveHotkey { get; set; } = "F5";
    public string SuperQuickSaveHotkey { get; set; } = "F7";
    public string QuickRestoreHotkey { get; set; } = "F8";
    public string SuperQuickRestoreHotkey { get; set; } = "F9";
    public string ShowHideWindowHotkey { get; set; } = "Ctrl+Alt+D";

    // 手柄快捷键设置（可选的第二套快捷键）
    public bool EnableGamepadHotkeys { get; set; } = false;
    public string GamepadQuickSaveHotkey { get; set; } = "LB+A";
    public string GamepadSuperQuickSaveHotkey { get; set; } = "RB+A";
    public string GamepadQuickRestoreHotkey { get; set; } = "LB+B";
    public string GamepadSuperQuickRestoreHotkey { get; set; } = "RB+B";
    public string GamepadShowHideWindowHotkey { get; set; } = "";  // 默认不配置

    // 热键模式设置
    // "Standard" = 使用 RegisterHotKey API（标准模式，兼容性好但游戏中无效）
    // "GameMode" = 使用低级键盘钩子（游戏模式，在游戏中也能工作）
    public string HotkeyMode { get; set; } = "GameMode";

    // 当前优先快照（极速恢复时优先使用）
    public string CurrentPrioritySnapshot { get; set; } = "";

    // 通知设置
    public int NotificationPosition { get; set; } = 0; // 0=右下角, 1=左上角, 2=顶部

    // 成功通知语音设置
    public string SaveSuccessSoundPath { get; set; } = ""; // 保存成功语音，空表示使用系统默认声音
    public string RestoreSuccessSoundPath { get; set; } = ""; // 恢复成功语音，空表示使用系统默认声音
    public bool PlaySaveSuccessSound { get; set; } = true; // 是否播放保存成功语音
    public bool PlayRestoreSuccessSound { get; set; } = true; // 是否播放恢复成功语音

    // 行为设置
    public bool AutoBackupBeforeRestore { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public int SnapshotRetentionDays { get; set; } = 30;

    // 兼容性：保留旧字段用于数据迁移
    public string DefaultSourceDirectory { get; set; } = "";
    public string DefaultTargetDirectory { get; set; } = "";

    private static string ConfigFilePath => Services.PathManager.ConfigFilePath;

    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(ConfigFilePath))
            {
                var json = File.ReadAllText(ConfigFilePath);
                var config = JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();

                // 将相对路径转换为绝对路径（便携版本支持）
                config.NormalizePathsAfterLoad();

                // 确保存储目录存在
                config.EnsureStorageDirectoriesExist();

                return config;
            }
        }
        catch
        {
            // 如果加载失败，返回默认配置
        }

        var newConfig = new AppConfig();
        newConfig.EnsureStorageDirectoriesExist();
        return newConfig;
    }

    public void Save()
    {
        try
        {
            var configDir = Path.GetDirectoryName(ConfigFilePath);
            if (!string.IsNullOrEmpty(configDir) && !Directory.Exists(configDir))
            {
                Directory.CreateDirectory(configDir);
            }

            // 确保存储目录存在
            EnsureStorageDirectoriesExist();

            // 保存前将绝对路径转换为相对路径（便携版本支持）
            var originalPaths = NormalizePathsBeforeSave();

            try
            {
                var json = JsonSerializer.Serialize(this, new JsonSerializerOptions
                {
                    WriteIndented = true
                });
                File.WriteAllText(ConfigFilePath, json);
            }
            finally
            {
                // 保存后恢复为绝对路径（内存中继续使用绝对路径）
                RestorePathsAfterSave(originalPaths);
            }
        }
        catch
        {
            // 保存失败时忽略错误
        }
    }

    /// <summary>
    /// 确保存储目录存在
    /// </summary>
    private void EnsureStorageDirectoriesExist()
    {
        try
        {
            if (!string.IsNullOrEmpty(SnapshotStorageDirectory) && !Directory.Exists(SnapshotStorageDirectory))
            {
                Directory.CreateDirectory(SnapshotStorageDirectory);
            }

            if (!string.IsNullOrEmpty(BackupStorageDirectory) && !Directory.Exists(BackupStorageDirectory))
            {
                Directory.CreateDirectory(BackupStorageDirectory);
            }
        }
        catch
        {
            // 创建目录失败时忽略错误
        }
    }

    /// <summary>
    /// 验证并更新当前优先快照
    /// 如果当前优先快照不存在，自动选择最新的快照作为优先快照
    /// </summary>
    public void ValidateAndUpdatePrioritySnapshot()
    {
        try
        {
            // 如果没有快照存储目录，清空优先快照
            if (string.IsNullOrEmpty(SnapshotStorageDirectory) || !Directory.Exists(SnapshotStorageDirectory))
            {
                CurrentPrioritySnapshot = "";
                return;
            }

            // 如果当前有优先快照，验证是否存在
            if (!string.IsNullOrEmpty(CurrentPrioritySnapshot))
            {
                var prioritySnapshotPath = Path.Combine(SnapshotStorageDirectory, CurrentPrioritySnapshot);
                if (Directory.Exists(prioritySnapshotPath))
                {
                    // 优先快照存在，无需更新
                    return;
                }
            }

            // 当前优先快照不存在或为空，查找最新的快照
            var snapshots = Directory.GetDirectories(SnapshotStorageDirectory)
                .Select(dir => new DirectoryInfo(dir))
                .OrderByDescending(di => di.CreationTime)
                .ToList();

            if (snapshots.Count > 0)
            {
                // 设置最新的快照为优先快照
                CurrentPrioritySnapshot = snapshots[0].Name;
            }
            else
            {
                // 没有任何快照，清空优先快照
                CurrentPrioritySnapshot = "";
            }
        }
        catch
        {
            // 验证失败时，清空优先快照
            CurrentPrioritySnapshot = "";
        }
    }

    /// <summary>
    /// 设置优先快照
    /// </summary>
    public void SetPrioritySnapshot(string snapshotName)
    {
        CurrentPrioritySnapshot = snapshotName ?? "";
        Save();
    }

    /// <summary>
    /// 获取当前优先快照的完整路径
    /// </summary>
    public string? GetPrioritySnapshotPath()
    {
        if (string.IsNullOrEmpty(CurrentPrioritySnapshot) || string.IsNullOrEmpty(SnapshotStorageDirectory))
        {
            return null;
        }

        var path = Path.Combine(SnapshotStorageDirectory, CurrentPrioritySnapshot);
        return Directory.Exists(path) ? path : null;
    }

    /// <summary>
    /// 获取音频资源存储路径（应用程序主目录下的 Audio 文件夹）
    /// </summary>
    /// <returns>音频资源目录的完整路径</returns>
    public static string GetAudioResourcesPath()
    {
        var appDir = AppDomain.CurrentDomain.BaseDirectory;
        var path = Path.Combine(appDir, "Audio");

        // 确保目录存在
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }

        return path;
    }

    /// <summary>
    /// 加载配置后，将相对路径转换为绝对路径
    /// </summary>
    private void NormalizePathsAfterLoad()
    {
        // 转换应用程序目录相关的路径
        SnapshotStorageDirectory = Services.PathManager.ToAbsolutePath(SnapshotStorageDirectory);
        BackupStorageDirectory = Services.PathManager.ToAbsolutePath(BackupStorageDirectory);
        SaveSuccessSoundPath = Services.PathManager.ToAbsolutePath(SaveSuccessSoundPath);
        RestoreSuccessSoundPath = Services.PathManager.ToAbsolutePath(RestoreSuccessSoundPath);
    }

    /// <summary>
    /// 保存配置前，将绝对路径转换为相对路径
    /// 返回原始路径，以便保存后恢复
    /// </summary>
    private (string snapshot, string backup, string saveSound, string restoreSound) NormalizePathsBeforeSave()
    {
        // 保存原始路径
        var original = (
            SnapshotStorageDirectory,
            BackupStorageDirectory,
            SaveSuccessSoundPath,
            RestoreSuccessSoundPath
        );

        // 转换为相对路径（如果在应用目录下）
        SnapshotStorageDirectory = Services.PathManager.ToRelativePath(SnapshotStorageDirectory);
        BackupStorageDirectory = Services.PathManager.ToRelativePath(BackupStorageDirectory);
        SaveSuccessSoundPath = Services.PathManager.ToRelativePath(SaveSuccessSoundPath);
        RestoreSuccessSoundPath = Services.PathManager.ToRelativePath(RestoreSuccessSoundPath);

        return original;
    }

    /// <summary>
    /// 恢复保存前转换的路径
    /// </summary>
    private void RestorePathsAfterSave((string snapshot, string backup, string saveSound, string restoreSound) original)
    {
        SnapshotStorageDirectory = original.snapshot;
        BackupStorageDirectory = original.backup;
        SaveSuccessSoundPath = original.saveSound;
        RestoreSuccessSoundPath = original.restoreSound;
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
}

public class WorkDirectory
{
    public string Path { get; set; } = "";
    public string DisplayName { get; set; } = "";
}