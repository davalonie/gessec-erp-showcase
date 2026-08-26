using System;
using centralita.Modules.Incidencias.ViewModels;
using Xunit;

namespace centralita.Tests;

public sealed class IncidenciaItemTests
{
    [Fact]
    public void Sla_compara_instantes_y_no_horas_civiles_de_zonas_distintas()
    {
        IncidenciaItem item = new()
        {
            MomentoEventoIso = "2026-08-26T15:47:00Z",
            Ahora = new DateTimeOffset(2026, 8, 26, 17, 53, 0, TimeSpan.FromHours(2)),
            TiempoRespuestaObjetivoMinutos = 15
        };

        Assert.Equal(6, item.TiempoTranscurridoMinutos);
        Assert.False(item.SlaIncumplido);
        Assert.Equal("9 min restantes", item.SlaTexto);
    }

    [Fact]
    public void Sla_usa_el_instante_de_llegada_si_ya_esta_registrado()
    {
        IncidenciaItem item = new()
        {
            MomentoEventoIso = "2026-08-26T15:47:00+00:00",
            MomentoLlegadaIso = "2026-08-26T18:02:00+02:00",
            Ahora = new DateTimeOffset(2026, 8, 26, 20, 0, 0, TimeSpan.FromHours(2)),
            TiempoRespuestaObjetivoMinutos = 10
        };

        Assert.Equal(15, item.TiempoTranscurridoMinutos);
        Assert.True(item.SlaIncumplido);
        Assert.Equal("Superado por 5 min", item.SlaTexto);
    }
}
