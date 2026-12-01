using System.Globalization;
using System.Windows.Data;
using InventoryPOS.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryPOS.UI.Converters;

public class CurrencyConverter : IValueConverter
{
    private static ISettingsService? _settingsService;

    public static void Initialize(ISettingsService settingsService)
    {
        _settingsService = settingsService;
    }

    private static ISettingsService? GetSettingsService()
    {
        if (_settingsService == null && App.ServiceProvider != null)
        {
            _settingsService = App.ServiceProvider.GetService<ISettingsService>();
        }
        return _settingsService;
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var symbol = GetSettingsService()?.CurrencySymbol ?? string.Empty;
        var prefix = string.IsNullOrWhiteSpace(symbol) ? string.Empty : $"{symbol} ";

        if (value is decimal decimalVal)
        {
            return $"{prefix}{decimalVal:N2}";
        }
        if (value is double doubleVal)
        {
            return $"{prefix}{doubleVal:N2}";
        }
        if (value is float floatVal)
        {
            return $"{prefix}{floatVal:N2}";
        }
        if (value is int intVal)
        {
            return $"{prefix}{intVal:N2}";
        }
        if (value is long longVal)
        {
            return $"{prefix}{longVal:N2}";
        }

        return $"{prefix}0.00";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
