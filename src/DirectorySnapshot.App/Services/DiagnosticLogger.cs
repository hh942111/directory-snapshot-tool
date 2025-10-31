using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace DirectorySnapshot.App.Services
{
    /// <summary>
    /// 诊断日志服务 - 用于调试窗口焦点和截图问题
    /// </summary>
    public static class DiagnosticLogger
    {
        private static readonly object _lock = new object();
        private static readonly string _logPath;

        static DiagnosticLogger()
        {
            var logDir = PathManager.LogsDirectory;
            _logPath = Path.Combine(logDir, $"diagnostic_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        }

        public static void Log(string message, [CallerMemberName] string caller = "", [CallerFilePath] string file = "", [CallerLineNumber] int line = 0)
        {
            try
            {
                var fileName = Path.GetFileName(file);
                var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
                var threadId = System.Threading.Thread.CurrentThread.ManagedThreadId;
                var logMessage = $"[{timestamp}] [T{threadId:D3}] [{fileName}:{line}] {caller}() - {message}";

                lock (_lock)
                {
                    File.AppendAllText(_logPath, logMessage + Environment.NewLine);
                }

                // 同时输出到调试窗口
                System.Diagnostics.Debug.WriteLine(logMessage);
            }
            catch
            {
                // 忽略日志错误
            }
        }

        public static void LogWindowState(string context, IntPtr hWnd)
        {
            var foregroundWindow = Helpers.WindowHelper.GetCurrentForegroundWindow();
            var isForeground = hWnd == foregroundWindow;
            var hWndValue = hWnd.ToString("X");
            var foregroundValue = foregroundWindow.ToString("X");

            Log($"{context} - hWnd: 0x{hWndValue}, IsForeground: {isForeground}, CurrentForeground: 0x{foregroundValue}");
        }

        public static string GetLogPath() => _logPath;
    }
}
