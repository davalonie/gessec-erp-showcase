using System;
using System.Collections.Generic;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Modules.Empleados.Services;

namespace centralita.Modules.Llamadas.Services;

public sealed class LlamadaDto
{
    public long Id { get; set; }
    public string? Momento { get; set; }              // ISO "yyyy-MM-ddTHH:mm:ss"
    public EmpleadoDto? Operador { get; set; }         // reutiliza el EmpleadoDto de Empleados
    public string? Telefono { get; set; }
    public string? Descripcion { get; set; }
    public int Duracion { get; set; }                  // segundos
    public long? IncidenciaAsociadaId { get; set; }
}

/// <summary>Totales globales de llamadas (embebidos en /llamadas/listado).</summary>
public sealed class LlamadaEstadisticasApiDto
{
    public long Total { get; set; }
    public long DuracionMediaSegundos { get; set; }
}

/// <summary>Respuesta de <c>GET /llamadas/listado</c>: página (filtrada) + estadísticas + operadores.</summary>
public sealed class LlamadaListadoRespuesta
{
    public List<LlamadaDto> Content { get; set; } = new();
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public LlamadaEstadisticasApiDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = new();
}

public sealed class LlamadasApiService
{
    private const string Endpoint = "llamadas";
    private readonly Centralita.ApiClient.LlamadasApiClient _client;

    public LlamadasApiService(Centralita.ApiClient.LlamadasApiClient client) => _client = client;

    public async Task<List<LlamadaDto>> GetLlamadasAsync()
    {
        List<Centralita.Shared.Llamadas.LlamadaDto> result = await _client.GetAllAsync();
        return result.ConvertAll(Map);
    }

    /// <summary>Listado paginado con filtros en servidor + estadísticas + operadores para el combo.</summary>
    public async Task<LlamadaListadoRespuesta> GetListadoAsync(
        int page, int size, string? busqueda, string? operador)
    {
        try
        {
            Centralita.Shared.Llamadas.LlamadaListadoResponse result =
                await _client.GetListAsync(page, size, busqueda, operador);
            return new LlamadaListadoRespuesta
            {
                Content = result.Content.ConvertAll(Map), Number = result.Number, Size = result.Size,
                TotalElements = result.TotalElements, TotalPages = result.TotalPages,
                Estadisticas = new LlamadaEstadisticasApiDto
                { Total = result.Estadisticas.Total, DuracionMediaSegundos = result.Estadisticas.DuracionMediaSegundos },
                OpcionesFiltro = result.OpcionesFiltro
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error("Listado de llamadas", ex);
            throw;
        }
    }

    private static LlamadaDto Map(Centralita.Shared.Llamadas.LlamadaDto value) => new()
    {
        Id = value.Id, Momento = value.Momento, Telefono = value.Telefono,
        Descripcion = value.Descripcion, Duracion = value.Duracion,
        IncidenciaAsociadaId = value.IncidenciaAsociadaId,
        Operador = value.Operador is null ? null : new EmpleadoDto
        { Id = value.Operador.Id, Nombre = value.Operador.Nombre, Apellidos = value.Operador.Apellidos }
    };
}
