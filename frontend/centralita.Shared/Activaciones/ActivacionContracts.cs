using Centralita.Shared.References;

namespace Centralita.Shared.Activaciones;

public sealed class AlarmaDto
{
    public long Id { get; set; }
    public ZonaReferenciaDto? Zona { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public bool ActivacionManual { get; set; }
    public bool Activa { get; set; } = true;
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}

public sealed class AlarmaWriteRequest
{
    public long ZonaId { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public bool ActivacionManual { get; set; }
    public bool? Activa { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}
public sealed class AlarmaStateRequest { public bool Activa { get; set; } }

public sealed class AlarmaEstadisticasDto
{
    public long Total { get; set; }
    public long Activas { get; set; }
    public long Manuales { get; set; }
}

public sealed class AlarmaListadoResponse
{
    public List<AlarmaDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public AlarmaEstadisticasDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = [];
}

public sealed class ActivacionDto
{
    public long Id { get; set; }
    public AlarmaDto? Alarma { get; set; }
    public string? EstadoActivacion { get; set; }
    public string? Momento { get; set; }
    public string? UltimoDisparo { get; set; }
    public long? IncidenciaAsociadaId { get; set; }
}

public sealed class ActivacionEstadisticasDto
{
    public long Total { get; set; }
    public long Recibidas { get; set; }
    public long EnProceso { get; set; }
    public long Terminadas { get; set; }
}

public sealed class ActivacionListadoResponse
{
    public List<ActivacionDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public ActivacionEstadisticasDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = [];
}
