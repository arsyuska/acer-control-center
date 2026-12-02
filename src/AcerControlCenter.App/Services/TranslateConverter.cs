using System.Globalization;
using System.Windows.Data;

namespace AcerControlCenter.App.Services;

/// <summary>Translates a key that comes from data. The second binding only triggers refresh on language change.</summary>
public sealed class TranslateConverter : IMultiValueConverter
{
    public static TranslateConverter Instance { get; } = new();

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) =>
        values.Length > 0 && values[0] is string key ? Localizer.Instance[key] : "";

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
