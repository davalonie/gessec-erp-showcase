using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace centralita.Core.Services;

/// <summary>Adapta los textos de fecha usados por la API al selector de fecha de Avalonia.</summary>
public sealed class FechaTextoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string texto || string.IsNullOrWhiteSpace(texto)) return null;

        string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" };
        return DateTime.TryParseExact(texto.Trim(), formatos, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out DateTime fecha)
            ? fecha
            : null;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        DateTime? fecha = value switch
        {
            DateTime dateTime => dateTime,
            DateTimeOffset dateTimeOffset => dateTimeOffset.DateTime,
            _ => null
        };
        if (fecha is null) return string.Empty;

        return fecha.Value.ToString(string.Equals(parameter as string, "ISO", StringComparison.OrdinalIgnoreCase)
            ? "yyyy-MM-dd"
            : "dd/MM/yyyy", CultureInfo.InvariantCulture);
    }
}
