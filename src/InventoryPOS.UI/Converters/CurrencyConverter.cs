using System.Globalization;
using System.Windows.Data;

namespace InventoryPOS.UI.Converters;

public class CurrencyConverter : IValueConverter
{
    private static readonly CultureInfo LkrCulture = new CultureInfo("si-LK");

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is decimal decimalVal)
        {
            return $"Rs. {decimalVal:N2}";
        }
        return "Rs. 0.00";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
