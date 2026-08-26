namespace Centralita.Shared.CentroOperativo;

public sealed class ResidenteTelefonoDto
{
    public long Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public long ResidenciaId { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string Urbanizacion { get; set; } = string.Empty;
}

public sealed class IncidenciaTelefonoRequest
{
    public string Telefono { get; set; } = string.Empty;
    public string Tipo { get; set; } = "SOLICITUD_ASISTENCIA";
    public string Prioridad { get; set; } = "MEDIA";
    public string? Descripcion { get; set; }
    public int Duracion { get; set; }
    public long? ZonaId { get; set; }
    public string? Notificante { get; set; }
}

public sealed class IncidenciaTelefonoResponse { public long LlamadaId { get; set; } public long IncidenciaId { get; set; } }
public sealed class CentroOperativoResumenDto
{
    public CentroOperativoEstadisticasDto Estadisticas { get; set; } = new();
    public List<CentroActivacionDto> Activaciones { get; set; } = [];
    public List<CentroIncidenciaDto> Incidencias { get; set; } = [];
    public List<CentroPatrullaDto> PatrullasDisponibles { get; set; } = [];
}
public sealed class CentroOperativoEstadisticasDto { public long AlarmasTotal { get; set; } public long ActivacionesPendientes { get; set; } public long IncidenciasActivas { get; set; } public long PatrullasDisponibles { get; set; } }
public sealed class CentroActivacionDto { public long Id { get; set; } public string? Momento { get; set; } public string? Estado { get; set; } public string? Tipo { get; set; } public bool Activa { get; set; } public double? Latitud { get; set; } public double? Longitud { get; set; } public long UrbanizacionId { get; set; } public string Urbanizacion { get; set; } = string.Empty; }
public sealed class CentroIncidenciaDto { public long Id { get; set; } public string? Tipo { get; set; } public string? Prioridad { get; set; } public long? PatrullaId { get; set; } public long UrbanizacionId { get; set; } public string Urbanizacion { get; set; } = string.Empty; }
public sealed class CentroPatrullaDto { public long Id { get; set; } public long UrbanizacionId { get; set; } public string Urbanizacion { get; set; } = string.Empty; public long VehiculoId { get; set; } public string Matricula { get; set; } = string.Empty; public long ResponsableId { get; set; } public string ResponsableNombre { get; set; } = string.Empty; public string ResponsableApellidos { get; set; } = string.Empty; }
