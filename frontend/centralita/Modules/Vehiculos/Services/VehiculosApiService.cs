using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using NewVehiculosApiClient = Centralita.ApiClient.VehiculosApiClient;

namespace centralita.Modules.Vehiculos.Services;

public sealed class VehiculoDto
{
    public long Id { get; set; }
    public string Matricula { get; set; } = string.Empty;
    public string? FechaMatriculacion { get; set; }   // ISO yyyy-MM-dd
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string? Detalles { get; set; }
}

/// <summary>Cuerpo de POST/PATCH de /vehiculos.</summary>
public sealed class VehiculoRequest
{
    public string Matricula { get; set; } = string.Empty;
    public string? FechaMatriculacion { get; set; }   // yyyy-MM-dd o null
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;
    public string? Detalles { get; set; }
}

public sealed class VehiculosApiService
{
    private const string Endpoint = "vehiculos";
    private readonly NewVehiculosApiClient _client;

    public VehiculosApiService(NewVehiculosApiClient client) => _client = client;

    public async Task<PaginaResponse<VehiculoDto>> GetListadoAsync(
        int pagina, int tamano, string? busqueda)
    {
        Centralita.Shared.Pagination.PageResponse<Centralita.Shared.Vehiculos.VehiculoDto> result =
            await _client.GetListAsync(pagina, tamano, busqueda);
        return new PaginaResponse<VehiculoDto>
        {
            Content = result.Content.ConvertAll(Map),
            TotalElements = result.TotalElements,
            TotalPages = result.TotalPages,
            Number = result.Number,
            Size = result.Size
        };
    }

    public async Task<List<VehiculoDto>> GetVehiculosAsync()
    {
        List<Centralita.Shared.Vehiculos.VehiculoDto> result = await _client.GetAllAsync();
        return result.ConvertAll(Map);
    }

    public async Task<VehiculoDto?> CrearAsync(VehiculoRequest peticion)
    {
        Centralita.Shared.Vehiculos.VehiculoDto? result = await _client.CreateAsync(Map(peticion));
        return result is null ? null : Map(result);
    }

    public async Task<VehiculoDto?> ActualizarAsync(long id, VehiculoRequest peticion)
    {
        Centralita.Shared.Vehiculos.VehiculoDto? result = await _client.UpdateAsync(id, Map(peticion));
        return result is null ? null : Map(result);
    }

    public async Task DarDeBajaAsync(long id, string motivo)
    {
        await _client.DeactivateAsync(id, motivo, $"desktop-vehiculo-deactivate-{Guid.NewGuid():N}");
    }

    public async Task<List<VehiculoDto>> GetInactivosAsync() => (await _client.GetInactiveAsync()).ConvertAll(Map);
    public Task ReactivarAsync(long id) => _client.ReactivateAsync(id, $"desktop-vehiculo-reactivate-{Guid.NewGuid():N}");

    private static Centralita.Shared.Vehiculos.VehiculoRequest Map(VehiculoRequest value) => new()
    {
        Matricula = value.Matricula,
        FechaMatriculacion = value.FechaMatriculacion,
        Marca = value.Marca,
        Modelo = value.Modelo,
        Detalles = value.Detalles
    };

    private static VehiculoDto Map(Centralita.Shared.Vehiculos.VehiculoDto value) => new()
    {
        Id = value.Id,
        Matricula = value.Matricula,
        FechaMatriculacion = value.FechaMatriculacion,
        Marca = value.Marca,
        Modelo = value.Modelo,
        Detalles = value.Detalles
    };
}
