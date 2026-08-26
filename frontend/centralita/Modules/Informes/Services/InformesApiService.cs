using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using centralita.Core.Services;

namespace centralita.Modules.Informes.Services;

public sealed class InformeListadoDto
{
    public string Archivo { get; set; } = string.Empty;
    public long TamanoBytes { get; set; }
    public string Modificado { get; set; } = string.Empty;
}

public sealed class InformeListadoResponse
{
    public bool Ok { get; set; }
    public List<InformeListadoDto> Informes { get; set; } = new();
}

public sealed class InformeGeneradoResponse
{
    public bool Ok { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Desde { get; set; } = string.Empty;
    public string Hasta { get; set; } = string.Empty;
    public string Archivo { get; set; } = string.Empty;
    public string GeneradoEn { get; set; } = string.Empty;
    public Dictionary<string, object>? Resumen { get; set; }
}

public sealed class InformeTrabajoResponse
{
    public string Id { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public string? Mensaje { get; set; }
    public InformeGeneradoResponse? Resultado { get; set; }
}

public sealed class InformesApiService
{
    private readonly Centralita.ApiClient.InformesApiClient _client;
    public InformesApiService(Centralita.ApiClient.InformesApiClient client)=>_client=client;
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    public async Task<List<InformeListadoDto>> ListarInformesAsync()
    {
        List<Centralita.Shared.Informes.InformeListadoDto> result=await _client.GetListAsync();
        return result.ConvertAll(value=>new InformeListadoDto{Archivo=value.Archivo,TamanoBytes=value.TamanoBytes,Modificado=value.Modificado});
    }

    public async Task<InformeGeneradoResponse?> GenerarSemanalAsync(string? desde, string? hasta)
    {
        Centralita.Shared.Informes.InformeGeneradoResponse? result=await _client.GenerateWeeklyAsync(desde,hasta,$"desktop-report-{Guid.NewGuid():N}");
        return result is null?null:new InformeGeneradoResponse{Ok=result.Ok,Tipo=result.Tipo,Desde=result.Desde,Hasta=result.Hasta,Archivo=result.Archivo,GeneradoEn=result.GeneradoEn,
            Resumen=result.Resumen?.ToDictionary(pair=>pair.Key,pair=>(object)pair.Value)};
    }

    public async Task<byte[]> DescargarInformeAsync(string filename, IProgress<double>? progreso = null)
    {
        using HttpResponseMessage respuesta = await _client.OpenDownloadAsync(filename);

        long? total = respuesta.Content.Headers.ContentLength;
        await using Stream origen = await respuesta.Content.ReadAsStreamAsync();
        await using MemoryStream destino = new();
        byte[] buffer = new byte[81920];
        long leidos = 0;
        int cantidad;
        while ((cantidad = await origen.ReadAsync(buffer)) > 0)
        {
            await destino.WriteAsync(buffer.AsMemory(0, cantidad));
            leidos += cantidad;
            if (total is > 0) progreso?.Report(leidos * 100d / total.Value);
        }

        progreso?.Report(100);
        return destino.ToArray();
    }
}
