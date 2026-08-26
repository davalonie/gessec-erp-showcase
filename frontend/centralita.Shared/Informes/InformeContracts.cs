using System.Text.Json;
using System.Text.Json.Serialization;

namespace Centralita.Shared.Informes;

public sealed class InformeListadoDto
{
    public string Archivo { get; set; } = string.Empty;
    [JsonPropertyName("tamano_bytes")] public long TamanoBytes { get; set; }
    public string Modificado { get; set; } = string.Empty;
}
public sealed class InformeListadoResponse { public bool Ok { get; set; } public List<InformeListadoDto> Informes { get; set; } = []; }
public sealed class InformeGeneradoResponse
{
    public bool Ok { get; set; } public string Tipo { get; set; } = string.Empty; public string Desde { get; set; } = string.Empty;
    public string Hasta { get; set; } = string.Empty; public string Archivo { get; set; } = string.Empty;
    [JsonPropertyName("generado_en")] public string GeneradoEn { get; set; } = string.Empty;
    public Dictionary<string, JsonElement>? Resumen { get; set; }
}
public sealed class InformeTrabajoResponse
{
    public string Id { get; set; } = string.Empty; public string Estado { get; set; } = string.Empty;
    public string? Mensaje { get; set; } public InformeGeneradoResponse? Resultado { get; set; }
}
