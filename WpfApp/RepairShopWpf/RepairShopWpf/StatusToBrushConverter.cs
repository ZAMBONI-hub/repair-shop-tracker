using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace RepairShopWpf
{
    public class StatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            var status = (RepairStatus)value;
            switch (status)
            {
                case RepairStatus.Принята: return new SolidColorBrush(Color.FromRgb(0x2D, 0x6C, 0xDF));
                case RepairStatus.ВРемонт: return new SolidColorBrush(Color.FromRgb(0xE6, 0xA2, 0x3C));
                case RepairStatus.Готова: return new SolidColorBrush(Color.FromRgb(0x2E, 0x9E, 0x5B));
                case RepairStatus.Выдана: return new SolidColorBrush(Color.FromRgb(0x6C, 0x75, 0x7D));
                case RepairStatus.Отказ: return new SolidColorBrush(Color.FromRgb(0xD9, 0x53, 0x4F));
                default: return Brushes.Gray;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }
}