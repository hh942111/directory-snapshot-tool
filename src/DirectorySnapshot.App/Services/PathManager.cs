using System;
using System.IO;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 路径管理服务 - 统一管理应用程序的所有路径
    /// 便携式版本：所有数据存储在应用程序目录下
    /// </summary>
    public static class PathManager
    {
        /// <summary>
        /// 应用程序根目录
        /// </summary>
        public static string AppDirectory => AppDomain.CurrentDomain.BaseDirectory;

        /// <summary>
        /// 配置文件目录
        /// </summary>
        public static string ConfigDirectory
        {
            get
            {
                var path = Path.Combine(AppDirectory, "Config");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// 配置文件路径
        /// </summary>
        public static string ConfigFilePath => Path.Combine(ConfigDirectory, "config.json");

        /// <summary>
        /// 快照存储目录
        /// </summary>
        public static string SnapshotsDirectory
        {
            get
            {
                var path = Path.Combine(AppDirectory, "Snapshots");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// 备份存储目录
        /// </summary>
        public static string BackupsDirectory
        {
            get
            {
                var path = Path.Combine(AppDirectory, "Backups");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// 日志目录
        /// </summary>
        public static string LogsDirectory
        {
            get
            {
                var path = Path.Combine(AppDirectory, "Logs");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// 脚本存储目录
        /// </summary>
        public static string ScriptsDirectory
        {
            get
            {
                var path = Path.Combine(AppDirectory, "Scripts");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// 音频文件目录
        /// </summary>
        public static string AudioDirectory
        {
            get
            {
                var path = Path.Combine(AppDirectory, "Audio");
                Directory.CreateDirectory(path);
                return path;
            }
        }

        /// <summary>
        /// 检查路径是否在应用程序目录下
        /// </summary>
        public static bool IsUnderAppDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return false;

            try
            {
                var fullPath = Path.GetFullPath(path);
                var appDir = Path.GetFullPath(AppDirectory);
                return fullPath.StartsWith(appDir, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 将绝对路径转换为相对路径（如果路径在应用程序目录下）
        /// </summary>
        /// <param name="absolutePath">绝对路径</param>
        /// <returns>相对路径（以 ./ 开头）或原始绝对路径</returns>
        public static string ToRelativePath(string absolutePath)
        {
            if (string.IsNullOrWhiteSpace(absolutePath))
                return absolutePath;

            // 如果已经是相对路径格式，直接返回
            if (absolutePath.StartsWith("./") || absolutePath.StartsWith(".\\"))
                return absolutePath;

            try
            {
                if (IsUnderAppDirectory(absolutePath))
                {
                    var fullPath = Path.GetFullPath(absolutePath);
                    var appDir = Path.GetFullPath(AppDirectory);

                    // 去掉应用目录部分，保留子路径
                    var relativePart = fullPath.Substring(appDir.Length).TrimStart(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                    // 使用统一的正斜杠作为路径分隔符（跨平台兼容）
                    relativePart = relativePart.Replace(Path.DirectorySeparatorChar, '/');

                    return "./" + relativePart;
                }
            }
            catch
            {
                // 转换失败，返回原始路径
            }

            return absolutePath;
        }

        /// <summary>
        /// 将相对路径转换为绝对路径
        /// </summary>
        /// <param name="path">可能是相对路径或绝对路径</param>
        /// <returns>绝对路径</returns>
        public static string ToAbsolutePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return path;

            // 如果是相对路径格式（以 ./ 或 .\ 开头）
            if (path.StartsWith("./") || path.StartsWith(".\\"))
            {
                // 去掉 ./ 前缀
                var relativePart = path.Substring(2);

                // 转换为当前系统的路径分隔符
                relativePart = relativePart.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

                return Path.Combine(AppDirectory, relativePart);
            }

            // 已经是绝对路径或其他格式，直接返回
            return path;
        }
    }
}
