using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using DirectorySnapshot.App;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 快照数据缓存服务 - 单例模式，供多个窗口共享快照数据
    /// </summary>
    public class SnapshotCacheService
    {
        private static readonly Lazy<SnapshotCacheService> _instance =
            new Lazy<SnapshotCacheService>(() => new SnapshotCacheService());

        public static SnapshotCacheService Instance => _instance.Value;

        private ObservableCollection<SnapshotDisplayItem> _cachedSnapshots = new();
        private bool _isLoaded = false;
        private DateTime _lastLoadTime = DateTime.MinValue;

        private SnapshotCacheService()
        {
        }

        /// <summary>
        /// 获取缓存的快照列表（只读）
        /// </summary>
        public IReadOnlyList<SnapshotDisplayItem> CachedSnapshots => _cachedSnapshots;

        /// <summary>
        /// 是否已加载数据
        /// </summary>
        public bool IsLoaded => _isLoaded;

        /// <summary>
        /// 最后加载时间
        /// </summary>
        public DateTime LastLoadTime => _lastLoadTime;

        /// <summary>
        /// 异步加载所有快照数据（如果未加载或需要刷新）
        /// </summary>
        public async Task<bool> LoadSnapshotsAsync(bool forceRefresh = false)
        {
            // 如果已加载且不强制刷新，直接返回
            if (_isLoaded && !forceRefresh)
            {
                return true;
            }

            try
            {
                var config = AppConfig.Load();
                var snapshotsDir = config.SnapshotStorageDirectory;

                if (!Directory.Exists(snapshotsDir))
                {
                    _cachedSnapshots.Clear();
                    _isLoaded = true;
                    _lastLoadTime = DateTime.Now;
                    return false;
                }

                // 在后台线程加载快照
                var snapshots = await Task.Run(() =>
                {
                    var result = new List<SnapshotDisplayItem>();

                    var snapshotDirs = Directory.GetDirectories(snapshotsDir)
                        .OrderByDescending(d => Directory.GetCreationTime(d));

                    foreach (var snapshot in snapshotDirs)
                    {
                        try
                        {
                            var metadataPath = Path.Combine(snapshot, "_snapshot_metadata.txt");
                            if (File.Exists(metadataPath))
                            {
                                var metadata = File.ReadAllText(metadataPath);
                                var snapshotItem = ParseSnapshotMetadata(metadata, Path.GetFileName(snapshot), snapshot);

                                if (snapshotItem != null)
                                {
                                    // 如果元数据中没有解析到创建时间，使用目录创建时间作为后备
                                    if (snapshotItem.CreationTime == default(DateTime))
                                    {
                                        snapshotItem.CreationTime = Directory.GetCreationTime(snapshot);
                                        snapshotItem.TimeDisplay = snapshotItem.CreationTime.ToString("yyyy-MM-dd HH:mm:ss");
                                    }

                                    // 尝试加载缩略图
                                    LoadThumbnail(snapshotItem, snapshot);

                                    result.Add(snapshotItem);
                                }
                            }
                        }
                        catch (Exception)
                        {
                            // 跳过无法解析的快照
                            continue;
                        }
                    }

                    return result;
                });

                // 更新缓存
                _cachedSnapshots.Clear();
                foreach (var snapshot in snapshots)
                {
                    _cachedSnapshots.Add(snapshot);
                }

                _isLoaded = true;
                _lastLoadTime = DateTime.Now;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// 添加新快照到缓存
        /// </summary>
        public void AddSnapshot(SnapshotDisplayItem snapshot)
        {
            if (snapshot == null) return;

            // 插入到列表开头（最新的）
            _cachedSnapshots.Insert(0, snapshot);
        }

        /// <summary>
        /// 从缓存中移除快照
        /// </summary>
        public void RemoveSnapshot(string snapshotName)
        {
            var snapshot = _cachedSnapshots.FirstOrDefault(s => s.SnapshotName == snapshotName);
            if (snapshot != null)
            {
                _cachedSnapshots.Remove(snapshot);
            }
        }

        /// <summary>
        /// 更新快照信息
        /// </summary>
        public void UpdateSnapshot(SnapshotDisplayItem updatedSnapshot)
        {
            if (updatedSnapshot == null) return;

            var existingSnapshot = _cachedSnapshots.FirstOrDefault(s => s.SnapshotName == updatedSnapshot.SnapshotName);
            if (existingSnapshot != null)
            {
                var index = _cachedSnapshots.IndexOf(existingSnapshot);
                _cachedSnapshots[index] = updatedSnapshot;
            }
        }

        /// <summary>
        /// 清空缓存
        /// </summary>
        public void ClearCache()
        {
            _cachedSnapshots.Clear();
            _isLoaded = false;
            _lastLoadTime = DateTime.MinValue;
        }

        /// <summary>
        /// 解析快照元数据
        /// </summary>
        private SnapshotDisplayItem? ParseSnapshotMetadata(string metadata, string snapshotName, string snapshotPath)
        {
            try
            {
                var lines = metadata.Split('\n');
                var snapshot = new SnapshotDisplayItem { SnapshotName = snapshotName };

                foreach (var line in lines)
                {
                    if (line.StartsWith("快照标题: "))
                        snapshot.Title = line.Substring("快照标题: ".Length).Trim();
                    else if (line.StartsWith("快照名称: "))
                        snapshot.Title = line.Substring("快照名称: ".Length).Trim();
                    else if (line.StartsWith("描述: "))
                        snapshot.Description = line.Substring("描述: ".Length).Trim();
                    else if (line.StartsWith("源目录: "))
                        snapshot.SourcePath = line.Substring("源目录: ".Length).Trim();
                    else if (line.StartsWith("文件数量: "))
                    {
                        if (int.TryParse(line.Substring("文件数量: ".Length).Trim(), out int fileCount))
                            snapshot.FileCount = fileCount;
                    }
                    else if (line.StartsWith("总大小: "))
                        snapshot.SizeDisplay = line.Substring("总大小: ".Length).Trim();
                    else if (line.StartsWith("创建时间: "))
                    {
                        var timeStr = line.Substring("创建时间: ".Length).Trim();
                        if (DateTime.TryParse(timeStr, out DateTime creationTime))
                        {
                            snapshot.CreationTime = creationTime;
                            snapshot.TimeDisplay = creationTime.ToString("yyyy-MM-dd HH:mm:ss");
                        }
                    }
                }

                // 如果没有标题，使用快照名称作为标题
                if (string.IsNullOrEmpty(snapshot.Title))
                {
                    snapshot.Title = snapshotName;
                }

                return snapshot;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// 加载快照缩略图
        /// </summary>
        private void LoadThumbnail(SnapshotDisplayItem snapshot, string snapshotPath)
        {
            try
            {
                var screenshotPath = Path.Combine(snapshotPath, "_screenshot.png");
                if (File.Exists(screenshotPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bitmap.UriSource = new Uri(screenshotPath, UriKind.Absolute);
                    bitmap.DecodePixelWidth = 80; // 缩略图宽度
                    bitmap.EndInit();
                    bitmap.Freeze();
                    snapshot.Thumbnail = bitmap;
                }
            }
            catch
            {
                // 忽略缩略图加载错误
            }
        }
    }
}
