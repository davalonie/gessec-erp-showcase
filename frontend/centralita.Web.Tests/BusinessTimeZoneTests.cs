using centralita.Web.Localization;
using Xunit;

namespace centralita.Web.Tests;

public sealed class BusinessTimeZoneTests
{
    [Theory]
    [InlineData("2026-08-24T12:33:00Z", "2026-08-24T14:33:00+02:00")]
    [InlineData("2026-12-24T12:33:00Z", "2026-12-24T13:33:00+01:00")]
    public void Madrid_aplica_el_horario_de_verano_y_de_invierno(string utc, string expected)
    {
        DateTimeOffset instant = DateTimeOffset.Parse(utc);

        DateTimeOffset madrid = TimeZoneInfo.ConvertTime(instant, BusinessTimeZone.Madrid);

        Assert.Equal(DateTimeOffset.Parse(expected), madrid);
    }

    [Theory]
    [InlineData("2026-08-25T08:35:00Z", "25/08/2026 10:35")]
    [InlineData("2026-08-25T08:35:00", "25/08/2026 10:35")]
    [InlineData("2026-12-25T08:35:00+00:00", "25/12/2026 09:35")]
    public void Formateador_muestra_los_instantes_en_hora_de_Madrid(string value, string expected)
    {
        Assert.Equal(expected, MadridDateTimeFormatter.Format(value));
    }
}
