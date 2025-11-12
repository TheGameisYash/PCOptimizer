using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PCOptimizer.App.Converters
{
    /// <summary>
    /// Converts collection count to Visibility
    /// Shows element when count is 0, hides when count > 0
    /// </summary>
    public class CountToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is int count)
            {
                // Show when count is 0, hide when count > 0
                return count == 0 ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
