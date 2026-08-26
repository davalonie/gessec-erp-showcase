using Centralita.Shared.References;

namespace Centralita.Shared.Llamadas;

public sealed class LlamadaDto
{
    public long Id { get; set; }
    public string? Momento { get; set; }
    public EmpleadoReferenciaDto? Operador { get; set; }
    public string? Telefono { get; set; }
    public string? Descripcion { get; set; }
    public int Duracion { get; set; }
    public long? IncidenciaAsociadaId { get; set; }
}

public sealed class LlamadaEstadisticasDto
{
    public long Total { get; set; }
    public long DuracionMediaSegundos { get; set; }
}

public sealed class LlamadaListadoResponse
{
    public List<LlamadaDto> Content { get; set; } = [];
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public LlamadaEstadisticasDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = [];
}
