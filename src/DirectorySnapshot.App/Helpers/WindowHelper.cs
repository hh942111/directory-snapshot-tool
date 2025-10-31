using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace DirectorySnapshot.App.Helpers
{
    public static class WindowHelper
    {
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr SetFocus(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int dwProcessId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);

        private const int SW_SHOW = 5;
        private const int SW_RESTORE = 9;

        /// <summary>
        /// 获取当前前台窗口的句柄
        /// </summary>
        public static IntPtr GetCurrentForegroundWindow()
        {
            return GetForegroundWindow();
        }

        /// <summary>
        /// 恢复指定句柄的窗口到前台
        /// </summary>
        public static void RestoreForegroundWindow(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;

            try
            {
                // 允许设置前台窗口
                AllowSetForegroundWindow(-1);

                // 显示窗口
                ShowWindow(hWnd, SW_RESTORE);
                ShowWindow(hWnd, SW_SHOW);

                // 置顶并设置焦点
                BringWindowToTop(hWnd);
                SetForegroundWindow(hWnd);
                SetFocus(hWnd);
            }
            catch
            {
                // 静默处理错误
            }
        }

        /// <summary>
        /// 强制激活窗口，确保显示在最前端（包括全屏游戏之上）并获得焦点
        /// </summary>
        public static void ForceActivateWindow(Window window)
        {
            if (window == null) return;

            try
            {
                // 设置窗口为置顶
                window.Topmost = true;

                // 显示并激活窗口
                window.Show();
                window.Activate();

                // 获取窗口句柄
                var windowHandle = new WindowInteropHelper(window).Handle;
                if (windowHandle != IntPtr.Zero)
                {
                    // 获取当前前台窗口
                    IntPtr foregroundWindow = GetForegroundWindow();

                    // 获取前台窗口的线程ID
                    uint foregroundThreadId = 0;
                    uint currentThreadId = 0;

                    if (foregroundWindow != IntPtr.Zero)
                    {
                        foregroundThreadId = GetWindowThreadProcessId(foregroundWindow, out _);
                        currentThreadId = GetWindowThreadProcessId(windowHandle, out _);

                        // 附加到前台窗口的线程，这样可以设置焦点
                        if (foregroundThreadId != currentThreadId && foregroundThreadId != 0)
                        {
                            AttachThreadInput(currentThreadId, foregroundThreadId, true);
                        }
                    }

                    // 允许设置前台窗口
                    AllowSetForegroundWindow(-1);

                    // 显示窗口
                    ShowWindow(windowHandle, SW_RESTORE);
                    ShowWindow(windowHandle, SW_SHOW);

                    // 置顶并设置焦点
                    BringWindowToTop(windowHandle);
                    SetForegroundWindow(windowHandle);
                    SetFocus(windowHandle);

                    // 再次激活确保焦点
                    window.Activate();
                    window.Focus();

                    // 分离线程
                    if (foregroundThreadId != 0 && foregroundThreadId != currentThreadId)
                    {
                        AttachThreadInput(currentThreadId, foregroundThreadId, false);
                    }
                }

                // 窗口激活后短暂延迟，然后取消置顶，允许用户切换窗口
                // 使用较短的延迟确保窗口已经显示出来，但又不会一直保持置顶
                window.Dispatcher.BeginInvoke(new Action(() =>
                {
                    window.Topmost = false;
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
            catch
            {
                // 静默处理错误
            }
        }
    }
}
