using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Core.Models;

namespace centralita.Modules.Incidencias.Services;

public sealed class IncidenciaDto
{
    public long Id { get; set; }
    public EventoRefDto? Evento { get; set; }
    public ZonaRefDto? Zona { get; set; }
    public PatrullaRefDto? Patrulla { get; set; }
    public string? Tipo { get; set; }               // ACCIDENTE, INUNDACION, ...
    public string? Prioridad { get; set; }          // ALTA, MEDIA, BAJA
    public string? Descripcion { get; set; }
    public string? DescripcionZona { get; set; }
    public bool? AutoAsignada { get; set; }
    public string? MomentoAceptacionAlerta { get; set; }
    public string? MomentoLlegadaLugar { get; set; }
    public string? Estado { get; set; }
    public string? MomentoResolucion { get; set; }
    public string? InformeResolucion { get; set; }
    public string? ResueltaPor { get; set; }
    public string? OrigenResolucion { get; set; }
    public int? TiempoRespuestaObjetivoMinutos { get; set; }
    public string? Origen { get; set; }
    public string? Notificante { get; set; }
}

public sealed class EventoRefDto
{
    public long Id { get; set; }
    public string? Momento { get; set; }
}

public sealed class ZonaRefDto
{
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }
    public string? Direccion { get; set; }           // residencia
    public string? Descripcion { get; set; }         // zona común
}

public sealed class PatrullaRefDto
{
    public long Id { get; set; }
}

/// <summary>Totales globales de incidencias (embebidos en /incidencias/listado).</summary>
public sealed class IncidenciaEstadisticasApiDto
{
    public long Total { get; set; }
    public long Abiertas { get; set; }
    public long EnAtencion { get; set; }
    public long Resueltas { get; set; }
    public long PrioridadAlta { get; set; }
}

/// <summary>Respuesta de <c>GET /incidencias/listado</c>: página (filtrada) + estadísticas.</summary>
public sealed class IncidenciaListadoRespuesta
{
    public List<IncidenciaDto> Content { get; set; } = new();
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public IncidenciaEstadisticasApiDto Estadisticas { get; set; } = new();
}

public sealed class IncidenciasApiService
{
    private const string Endpoint = "incidencias";
    private readonly Centralita.ApiClient.IncidenciasApiClient _client;

    public IncidenciasApiService(Centralita.ApiClient.IncidenciasApiClient client) => _client = client;

    public async Task<List<IncidenciaDto>> GetIncidenciasAsync()
    {
        List<Centralita.Shared.Incidencias.IncidenciaDto> result = await _client.GetAllAsync();
        return result.ConvertAll(Map);
    }

    public async Task<IncidenciaDto?> GetPorIdAsync(long id)
    {
        Centralita.Shared.Incidencias.IncidenciaDto? result = await _client.GetAsync(id);
        return result is null ? null : Map(result);
    }

    public async Task<IncidenciaDto?> GetPorEventoAsync(long eventoId)
    {
        Centralita.Shared.Incidencias.IncidenciaDto? result = await _client.GetByEventAsync(eventoId);
        return result is null ? null : Map(result);
    }

    /// <summary>Listado paginado con filtros en servidor + estadísticas embebidas.</summary>
    public async Task<IncidenciaListadoRespuesta> GetListadoAsync(
        int page, int size, string? busqueda, string? estado, string? prioridad, string? tipo,
        long? idExacto = null)
    {
        try
        {
            Centralita.Shared.Incidencias.IncidenciaListadoResponse result =
                await _client.GetListAsync(page, size, busqueda, estado, prioridad, tipo, idExacto);
            return new IncidenciaListadoRespuesta
            {
                Content = result.Content.ConvertAll(Map), Number = result.Number, Size = result.Size,
                TotalElements = result.TotalElements, TotalPages = result.TotalPages,
                Estadisticas = new IncidenciaEstadisticasApiDto
                { Total = result.Estadisticas.Total, Abiertas = result.Estadisticas.Abiertas,
                    EnAtencion = result.Estadisticas.EnAtencion, Resueltas = result.Estadisticas.Resueltas,
                    PrioridadAlta = result.Estadisticas.PrioridadAlta }
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error("Listado de incidencias", ex);
            throw;
        }
    }

    /// <summary>Asigna una patrulla a la incidencia (PATCH /incidencias/{id}).</summary>
    public async Task AsignarPatrullaAsync(long id, long patrullaId)
    {
        await _client.AssignPatrolAsync(id, patrullaId, NewKey("asignar"));
    }

    /// <summary>Resuelve la incidencia; el backend fija fecha, autor y origen oficiales.</summary>
    public async Task<IncidenciaDto?> MarcarResueltaAsync(long id, string informeResolucion)
    {
        Centralita.Shared.Incidencias.IncidenciaDto? result =
            await _client.ResolveAsync(id, informeResolucion, NewKey("resolver"));
        return result is null ? null : Map(result);
    }

    public async Task<IncidenciaDto?> CancelarAsync(long id, string motivo)
    {
        Centralita.Shared.Incidencias.IncidenciaDto? result =
            await _client.CancelAsync(id, motivo, NewKey("cancelar"));
        return result is null ? null : Map(result);
    }

    /// <summary>Cambia la prioridad de la incidencia (PATCH /incidencias/{id}). prioridad = ALTA/MEDIA/BAJA.</summary>
    public async Task CambiarPrioridadAsync(long id, string prioridad)
    {
        await _client.ChangePriorityAsync(id, prioridad, NewKey("prioridad"));
    }

    private static string NewKey(string operation) => $"desktop-incidencia-{operation}-{Guid.NewGuid():N}";

    internal static IncidenciaDto Map(Centralita.Shared.Incidencias.IncidenciaDto value) => new()
    {
        Id = value.Id, Tipo = value.Tipo, Prioridad = value.Prioridad, Descripcion = value.Descripcion,
        DescripcionZona = value.DescripcionZona, AutoAsignada = value.AutoAsignada,
        MomentoAceptacionAlerta = value.MomentoAceptacionAlerta, MomentoLlegadaLugar = value.MomentoLlegadaLugar,
        Estado = value.Estado, MomentoResolucion = value.MomentoResolucion, InformeResolucion = value.InformeResolucion,
        ResueltaPor = value.ResueltaPor, OrigenResolucion = value.OrigenResolucion,
        TiempoRespuestaObjetivoMinutos = value.TiempoRespuestaObjetivoMinutos,
        Origen = value.Origen, Notificante = value.Notificante,
        Evento = value.Evento is null ? null : new EventoRefDto { Id = value.Evento.Id, Momento = value.Evento.Momento },
        Patrulla = value.Patrulla is null ? null : new PatrullaRefDto { Id = value.Patrulla.Id },
        Zona = value.Zona is null ? null : new ZonaRefDto
        {
            Direccion = value.Zona.Direccion, Descripcion = value.Zona.Descripcion,
            Urbanizacion = value.Zona.Urbanizacion is null ? null : new UrbanizacionReferenciaDto
            { Id = value.Zona.Urbanizacion.Id, Nombre = value.Zona.Urbanizacion.Nombre }
        }
    };
}
