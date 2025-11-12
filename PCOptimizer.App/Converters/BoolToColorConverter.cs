using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace PCOptimizer.App.Converters
{
    public class BoolToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                // Green if true, Gray if false
                return boolValue ?
                    Color.FromRgb(0, 200, 150) :  // #00C896 (Green)
                    Color.FromRgb(153, 153, 153);  // #999999 (Gray)
            }
            return Color.FromRgb(153, 153, 153);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
