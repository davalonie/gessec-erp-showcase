namespace Centralita.Shared.Vehiculos;

public sealed class VehiculoDto
{
    public long Id { get; set; }
    public string Matricula { get; set; } = string.Empty;
    public string? FechaMatriculacion { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string? Detalles { get; set; }
}

public sealed class VehiculoRequest
{
    public string Matricula { get; set; } = string.Empty;
    public string? FechaMatriculacion { get; set; }
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string? Detalles { get; set; }
}
