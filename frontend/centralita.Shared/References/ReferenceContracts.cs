namespace Centralita.Shared.References;

public sealed class UrbanizacionReferenciaDto
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public sealed class ResidenciaReferenciaDto
{
    public long Id { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }
}

public sealed class EmpleadoReferenciaDto
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
}

public sealed class EventoReferenciaDto
{
    public long Id { get; set; }
    public string? Momento { get; set; }
}

public sealed class ZonaReferenciaDto
{
    public long Id { get; set; }
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }
    public string? Direccion { get; set; }
    public string? Descripcion { get; set; }
}

public sealed class PatrullaReferenciaDto { public long Id { get; set; } }
