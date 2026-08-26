namespace centralita.Core.Models;

/// <summary>Contratos de referencia compartidos por los clientes tipados.</summary>
public sealed class UrbanizacionReferenciaDto
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public sealed class EmpleadoReferenciaDto
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string NombreCompleto => $"{Nombre} {Apellidos}".Trim();
}
