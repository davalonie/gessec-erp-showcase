using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Core.Models;

namespace centralita.Modules.Residentes.Services;

/// <summary>Residencia (para el selector y para mostrar dónde vive el residente).</summary>
public sealed class ResidenciaOpcionDto
{
    public long Id { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }

    public string NombreUrbanizacion => Urbanizacion?.Nombre ?? "-";
    public string Etiqueta => $"{Direccion} · {NombreUrbanizacion}";
}

public sealed class ResidenteDto
{
    public long Id { get; set; }
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public ResidenciaOpcionDto? Residencia { get; set; }
}

/// <summary>Cuerpo de POST/PATCH de /residentes.</summary>
public sealed class ResidenteRequest
{
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public long ResidenciaId { get; set; }
}

public sealed class ResidentesApiService
{
    private const string Endpoint = "residentes";
    private readonly Centralita.ApiClient.ResidentesApiClient _client;
    private readonly Centralita.ApiClient.UrbanizacionesApiClient _urbanizacionesClient;

    public ResidentesApiService(Centralita.ApiClient.ResidentesApiClient client,
        Centralita.ApiClient.UrbanizacionesApiClient urbanizacionesClient)
    {
        _client = client;
        _urbanizacionesClient = urbanizacionesClient;
    }

    /// <summary>Listado paginado (búsqueda LIKE en servidor sobre nif/nombre/apellidos/teléfono).</summary>
    public async Task<PaginaResponse<ResidenteDto>> GetListadoAsync(int page, int size, string? busqueda)
    {
        Centralita.Shared.Pagination.PageResponse<Centralita.Shared.Residentes.ResidenteDto> result =
            await _client.GetListAsync(page, size, busqueda);
        return new PaginaResponse<ResidenteDto>
        {
            Content = result.Content.ConvertAll(Map), TotalElements = result.TotalElements,
            TotalPages = result.TotalPages, Number = result.Number, Size = result.Size
        };
    }

    public async Task<List<UrbanizacionReferenciaDto>> GetUrbanizacionesAsync()
    {
        List<Centralita.Shared.References.UrbanizacionReferenciaDto> result =
            await _urbanizacionesClient.GetAllAsync();
        return result.ConvertAll(value => new UrbanizacionReferenciaDto
        { Id = value.Id, Nombre = value.Nombre });
    }

    /// <summary>Residencias pertenecientes a una urbanización, para el selector del formulario.</summary>
    public async Task<List<ResidenciaOpcionDto>> GetResidenciasAsync(long urbanizacionId)
    {
        List<Centralita.Shared.References.ResidenciaReferenciaDto> result =
            await _client.GetResidenceOptionsAsync(urbanizacionId);
        return result.ConvertAll(Map);
    }

    public async Task<ResidenteDto?> CrearAsync(ResidenteRequest peticion)
    {
        Centralita.Shared.Residentes.ResidenteDto? result = await _client.CreateAsync(
            Map(peticion), $"desktop-residente-{Guid.NewGuid():N}");
        return result is null ? null : Map(result);
    }

    public async Task<ResidenteDto?> ActualizarAsync(long id, ResidenteRequest peticion)
    {
        Centralita.Shared.Residentes.ResidenteDto? result = await _client.UpdateAsync(
            id, Map(peticion), $"desktop-residente-{Guid.NewGuid():N}");
        return result is null ? null : Map(result);
    }

    public async Task DarDeBajaAsync(long id, string motivo)
    {
        await _client.DeactivateAsync(id, motivo, $"desktop-residente-deactivate-{Guid.NewGuid():N}");
    }

    public async Task<List<ResidenteDto>> GetInactivosAsync() => (await _client.GetInactiveAsync()).ConvertAll(Map);
    public Task ReactivarAsync(long id) => _client.ReactivateAsync(id, $"desktop-residente-reactivate-{Guid.NewGuid():N}");

    private static Centralita.Shared.Residentes.ResidenteRequest Map(ResidenteRequest value) => new()
    {
        Nif = value.Nif, Nombre = value.Nombre, Apellidos = value.Apellidos,
        Telefono = value.Telefono, ResidenciaId = value.ResidenciaId
    };

    private static ResidenteDto Map(Centralita.Shared.Residentes.ResidenteDto value) => new()
    {
        Id = value.Id, Nif = value.Nif, Nombre = value.Nombre, Apellidos = value.Apellidos,
        Telefono = value.Telefono, Residencia = value.Residencia is null ? null : Map(value.Residencia)
    };

    private static ResidenciaOpcionDto Map(Centralita.Shared.References.ResidenciaReferenciaDto value) => new()
    {
        Id = value.Id, Direccion = value.Direccion,
        Urbanizacion = value.Urbanizacion is null ? null : new UrbanizacionReferenciaDto
        { Id = value.Urbanizacion.Id, Nombre = value.Urbanizacion.Nombre }
    };
}
