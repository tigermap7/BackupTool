using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace BackupTool.Converters
{
    /// <summary>
    /// 백업 주기에 따라 Visibility를 변환하는 Converter
    /// </summary>
    public class FrequencyToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string frequency)
            {
                // Weekly일 때만 요일 선택을 표시
                return frequency.Equals("Weekly", StringComparison.OrdinalIgnoreCase) 
                    ? Visibility.Visible 
                    : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
