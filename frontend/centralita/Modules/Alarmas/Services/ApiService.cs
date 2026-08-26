using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using centralita.Models;

namespace centralita.Services;

public sealed class AlarmaEstadisticasApiDto { public long Total { get; set; } public long Activas { get; set; } public long Manuales { get; set; } }
public sealed class AlarmaListadoRespuesta
{
    public List<AlarmaDto> Content { get; set; } = [];
    public int Number { get; set; } public int Size { get; set; } public int TotalElements { get; set; } public int TotalPages { get; set; }
    public AlarmaEstadisticasApiDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = [];
}

public sealed class ApiService(Centralita.ApiClient.AlarmasApiClient client)
{
    public async Task<List<AlarmaDto>> GetAlarmasAsync() => (await client.GetAllAsync()).ConvertAll(Map);
    public async Task<AlarmaListadoRespuesta> GetListadoAsync(int page, int size, string? busqueda, string? urbanizacion, string? tipo, string? activacion, string? estado)
    {
        Centralita.Shared.Activaciones.AlarmaListadoResponse value = await client.GetListAsync(page, size, busqueda, urbanizacion, tipo, activacion, estado);
        return new() { Content = value.Content.ConvertAll(Map), Number = value.Number, Size = value.Size, TotalElements = value.TotalElements, TotalPages = value.TotalPages,
            Estadisticas = new() { Total = value.Estadisticas.Total, Activas = value.Estadisticas.Activas, Manuales = value.Estadisticas.Manuales }, OpcionesFiltro = value.OpcionesFiltro };
    }
    public async Task<AlarmaDto?> GetAlarmaByIdAsync(long id) { var value = await client.GetAsync(id); return value is null ? null : Map(value); }
    public async Task<AlarmaDto?> CreateAlarmaAsync(AlarmaCreateDto value) { var result = await client.CreateAsync(ToRequest(value), Key("create")); return result is null ? null : Map(result); }
    public async Task<AlarmaDto?> UpdateAlarmaAsync(long id, AlarmaCreateDto value) { var result = await client.UpdateAsync(id, ToRequest(value), Key("update")); return result is null ? null : Map(result); }
    public Task DeleteAlarmaAsync(long id) => client.DeleteAsync(id, Key("delete"));
    public async Task<AlarmaDto?> ChangeStateAsync(long id,bool active){var value=await client.ChangeStateAsync(id,active,Key("state"));return value is null?null:Map(value);}
    public Task DarDeBajaAsync(long id,string motivo)=>client.DeactivateRegistrationAsync(id,motivo,Key("deactivate"));
    public async Task<List<AlarmaDto>> GetInactivasAsync()=>(await client.GetInactiveAsync()).ConvertAll(Map);
    public Task ReactivarAsync(long id)=>client.ReactivateAsync(id,Key("reactivate"));
    public async Task<bool> ComprobarApiRestAsync() { try { using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(3)); await client.GetAllAsync(timeout.Token); return true; } catch { return false; } }
    private static Centralita.Shared.Activaciones.AlarmaWriteRequest ToRequest(AlarmaCreateDto value) => new() { ZonaId = value.ZonaId, Tipo = value.Tipo, ActivacionManual = value.ActivacionManual, Latitud = value.Latitud, Longitud = value.Longitud };
    private static string Key(string operation) => $"desktop-alarm-{operation}-{Guid.NewGuid():N}";
    internal static AlarmaDto Map(Centralita.Shared.Activaciones.AlarmaDto value) => new() { Id = value.Id, Tipo = value.Tipo, ActivacionManual = value.ActivacionManual, Activa = value.Activa, Latitud = value.Latitud, Longitud = value.Longitud,
        Zona = value.Zona is null ? null : new ZonaDto { Id = value.Zona.Id, Direccion = value.Zona.Direccion, Descripcion = value.Zona.Descripcion,
            Urbanizacion = value.Zona.Urbanizacion is null ? null : new UrbanizacionDto { Id = value.Zona.Urbanizacion.Id, Nombre = value.Zona.Urbanizacion.Nombre } } };
}
