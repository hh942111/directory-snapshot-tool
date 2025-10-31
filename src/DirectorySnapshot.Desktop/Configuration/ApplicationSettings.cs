using System;
using System.IO;

namespace DirectorySnapshot.Desktop.Configuration;

public class ApplicationSettings
{
    public string Name { get; set; } = "Directory Snapshot";
    public string Version { get; set; } = "1.0.0";
    public bool AutoStart { get; set; } = false;
    public bool MinimizeToSystemTray { get; set; } = true;
    public int MaxConcurrentOperations { get; set; } = Environment.ProcessorCount;
}

public class SnapshotSettings
{
    public string DefaultSnapshotPath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DirectorySnapshot", "Snapshots");
    public bool CreateThumbnails { get; set; } = true;
    public int MaxSnapshotsPerDirectory { get; set; } = 100;
    public long MaxSnapshotSizeBytes { get; set; } = 10L * 1024 * 1024 * 1024; // 10GB
}

public class HotkeySettings
{
    public string QuickSnapshotHotkey { get; set; } = "Ctrl+Shift+S";
    public string RestoreLastSnapshotHotkey { get; set; } = "Ctrl+Shift+R";
    public bool EnableGlobalHotkeys { get; set; } = true;
}

public class UISettings
{
    public string Theme { get; set; } = "Dark";
    public string Language { get; set; } = "en-US";
    public bool EnableAnimations { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
}

public class StorageSettings
{
    public string DatabasePath { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DirectorySnapshot", "database.json");
    public bool EnableCompression { get; set; } = true;
    public int BackupRetentionDays { get; set; } = 30;
}

public class PerformanceSettings
{
    public int IoBufferSize { get; set; } = 81920; // 80KB
    public bool EnableParallelProcessing { get; set; } = true;
    public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;
    public bool EnableMemoryOptimizations { get; set; } = true;
}