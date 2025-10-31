using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DirectorySnapshot.UI.Converters
{
    /// <summary>
    /// 将数量转换为可见性的转换器
    /// </summary>
    public class CountToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            int count = 0;

            if (value is int intValue)
                count = intValue;
            else if (value is System.Collections.ICollection collection)
                count = collection.Count;
            else if (int.TryParse(value?.ToString(), out var parsed))
                count = parsed;

            // 如果参数是"inverse"，则反转逻辑
            bool inverse = parameter?.ToString()?.ToLower() == "inverse";

            bool isVisible = inverse ? count == 0 : count > 0;
            return isVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException("CountToVisibilityConverter does not support ConvertBack");
        }
    }
}