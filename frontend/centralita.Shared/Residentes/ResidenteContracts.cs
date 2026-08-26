using Centralita.Shared.References;

namespace Centralita.Shared.Residentes;

public sealed class ResidenteDto
{
    public long Id { get; set; }
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public ResidenciaReferenciaDto? Residencia { get; set; }
}

public sealed class ResidenteRequest
{
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public long ResidenciaId { get; set; }
}
