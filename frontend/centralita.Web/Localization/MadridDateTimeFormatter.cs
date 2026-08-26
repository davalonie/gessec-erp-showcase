using System.Globalization;

namespace centralita.Web.Localization;

public static class MadridDateTimeFormatter
{
    public static string Format(string? value, string format = "dd/MM/yyyy HH:mm", string fallback = "—")
    {
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset instant))
        {
            return fallback;
        }

        return TimeZoneInfo.ConvertTime(instant, BusinessTimeZone.Madrid)
            .ToString(format, CultureInfo.GetCultureInfo("es-ES"));
    }
}
