using Centralita.Shared.Empleados;
using Centralita.Shared.References;
using Centralita.Shared.Vehiculos;

namespace Centralita.Shared.Patrullas;

public sealed class TurnoDto
{
    public long Id { get; set; }
    public string? FechaInicio { get; set; }
    public string? HoraInicio { get; set; }
    public string? HoraFin { get; set; }
    public string? TipoDeTurno { get; set; }
    public int? CantidadActualizacionesKm { get; set; }
}

public sealed class PatrullaDto
{
    public long Id { get; set; }
    public VehiculoDto? Vehiculo { get; set; }
    public TurnoDto? Turno { get; set; }
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }
    public EmpleadoDto? VigilanteJefe { get; set; }
    public List<EmpleadoDto>? Vigilantes { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Estado { get; set; }
}

public sealed class TurnoCreateRequest
{
    public string FechaInicio { get; set; } = string.Empty;
    public string HoraInicio { get; set; } = string.Empty;
    public string HoraFin { get; set; } = string.Empty;
    public string TipoDeTurno { get; set; } = string.Empty;
}

public sealed class PatrullaCreateRequest
{
    public long VehiculoId { get; set; }
    public long TurnoId { get; set; }
    public long UrbanizacionId { get; set; }
    public long VigilanteJefeId { get; set; }
    public List<long> VigilanteIds { get; set; } = [];
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}

public sealed class PatrullaWithShiftCreateRequest
{
    public string FechaInicio { get; set; } = string.Empty;
    public string TipoDeTurno { get; set; } = string.Empty;
    public long VehiculoId { get; set; }
    public long UrbanizacionId { get; set; }
    public long VigilanteJefeId { get; set; }
    public List<long> VigilanteIds { get; set; } = [];
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}

public class PatrullaDisponibilidadDto
{
    public HashSet<long> VehiculoIdsOcupados { get; set; } = [];
    public HashSet<long> EmpleadoIdsOcupados { get; set; } = [];
}

public sealed class PatrullaDisponibilidadSolicitudDto
{
    public int Indice { get; set; }
    public string Fecha { get; set; } = string.Empty;
    public string HoraInicio { get; set; } = string.Empty;
    public string HoraFin { get; set; } = string.Empty;
}

public sealed class PatrullaDisponibilidadResultadoDto : PatrullaDisponibilidadDto
{
    public int Indice { get; set; }
}

public sealed class PatrullaEstadisticasDto
{
    public long Total { get; set; }
    public long Futuras { get; set; }
    public long EnServicioLibre { get; set; }
    public long EnServicioOcupado { get; set; }
    public long Caducadas { get; set; }
}

public sealed class PatrullaListadoResponse
{
    public List<PatrullaDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public PatrullaEstadisticasDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = [];
}

public sealed class CuadranteResponse
{
    public List<UrbanizacionReferenciaDto> Urbanizaciones { get; set; } = [];
    public List<PatrullaDto> Patrullas { get; set; } = [];
}
