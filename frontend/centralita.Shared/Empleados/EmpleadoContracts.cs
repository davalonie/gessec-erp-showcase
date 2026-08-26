using System.Text.Json.Serialization;

namespace Centralita.Shared.Empleados;

public sealed class EmpleadoDto
{
    public long Id { get; set; }
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Domicilio { get; set; } = string.Empty;
    public string? FechaAltaEmpresa { get; set; }
    public string? TipoEmpleado { get; set; }
}

public sealed class EmpleadoCreateRequest
{
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Domicilio { get; set; } = string.Empty;
    public string TipoEmpleado { get; set; } = string.Empty;
}

public sealed class EmpleadoListadoDto
{
    public long Id { get; set; }
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Domicilio { get; set; } = string.Empty;
    public string? FechaAltaEmpresa { get; set; }
    public string? TipoEmpleado { get; set; }
    public long? CuentaId { get; set; }
    public string? Username { get; set; }
    public string? Authority { get; set; }
    public bool? CuentaActiva { get; set; }
    public string? UltimaHabCategoria { get; set; }
    public string? UltimaHabCaducidad { get; set; }
    public string? Situacion { get; set; }
    public string? SituacionDesde { get; set; }
    public string? SituacionHasta { get; set; }
}

public sealed class EmpleadoEstadisticasDto
{
    public long Total { get; set; }
    public long Ausencias { get; set; }
    public long ConCuenta { get; set; }
    public long Activos => Total - Ausencias;
}

public sealed class EmpleadoListadoResponse
{
    public List<EmpleadoListadoDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public EmpleadoEstadisticasDto Estadisticas { get; set; } = new();
}

public class DisponibilidadDetalleDto
{
    public long Id { get; set; }
    public string? TipoDisponibilidad { get; set; }
    public string? FechaInicio { get; set; }
    public string? FechaFin { get; set; }
    public bool Aprobada { get; set; }
}

public class HabilitacionDetalleDto
{
    public long Id { get; set; }
    public string? FechaObtencion { get; set; }
    public string? FechaCaducidad { get; set; }
    public string? CategoriaProfesional { get; set; }
}

public sealed class EmpleadoDetalleDto
{
    public List<DisponibilidadDetalleDto> Disponibilidades { get; set; } = [];
    public List<HabilitacionDetalleDto> Habilitaciones { get; set; } = [];
}

public sealed class DisponibilidadCreateRequest
{
    public string TipoDisponibilidad { get; set; } = string.Empty;
    public string FechaInicio { get; set; } = string.Empty;
    public string? FechaFin { get; set; }
    public bool Aprobada { get; set; } = true;
    public long EmpleadoId { get; set; }
}

public sealed class HabilitacionCreateRequest
{
    public string FechaObtencion { get; set; } = string.Empty;
    public string FechaCaducidad { get; set; } = string.Empty;
    public string CategoriaProfesional { get; set; } = string.Empty;
    public long EmpleadoId { get; set; }
}

public sealed class CuentaCreateRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;
    public long? EmpleadoId { get; set; }
}

public sealed class CuentaDto
{
    public long Id { get; set; }
    public string? Username { get; set; }
    public bool Activa { get; set; }
    [JsonPropertyName("cambiarContraseña")]
    public bool CambiarContrasena { get; set; }
    public string? Authority { get; set; }
    public EmpleadoDto? Empleado { get; set; }
}

public sealed class DisponibilidadDto : DisponibilidadDetalleDto
{
    public EmpleadoDto? Empleado { get; set; }
}

public sealed class HabilitacionDto : HabilitacionDetalleDto
{
    public EmpleadoDto? Empleado { get; set; }
}

public sealed class CuentaUpdateRequest
{
    public string? Username { get; set; }
    public string? Password { get; set; }
    public bool? Activa { get; set; }
    public string? Authority { get; set; }
    public long? EmpleadoId { get; set; }
}
