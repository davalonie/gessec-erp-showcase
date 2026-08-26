using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Core.Models;

namespace centralita.Modules.Urbanizaciones.Services;

public sealed class ContratoApiDto
{
    public long Id { get; set; }
    public int? NumMinPatrullasSemanales { get; set; }
    public int? TiempoRespuesta { get; set; }
    public double? PenalizacionEconomica { get; set; }
    public string? FechaContratacion { get; set; }
    public string? FechaFin { get; set; }
}

/// <summary>Totales globales de urbanizaciones (embebidos en /urbanizaciones/listado).</summary>
public sealed class UrbanizacionEstadisticasApiDto
{
    public long Total { get; set; }
    public long ZonasTotales { get; set; }
    public long ConContrato { get; set; }
}

/// <summary>Respuesta de <c>GET /urbanizaciones/listado</c>: página + estadísticas.</summary>
public sealed class UrbanizacionListadoRespuesta
{
    public List<UrbanizacionListadoApiDto> Content { get; set; } = new();
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public UrbanizacionEstadisticasApiDto Estadisticas { get; set; } = new();
}

public sealed class UrbanizacionListadoApiDto
{
    public long Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int NumResidencias { get; set; }
    public int NumZonasComunes { get; set; }
    public string? ContratoEstado { get; set; }
    public string? ContratoInicio { get; set; }
    public string? ContratoFin { get; set; }
    public int? NumMinPatrullas { get; set; }
    public int? TiempoRespuesta { get; set; }
    public double? Penalizacion { get; set; }
}

/// <summary>Payload para crear un contrato (POST /contratos). Fechas en formato ISO yyyy-MM-dd.</summary>
public sealed class ContratoCreateApiDto
{
    public int NumMinPatrullasSemanales { get; set; }
    public int TiempoRespuesta { get; set; }
    public double PenalizacionEconomica { get; set; }
    public string FechaContratacion { get; set; } = string.Empty;
    public string FechaFin { get; set; } = string.Empty;
    public long UrbanizacionId { get; set; }
}

public sealed class UrbanizacionesApiService
{
    private sealed class IdRef { public long Id { get; set; } }
    private readonly Centralita.ApiClient.UrbanizacionesApiClient _client;

    public UrbanizacionesApiService(Centralita.ApiClient.UrbanizacionesApiClient client) => _client = client;

    /// <summary>Crea una urbanización (POST /urbanizaciones). Devuelve la creada.</summary>
    public async Task<UrbanizacionReferenciaDto?> CrearUrbanizacionAsync(string nombre)
    {
        Centralita.Shared.References.UrbanizacionReferenciaDto? result = await _client.CreateAsync(
            nombre, $"desktop-urbanizacion-{Guid.NewGuid():N}");
        return result is null ? null : new UrbanizacionReferenciaDto { Id = result.Id, Nombre = result.Nombre };
    }

    public async Task<List<UrbanizacionReferenciaDto>> GetInactivasAsync() =>
        (await _client.GetInactiveAsync()).ConvertAll(x=>new UrbanizacionReferenciaDto{Id=x.Id,Nombre=x.Nombre});
    public Task DarDeBajaAsync(long id,string motivo)=>_client.DeactivateAsync(id,motivo,$"desktop-urbanizacion-deactivate-{Guid.NewGuid():N}");
    public Task ReactivarAsync(long id)=>_client.ReactivateAsync(id,$"desktop-urbanizacion-reactivate-{Guid.NewGuid():N}");

    /// <summary>Historial de contratos de una urbanización (GET /urbanizaciones/{id}/contratos).</summary>
    public async Task<List<ContratoApiDto>> GetContratosAsync(long urbanizacionId)
    {
        List<Centralita.Shared.Urbanizaciones.ContratoDto> result = await _client.GetContractsAsync(urbanizacionId);
        return result.ConvertAll(value => new ContratoApiDto
        {
            Id = value.Id, NumMinPatrullasSemanales = value.NumMinPatrullasSemanales,
            TiempoRespuesta = value.TiempoRespuesta, PenalizacionEconomica = value.PenalizacionEconomica,
            FechaContratacion = value.FechaContratacion, FechaFin = value.FechaFin
        });
    }

    /// <summary>Asigna un contrato a una urbanización (POST /contratos).</summary>
    public async Task AsignarContratoAsync(ContratoCreateApiDto contrato)
    {
        await _client.CreateContractAsync(new Centralita.Shared.Urbanizaciones.ContratoCreateRequest
        {
            NumMinPatrullasSemanales = contrato.NumMinPatrullasSemanales,
            TiempoRespuesta = contrato.TiempoRespuesta,
            PenalizacionEconomica = contrato.PenalizacionEconomica,
            FechaContratacion = contrato.FechaContratacion, FechaFin = contrato.FechaFin,
            UrbanizacionId = contrato.UrbanizacionId
        }, $"desktop-contrato-{Guid.NewGuid():N}");
    }

    public async Task<UrbanizacionListadoRespuesta> GetListadoAsync(
        int page = 0, int size = 20, string? busqueda = null, string? contrato = null)
    {
        try
        {
            Centralita.Shared.Urbanizaciones.UrbanizacionListadoResponse result =
                await _client.GetListAsync(page, size, busqueda, contrato);
            return new UrbanizacionListadoRespuesta
            {
                Content = result.Content.ConvertAll(value => new UrbanizacionListadoApiDto
                {
                    Id = value.Id, Nombre = value.Nombre, NumResidencias = value.NumResidencias,
                    NumZonasComunes = value.NumZonasComunes, ContratoEstado = value.ContratoEstado,
                    ContratoInicio = value.ContratoInicio, ContratoFin = value.ContratoFin,
                    NumMinPatrullas = value.NumMinPatrullas, TiempoRespuesta = value.TiempoRespuesta,
                    Penalizacion = value.Penalizacion
                }),
                Number = result.Number, Size = result.Size, TotalElements = result.TotalElements,
                TotalPages = result.TotalPages,
                Estadisticas = new UrbanizacionEstadisticasApiDto
                { Total = result.Estadisticas.Total, ZonasTotales = result.Estadisticas.ZonasTotales, ConContrato = result.Estadisticas.ConContrato }
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error("Listado de urbanizaciones", ex);
            throw;
        }
    }

    // ---- Zonas (residencias y zonas comunes) ----

    public async Task<List<ZonaListadoApiDto>> GetZonasAsync(long urbanizacionId)
    {
        List<Centralita.Shared.Urbanizaciones.ZonaListadoDto> result = await _client.GetZonesAsync(urbanizacionId);
        return result.ConvertAll(value => new ZonaListadoApiDto { Id = value.Id, Tipo = value.Tipo, Texto = value.Texto });
    }

    public async Task CrearResidenciaAsync(long urbanizacionId, string direccion)
    {
        await _client.CreateResidenceAsync(urbanizacionId, direccion, $"desktop-residencia-{Guid.NewGuid():N}");
    }

    public async Task CrearZonaComunAsync(long urbanizacionId, string descripcion)
    {
        await _client.CreateCommonZoneAsync(urbanizacionId, descripcion, $"desktop-zona-{Guid.NewGuid():N}");
    }
}

public sealed class ZonaListadoApiDto
{
    public long Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
}
