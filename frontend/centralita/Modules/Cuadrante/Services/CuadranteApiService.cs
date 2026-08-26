using System.Collections.Generic;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Modules.Patrullas.Services;
using centralita.Modules.Urbanizaciones.Services;
using UrbanizacionCuadranteDto = centralita.Core.Models.UrbanizacionReferenciaDto;

namespace centralita.Modules.Cuadrante.Services;

public sealed class CuadranteResponse
{
    public List<UrbanizacionCuadranteDto> Urbanizaciones { get; set; } = new();
    public List<PatrullaDto> Patrullas { get; set; } = new();
}

public sealed class CuadranteApiService
{
    private readonly Centralita.ApiClient.PatrullasApiClient _client;

    public CuadranteApiService(Centralita.ApiClient.PatrullasApiClient client) => _client = client;

    public async Task<CuadranteResponse> ObtenerAsync(string fechaIso)
    {
        Centralita.Shared.Patrullas.CuadranteResponse? result = await _client.GetScheduleAsync(fechaIso);
        return result is null ? new() : new CuadranteResponse
        {
            Urbanizaciones = result.Urbanizaciones.ConvertAll(value => new UrbanizacionCuadranteDto { Id = value.Id, Nombre = value.Nombre }),
            Patrullas = result.Patrullas.ConvertAll(PatrullasApiService.Map)
        };
    }
}
