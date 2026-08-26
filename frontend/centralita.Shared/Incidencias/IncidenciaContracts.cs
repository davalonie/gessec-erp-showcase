using Centralita.Shared.References;

namespace Centralita.Shared.Incidencias;

public sealed class IncidenciaDto
{
    public long Id { get; set; }
    public EventoReferenciaDto? Evento { get; set; }
    public ZonaReferenciaDto? Zona { get; set; }
    public PatrullaReferenciaDto? Patrulla { get; set; }
    public string? Tipo { get; set; }
    public string? Prioridad { get; set; }
    public string? Descripcion { get; set; }
    public string? DescripcionZona { get; set; }
    public bool? AutoAsignada { get; set; }
    public string? MomentoAceptacionAlerta { get; set; }
    public string? MomentoLlegadaLugar { get; set; }
    public string? Estado { get; set; }
    public string? MomentoResolucion { get; set; }
    public string? InformeResolucion { get; set; }
    public string? ResueltaPor { get; set; }
    public string? OrigenResolucion { get; set; }
    public int? TiempoRespuestaObjetivoMinutos { get; set; }
    public string? Origen { get; set; }
    public string? Notificante { get; set; }
}

public sealed class IncidenciaEstadisticasDto
{
    public long Total { get; set; }
    public long Abiertas { get; set; }
    public long EnAtencion { get; set; }
    public long Resueltas { get; set; }
    public long PrioridadAlta { get; set; }
}

public sealed class IncidenciaListadoResponse
{
    public List<IncidenciaDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public IncidenciaEstadisticasDto Estadisticas { get; set; } = new();
}

public sealed class IncidenciaCreateRequest
{
    public long EventoId { get; set; }
    public long ZonaId { get; set; }
    public long? PatrullaId { get; set; }
    public string Tipo { get; set; } = "ALARMA_ACTIVA";
    public string Prioridad { get; set; } = "MEDIA";
    public string? Descripcion { get; set; }
    public string? DescripcionZona { get; set; }
    public bool AutoAsignada { get; set; }
}
