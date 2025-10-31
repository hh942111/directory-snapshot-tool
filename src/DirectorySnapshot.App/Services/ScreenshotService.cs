using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;

namespace DirectorySnapshot.App.Services;

public class ScreenshotService
{
    public string CaptureScreenshot(string savePath)
    {
        try
        {
            // 获取主屏幕尺寸
            var primaryScreen = Screen.PrimaryScreen ?? throw new InvalidOperationException("无法获取主屏幕信息");
            var bounds = primaryScreen.Bounds;

            // 创建位图
            using var bitmap = new Bitmap(bounds.Width, bounds.Height);
            using var graphics = Graphics.FromImage(bitmap);

            // 截取屏幕
            graphics.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size);

            // 确保目录存在
            var directory = Path.GetDirectoryName(savePath);
            if (directory != null && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            // 保存截图
            bitmap.Save(savePath, ImageFormat.Png);

            return savePath;
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"截图失败: {ex.Message}", ex);
        }
    }

    public string CaptureScreenshotToTempFile()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"screenshot_{DateTime.Now:yyyyMMdd_HHmmss}.png");
        return CaptureScreenshot(tempPath);
    }
}