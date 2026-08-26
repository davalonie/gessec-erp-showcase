namespace centralita.Web.Localization;

public static class BusinessTimeZone
{
    public static TimeZoneInfo Madrid { get; } = ResolveMadrid();

    private static TimeZoneInfo ResolveMadrid()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid");
        }
        catch (TimeZoneNotFoundException)
        {
            // Compatibilidad con hosts Windows que no tengan habilitada la
            // conversión automática de identificadores IANA.
            return TimeZoneInfo.FindSystemTimeZoneById("Romance Standard Time");
        }
    }
}
