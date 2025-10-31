using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using DirectorySnapshot.Core.Interfaces;
using Microsoft.Extensions.Logging;

namespace DirectorySnapshot.Infrastructure.Services;

/// <summary>
/// Implementation of tray service for Windows system tray
/// </summary>
public class TrayService : ITrayService, IDisposable
{
    private readonly ILogger<TrayService> _logger;
    private NotifyIcon? _notifyIcon;
    private ContextMenuStrip? _contextMenu;
    private bool _disposed;

    public event EventHandler? TrayIconClicked;
    public event EventHandler? TrayIconDoubleClicked;
    public event EventHandler<string>? ContextMenuItemClicked;

    public bool IsTrayIconVisible => _notifyIcon?.Visible ?? false;

    public TrayService(ILogger<TrayService> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task InitializeAsync()
    {
        try
        {
            await Task.Run(() =>
            {
                _notifyIcon = new NotifyIcon
                {
                    Text = "Directory Snapshot",
                    Visible = false
                };

                // Set default icon
                SetDefaultIcon();

                // Create context menu
                CreateContextMenu();

                // Wire up events
                _notifyIcon.Click += OnTrayIconClick;
                _notifyIcon.DoubleClick += OnTrayIconDoubleClick;
                _notifyIcon.ContextMenuStrip = _contextMenu;
            });

            _logger.LogInformation("Tray service initialized successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize tray service");
            throw;
        }
    }

    public Task ShowTrayIconAsync()
    {
        return Task.Run(() =>
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = true;
                _logger.LogDebug("Tray icon shown");
            }
        });
    }

    public Task HideTrayIconAsync()
    {
        return Task.Run(() =>
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Visible = false;
                _logger.LogDebug("Tray icon hidden");
            }
        });
    }

    public async Task UpdateTrayIconAsync(string iconPath)
    {
        try
        {
            await Task.Run(() =>
            {
                if (_notifyIcon != null && File.Exists(iconPath))
                {
                    _notifyIcon.Icon = new Icon(iconPath);
                    _logger.LogDebug("Tray icon updated from: {IconPath}", iconPath);
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update tray icon from: {IconPath}", iconPath);
            SetDefaultIcon();
        }
    }

    public Task UpdateTooltipAsync(string tooltip)
    {
        return Task.Run(() =>
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.Text = tooltip;
                _logger.LogDebug("Tray tooltip updated: {Tooltip}", tooltip);
            }
        });
    }

    public Task ShowBalloonNotificationAsync(string title, string message, int timeout = 3000)
    {
        return Task.Run(() =>
        {
            if (_notifyIcon != null)
            {
                _notifyIcon.ShowBalloonTip(timeout, title, message, ToolTipIcon.Info);
                _logger.LogDebug("Balloon notification shown: {Title} - {Message}", title, message);
            }
        });
    }

    private void SetDefaultIcon()
    {
        try
        {
            // Create a simple default icon
            using var bitmap = new Bitmap(16, 16);
            using var graphics = Graphics.FromImage(bitmap);
            graphics.FillEllipse(Brushes.Blue, 0, 0, 16, 16);

            var handle = bitmap.GetHicon();
            if (_notifyIcon != null)
            {
                _notifyIcon.Icon = Icon.FromHandle(handle);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to set default tray icon");
        }
    }

    private void CreateContextMenu()
    {
        _contextMenu = new ContextMenuStrip();

        var showItem = new ToolStripMenuItem("Show");
        showItem.Click += (s, e) => ContextMenuItemClicked?.Invoke(this, "Show");

        var settingsItem = new ToolStripMenuItem("Settings");
        settingsItem.Click += (s, e) => ContextMenuItemClicked?.Invoke(this, "Settings");

        var separatorItem = new ToolStripSeparator();

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (s, e) => ContextMenuItemClicked?.Invoke(this, "Exit");

        _contextMenu.Items.AddRange(new ToolStripItem[]
        {
            showItem,
            settingsItem,
            separatorItem,
            exitItem
        });
    }

    private void OnTrayIconClick(object? sender, EventArgs e)
    {
        TrayIconClicked?.Invoke(this, e);
    }

    private void OnTrayIconDoubleClick(object? sender, EventArgs e)
    {
        TrayIconDoubleClicked?.Invoke(this, e);
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                _notifyIcon?.Dispose();
                _contextMenu?.Dispose();
            }
            _disposed = true;
        }
    }
}