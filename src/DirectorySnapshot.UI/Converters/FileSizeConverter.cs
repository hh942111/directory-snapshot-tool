using System;
using System.Globalization;
using System.Windows.Data;

namespace DirectorySnapshot.UI.Converters
{
    /// <summary>
    /// 将文件大小（字节）转换为易读格式的转换器
    /// </summary>
    public class FileSizeConverter : IValueConverter
    {
        private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB", "PB" };

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is long bytes)
            {
                return FormatFileSize(bytes);
            }

            if (value is int intBytes)
            {
                return FormatFileSize(intBytes);
            }

            return "0 B";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("FileSizeConverter does not support ConvertBack");
        }

        private static string FormatFileSize(long bytes)
        {
            if (bytes == 0)
                return "0 B";

            int unitIndex = 0;
            double size = bytes;

            while (size >= 1024 && unitIndex < SizeUnits.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{size:0.##} {SizeUnits[unitIndex]}";
        }
    }
}