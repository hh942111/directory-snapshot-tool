using System;
using System.Diagnostics;
using System.IO;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 全局日志服务 - 负责记录所有模块的日志信息
    /// </summary>
    public static class LogService
    {
        private static readonly string LogDirectory;
        private static readonly string LogFilePath;
        private static readonly object _lockObject = new object();

        static LogService()
        {
            // 初始化日志目录和文件路径
            var appDirectory = AppDomain.CurrentDomain.BaseDirectory;
            LogDirectory = Path.Combine(appDirectory, "logs");
            LogFilePath = Path.Combine(LogDirectory, $"DirectorySnapshot_{DateTime.Now:yyyy-MM-dd}.log");

            // 确保日志目录存在
            try
            {
                if (!Directory.Exists(LogDirectory))
                {
                    Directory.CreateDirectory(LogDirectory);
                }

                // 程序启动时写入一条初始化日志
                WriteLog("[LogService] ========== 程序启动 ==========");
                WriteLog($"[LogService] 日志文件: {LogFilePath}");
            }
            catch
            {
                // 静默失败，不影响程序运行
            }
        }

        /// <summary>
        /// 写入信息日志
        /// </summary>
        public static void Info(string message)
        {
            WriteLog($"[INFO] {message}");
        }

        /// <summary>
        /// 写入警告日志
        /// </summary>
        public static void Warning(string message)
        {
            WriteLog($"[WARN] {message}");
        }

        /// <summary>
        /// 写入错误日志
        /// </summary>
        public static void Error(string message)
        {
            WriteLog($"[ERROR] {message}");
        }

        /// <summary>
        /// 写入错误日志（带异常信息）
        /// </summary>
        public static void Error(string message, Exception ex)
        {
            WriteLog($"[ERROR] {message}");
            WriteLog($"[ERROR] 异常信息: {ex.GetType().Name} - {ex.Message}");
            if (!string.IsNullOrEmpty(ex.StackTrace))
            {
                WriteLog($"[ERROR] 堆栈跟踪: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// 写入调试日志
        /// </summary>
        public static void Debug(string message)
        {
#if DEBUG
            WriteLog($"[DEBUG] {message}");
#endif
        }

        /// <summary>
        /// 获取日志文件路径
        /// </summary>
        public static string GetLogFilePath()
        {
            return LogFilePath;
        }

        /// <summary>
        /// 获取日志目录路径
        /// </summary>
        public static string GetLogDirectory()
        {
            return LogDirectory;
        }

        /// <summary>
        /// 写入日志到文件（线程安全）
        /// </summary>
        private static void WriteLog(string message)
        {
            try
            {
                var logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] {message}{Environment.NewLine}";

                // 使用锁保证线程安全
                lock (_lockObject)
                {
                    File.AppendAllText(LogFilePath, logEntry);
                }

                // 同时输出到调试窗口
                System.Diagnostics.Debug.WriteLine(message);
            }
            catch
            {
                // 静默失败，日志记录失败不应影响程序运行
            }
        }
    }
}
