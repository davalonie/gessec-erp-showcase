using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Models;
using centralita.Modules.Incidencias.Services;

namespace centralita.Modules.Activaciones.Services;

/// <summary>Cuerpo de POST /incidencias (IncidenciaCreateDto del backend).</summary>
public sealed class IncidenciaCreateRequest
{
    public long EventoId { get; set; }
    public long ZonaId { get; set; }
    public long? PatrullaId { get; set; }
    public string Tipo { get; set; } = "ALARMA_ACTIVA";
    public string Prioridad { get; set; } = "MEDIA";
    public string? Descripcion { get; set; }
    public string? DescripcionZona { get; set; }
    public bool AutoAsignada { get; set; }
}

/// <summary>Totales globales de activaciones (embebidos en /alarmas_activas/listado).</summary>
public sealed class ActivacionEstadisticasApiDto
{
    public long Total { get; set; }
    public long Recibidas { get; set; }
    public long EnProceso { get; set; }
    public long Terminadas { get; set; }
}

/// <summary>Respuesta de <c>GET /alarmas_activas/listado</c>: página (filtrada) + estadísticas + urbanizaciones.</summary>
public sealed class ActivacionListadoRespuesta
{
    public List<AlarmaActivaDto> Content { get; set; } = new();
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public ActivacionEstadisticasApiDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = new();
}

/// <summary>Cliente de <c>/alarmas_activas</c> sobre el HttpClient con token.</summary>
public sealed class ActivacionesApiService
{
    private const string Endpoint = "alarmas_activas";
    private readonly Centralita.ApiClient.ActivacionesApiClient _client;
    private readonly Centralita.ApiClient.IncidenciasApiClient _incidenciasClient;

    public ActivacionesApiService(Centralita.ApiClient.ActivacionesApiClient client,
        Centralita.ApiClient.IncidenciasApiClient incidenciasClient)
    { _client = client; _incidenciasClient = incidenciasClient; }

    /// <summary>Listado paginado con filtros en servidor + estadísticas + urbanizaciones para el combo.</summary>
    public async Task<ActivacionListadoRespuesta> GetListadoAsync(
        int page, int size, string? busqueda, string? estado, string? urbanizacion)
    {
        try
        {
            Centralita.Shared.Activaciones.ActivacionListadoResponse result=await _client.GetListAsync(page,size,busqueda,estado,urbanizacion);
            return new ActivacionListadoRespuesta{Content=result.Content.ConvertAll(Map),Number=result.Number,Size=result.Size,TotalElements=result.TotalElements,TotalPages=result.TotalPages,
                Estadisticas=new ActivacionEstadisticasApiDto{Total=result.Estadisticas.Total,Recibidas=result.Estadisticas.Recibidas,EnProceso=result.Estadisticas.EnProceso,Terminadas=result.Estadisticas.Terminadas},OpcionesFiltro=result.OpcionesFiltro};
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error("Listado de activaciones", ex);
            throw;
        }
    }

    /// <summary>Registra manualmente una activación de alarma (POST /alarmas_activas).</summary>
    public async Task<AlarmaActivaDto?> RegistrarActivacionAsync(long alarmaId)
    {
        Centralita.Shared.Activaciones.ActivacionDto? result=await _client.RegisterAsync(alarmaId,NewKey("register"));return result is null?null:Map(result);
    }

    /// <summary>Crea una incidencia a partir de una activación (POST /incidencias).</summary>
    public async Task<IncidenciaDto?> CrearIncidenciaAsync(IncidenciaCreateRequest peticion)
    {
        Centralita.Shared.Incidencias.IncidenciaDto? result=await _incidenciasClient.CreateAsync(new Centralita.Shared.Incidencias.IncidenciaCreateRequest
        {EventoId=peticion.EventoId,ZonaId=peticion.ZonaId,PatrullaId=peticion.PatrullaId,Tipo=peticion.Tipo,Prioridad=peticion.Prioridad,Descripcion=peticion.Descripcion,DescripcionZona=peticion.DescripcionZona,AutoAsignada=peticion.AutoAsignada},NewKey("incident"));
        return result is null?null:IncidenciasApiService.Map(result);
    }

    public async Task<List<AlarmaActivaDto>> GetActivacionesAsync()
    {
        return (await _client.GetAllAsync()).ConvertAll(Map);
    }

    public async Task<AlarmaActivaDto?> GetPorIdAsync(long id)
    {
        Centralita.Shared.Activaciones.ActivacionDto? result=await _client.GetAsync(id);return result is null?null:Map(result);
    }

    /// <summary>Activaciones de una alarma concreta (GET /alarmas_activas/alarma/{id}).</summary>
    public async Task<List<AlarmaActivaDto>> GetPorAlarmaAsync(long alarmaId)
    {
        // El listado general utiliza el mismo contrato que el módulo de activaciones
        // y evita depender del endpoint auxiliar /alarma/{id}, que puede fallar al
        // serializar determinadas relaciones. El filtrado es exacto por ID.
        List<AlarmaActivaDto> lista = await GetActivacionesAsync();
        return lista.FindAll(a => a.Alarma?.Id == alarmaId);
    }

    /// <summary>PATCH del estado de una activación. Devuelve la activación actualizada.</summary>
    public async Task<AlarmaActivaDto?> CambiarEstadoAsync(long id, string estado)
    {
        Centralita.Shared.Activaciones.ActivacionDto? result=await _client.ChangeStateAsync(id,estado,NewKey("state"));return result is null?null:Map(result);
    }

    private static string NewKey(string op)=>$"desktop-activation-{op}-{Guid.NewGuid():N}";
    private static AlarmaActivaDto Map(Centralita.Shared.Activaciones.ActivacionDto value)=>new(){Id=value.Id,EstadoActivacion=value.EstadoActivacion,Momento=value.Momento,UltimoDisparo=value.UltimoDisparo,IncidenciaAsociadaId=value.IncidenciaAsociadaId,
        Alarma=value.Alarma is null?null:new AlarmaDto{Id=value.Alarma.Id,Tipo=value.Alarma.Tipo,ActivacionManual=value.Alarma.ActivacionManual,Activa=value.Alarma.Activa,Latitud=value.Alarma.Latitud,Longitud=value.Alarma.Longitud,
            Zona=value.Alarma.Zona is null?null:new ZonaDto{Id=value.Alarma.Zona.Id,Direccion=value.Alarma.Zona.Direccion,Descripcion=value.Alarma.Zona.Descripcion,
                Urbanizacion=value.Alarma.Zona.Urbanizacion is null?null:new centralita.Models.UrbanizacionDto{Id=value.Alarma.Zona.Urbanizacion.Id,Nombre=value.Alarma.Zona.Urbanizacion.Nombre}}}};
}
