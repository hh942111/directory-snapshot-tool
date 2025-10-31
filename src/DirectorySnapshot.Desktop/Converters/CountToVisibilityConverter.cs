using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DirectorySnapshot.Desktop.Converters;

/// <summary>
/// Converts a count to visibility (visible when count is 0, collapsed otherwise)
/// </summary>
public class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int count)
        {
            return count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}