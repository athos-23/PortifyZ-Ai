using System.Globalization;
using System.Windows.Data;
using System.Windows;

namespace Portify.App.Converters;

/// <summary>
/// Converter per RadioButton a due stati legati a enum:
/// <c>IsChecked="{Binding Mode, Converter={x:Static lex:EnumToBoolConverter.Instance}, ConverterParameter={x:Static enum:Mode.Folder}, Mode=TwoWay}"</c>
/// </summary>
public sealed class EnumToBoolConverter : IValueConverter
{
    public static readonly EnumToBoolConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is null) return false;
        return value.Equals(parameter);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b && parameter is not null)
            return parameter;
        return Binding.DoNothing;
    }
}

/// <summary>
/// Mostra l'elemento solo se il valore è non-null. Utile per mostrare pannelli di risultato
/// solo quando disponibile.
/// </summary>
public sealed class NullToCollapsedConverter : IValueConverter
{
    public static readonly NullToCollapsedConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is null ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
