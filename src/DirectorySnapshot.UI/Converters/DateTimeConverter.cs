using System;
using System.Globalization;
using System.Windows.Data;

namespace DirectorySnapshot.UI.Converters
{
    /// <summary>
    /// 将DateTime转换为易读格式的转换器
    /// </summary>
    public class DateTimeConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is DateTime dateTime)
            {
                var format = parameter as string ?? "yyyy-MM-dd HH:mm:ss";

                // 如果是今天，显示相对时间
                if (dateTime.Date == DateTime.Today)
                {
                    var timeSpan = DateTime.Now - dateTime;

                    if (timeSpan.TotalMinutes < 1)
                        return "刚刚";
                    if (timeSpan.TotalMinutes < 60)
                        return $"{(int)timeSpan.TotalMinutes} 分钟前";
                    if (timeSpan.TotalHours < 24)
                        return $"{(int)timeSpan.TotalHours} 小时前";
                }

                // 如果是昨天
                if (dateTime.Date == DateTime.Today.AddDays(-1))
                {
                    return $"昨天 {dateTime:HH:mm}";
                }

                // 如果是本周内
                if (dateTime > DateTime.Today.AddDays(-7))
                {
                    var dayName = dateTime.ToString("dddd", new CultureInfo("zh-CN"));
                    return $"{dayName} {dateTime:HH:mm}";
                }

                // 其他情况
                return dateTime.ToString(format);
            }

            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (DateTime.TryParse(value?.ToString(), out var result))
            {
                return result;
            }

            return DateTime.MinValue;
        }
    }
}