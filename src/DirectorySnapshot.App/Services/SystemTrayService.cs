using System;
using System.Windows;
using Hardcodet.Wpf.TaskbarNotification;

namespace DirectorySnapshot.App.Services;

public class SystemTrayService : IDisposable
{
    private TaskbarIcon? _notifyIcon;
    private readonly MainWindow _mainWindow;
    private static SystemTrayService? _instance;
    private static readonly object _lock = new object();

    public SystemTrayService(MainWindow mainWindow)
    {
        lock (_lock)
        {
            if (_instance != null)
            {
                throw new InvalidOperationException("SystemTrayService实例已存在。请确保只创建一个实例。");
            }
            _instance = this;
        }
        _mainWindow = mainWindow;
        Console.WriteLine("[TRAY DEBUG] SystemTrayService 构造函数被调用");
    }

    public void Initialize()
    {
        Console.WriteLine("[TRAY DEBUG] Initialize() 被调用");
        if (_notifyIcon != null)
        {
            Console.WriteLine("[TRAY DEBUG] 托盘图标已存在，跳过初始化");
            return; // 已经初始化过了
        }

        Console.WriteLine("[TRAY DEBUG] 创建新的 TaskbarIcon");

        // 加载自定义图标
        var iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app_icon.ico");
        System.Drawing.Icon? customIcon = null;
        if (System.IO.File.Exists(iconPath))
        {
            customIcon = new System.Drawing.Icon(iconPath);
        }

        _notifyIcon = new TaskbarIcon
        {
            Icon = customIcon ?? System.Drawing.SystemIcons.Application,
            ToolTipText = "目录快照工具"
        };

        _notifyIcon.TrayLeftMouseDown += (s, e) =>
        {
            if (_mainWindow.IsVisible)
            {
                _mainWindow.Hide();
            }
            else
            {
                _mainWindow.Show();
                _mainWindow.WindowState = WindowState.Normal;
                _mainWindow.Activate();
            }
        };

        // 创建右键菜单
        var contextMenu = new System.Windows.Controls.ContextMenu();

        var showItem = new System.Windows.Controls.MenuItem { Header = "显示主窗口" };
        showItem.Click += (s, e) =>
        {
            _mainWindow.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        };

        var exitItem = new System.Windows.Controls.MenuItem { Header = "退出" };
        exitItem.Click += (s, e) => _mainWindow.ReallyClose();

        contextMenu.Items.Add(showItem);
        contextMenu.Items.Add(new System.Windows.Controls.Separator());
        contextMenu.Items.Add(exitItem);

        _notifyIcon.ContextMenu = contextMenu;
    }

    public void ShowBalloonTip(string title, string message)
    {
        _notifyIcon?.ShowBalloonTip(title, message, BalloonIcon.Info);
    }

    public void Dispose()
    {
        lock (_lock)
        {
            _notifyIcon?.Dispose();
            _instance = null;
        }
    }
}