using System.Globalization;
using System.Windows.Data;

namespace PhasmaStrap.UI.Converters
{
    public class SentenceCaseConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value?.ToString() ?? "";

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
