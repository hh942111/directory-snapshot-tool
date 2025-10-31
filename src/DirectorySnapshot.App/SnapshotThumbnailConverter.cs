using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace DirectorySnapshot.App;

public class SnapshotThumbnailConverter : IValueConverter
{
    public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string snapshotName && !string.IsNullOrEmpty(snapshotName))
        {
            try
            {
                var config = AppConfig.Load();
                var snapshotsDir = config.SnapshotStorageDirectory;

                var screenshotPath = Path.Combine(snapshotsDir, snapshotName, "_screenshot.png");

                if (File.Exists(screenshotPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bitmap.UriSource = new Uri(screenshotPath, UriKind.Absolute);
                    bitmap.DecodePixelWidth = 80; // 中等缩略图
                    bitmap.EndInit();
                    bitmap.Freeze(); // 冻结以支持跨线程访问
                    return bitmap;
                }
            }
            catch
            {
                // 如果加载失败，返回null
            }
        }

        return null;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}