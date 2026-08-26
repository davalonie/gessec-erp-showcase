using System;
using System.Globalization;

namespace centralita.Core.Services;

public static class FechaHoraApp
{
    public static DateTimeOffset ConvertirDesdeUtc(string iso)
    {
        DateTimeOffset instant = DateTimeOffset.Parse(
            iso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
        string configured = ConfiguracionApp.Cargar().ZonaHoraria;
        try
        {
            return TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(configured));
        }
        catch (TimeZoneNotFoundException) { return instant.ToLocalTime(); }
        catch (InvalidTimeZoneException) { return instant.ToLocalTime(); }
    }

    public static string Formatear(string? iso, string formato, string vacio = "-") =>
        string.IsNullOrWhiteSpace(iso) ? vacio : ConvertirDesdeUtc(iso).ToString(formato);
}
