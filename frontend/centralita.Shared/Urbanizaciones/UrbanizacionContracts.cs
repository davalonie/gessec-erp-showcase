using Centralita.Shared.References;

namespace Centralita.Shared.Urbanizaciones;

public sealed class UrbanizacionCreateRequest { public string Nombre { get; set; } = string.Empty; }

public sealed class ContratoDto
{
    public long Id { get; set; }
    public int? NumMinPatrullasSemanales { get; set; }
    public int? TiempoRespuesta { get; set; }
    public double? PenalizacionEconomica { get; set; }
    public string? FechaContratacion { get; set; }
    public string? FechaFin { get; set; }
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }
}

public sealed class ContratoCreateRequest
{
    public int NumMinPatrullasSemanales { get; set; }
    public int TiempoRespuesta { get; set; }
    public double PenalizacionEconomica { get; set; }
    public string FechaContratacion { get; set; } = string.Empty;
    public string FechaFin { get; set; } = string.Empty;
    public long UrbanizacionId { get; set; }
}

public sealed class UrbanizacionEstadisticasDto
{
    public long Total { get; set; }
    public long ZonasTotales { get; set; }
    public long ConContrato { get; set; }
}

public sealed class UrbanizacionListadoDto
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int NumResidencias { get; set; }
    public int NumZonasComunes { get; set; }
    public string? ContratoEstado { get; set; }
    public string? ContratoInicio { get; set; }
    public string? ContratoFin { get; set; }
    public int? NumMinPatrullas { get; set; }
    public int? TiempoRespuesta { get; set; }
    public double? Penalizacion { get; set; }
}

public sealed class UrbanizacionListadoResponse
{
    public List<UrbanizacionListadoDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public UrbanizacionEstadisticasDto Estadisticas { get; set; } = new();
}

public sealed class ZonaListadoDto
{
    public long Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
}

public sealed class ResidenciaCreateRequest
{
    public long UrbanizacionId { get; set; }
    public string Direccion { get; set; } = string.Empty;
}

public sealed class ZonaComunCreateRequest
{
    public long UrbanizacionId { get; set; }
    public string? Descripcion { get; set; }
}
