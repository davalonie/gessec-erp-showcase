using System.Net.Http.Json;
using Centralita.Shared.References;
using Centralita.Shared.Urbanizaciones;

namespace Centralita.ApiClient;

public sealed class UrbanizacionesApiClient(IApiRequestSender sender)
{
    public Task<List<UrbanizacionReferenciaDto>> GetAllAsync(CancellationToken cancellationToken=default)=>GetListAsync<UrbanizacionReferenciaDto>("urbanizaciones",cancellationToken);
    public async Task<UrbanizacionListadoResponse> GetListAsync(int page, int size, string? search, string? contract,
        CancellationToken cancellationToken = default)
    {
        int boundedSize = Centralita.Shared.Pagination.Pagination.ClampPageSize(size);
        string uri = $"urbanizaciones/listado?page={Math.Max(0, page)}&size={boundedSize}";
        if (!string.IsNullOrWhiteSpace(search)) uri += $"&busqueda={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(contract) && contract != "Todos") uri += $"&contrato={Uri.EscapeDataString(contract)}";
        return await GetAsync<UrbanizacionListadoResponse>(uri, cancellationToken) ?? new();
    }

    public Task<List<ContratoDto>> GetContractsAsync(long urbanizacionId, CancellationToken cancellationToken = default) =>
        GetListAsync<ContratoDto>($"urbanizaciones/{urbanizacionId}/contratos", cancellationToken);

    public Task<List<ZonaListadoDto>> GetZonesAsync(long urbanizacionId, CancellationToken cancellationToken = default) =>
        GetListAsync<ZonaListadoDto>($"urbanizaciones/{urbanizacionId}/zonas-listado", cancellationToken);

    public Task<UrbanizacionReferenciaDto?> CreateAsync(string name, string idempotencyKey,
        CancellationToken cancellationToken = default) => SendAsync<UrbanizacionCreateRequest, UrbanizacionReferenciaDto>(
            HttpMethod.Post, "urbanizaciones", new() { Nombre = name }, idempotencyKey, cancellationToken);
    public async Task DeactivateAsync(long id, string reason, string key, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"urbanizaciones/{id}/baja")
        { Content = JsonContent.Create(new Centralita.Shared.Audit.BajaRequest { Motivo = reason }, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
    public Task ReactivateAsync(long id, string key, CancellationToken cancellationToken = default) =>
        SendWithoutBodyAsync(HttpMethod.Patch, $"urbanizaciones/{id}/reactivar", key, cancellationToken);
    public Task<List<UrbanizacionReferenciaDto>> GetInactiveAsync(CancellationToken cancellationToken = default) =>
        GetListAsync<UrbanizacionReferenciaDto>("urbanizaciones/inactivos", cancellationToken);

    public async Task CreateContractAsync(ContratoCreateRequest value, string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        _ = await SendAsync<ContratoCreateRequest, ContratoDto>(HttpMethod.Post, "contratos", value, idempotencyKey, cancellationToken);

    public async Task CreateResidenceAsync(long urbanizacionId, string address, string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        _ = await SendAsync<ResidenciaCreateRequest, object>(HttpMethod.Post, "residencias",
            new() { UrbanizacionId = urbanizacionId, Direccion = address }, idempotencyKey, cancellationToken);

    public async Task CreateCommonZoneAsync(long urbanizacionId, string description, string idempotencyKey,
        CancellationToken cancellationToken = default) =>
        _ = await SendAsync<ZonaComunCreateRequest, object>(HttpMethod.Post, "zonas-comunes",
            new() { UrbanizacionId = urbanizacionId, Descripcion = description }, idempotencyKey, cancellationToken);

    private async Task<List<T>> GetListAsync<T>(string uri, CancellationToken cancellationToken) =>
        await GetAsync<List<T>>(uri, cancellationToken) ?? [];

    private async Task<T?> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, cancellationToken);
    }

    private async Task<TResponse?> SendAsync<TRequest, TResponse>(HttpMethod method, string uri, TRequest value,
        string idempotencyKey, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri)
        { Content = JsonContent.Create(value, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        if (response.Content.Headers.ContentLength == 0) return default;
        return await response.Content.ReadFromJsonAsync<TResponse>(JsonDefaults.Options, cancellationToken);
    }

    private async Task SendWithoutBodyAsync(HttpMethod method, string uri, string idempotencyKey,
        CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri);
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
}
