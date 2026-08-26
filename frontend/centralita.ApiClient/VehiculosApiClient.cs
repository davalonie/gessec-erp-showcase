using System.Net.Http.Json;
using Centralita.Shared.Pagination;
using Centralita.Shared.Vehiculos;

namespace Centralita.ApiClient;

public sealed class VehiculosApiClient(IApiRequestSender sender)
{
    public async Task<List<VehiculoDto>> GetInactiveAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "vehiculos/inactivos");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<VehiculoDto>>(JsonDefaults.Options, cancellationToken) ?? [];
    }
    public async Task<List<VehiculoDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "vehiculos");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<VehiculoDto>>(JsonDefaults.Options, cancellationToken) ?? [];
    }

    public async Task<PageResponse<VehiculoDto>> GetListAsync(int page, int size, string? search, CancellationToken cancellationToken = default)
    {
        int boundedSize = Centralita.Shared.Pagination.Pagination.ClampPageSize(size);
        string uri = $"vehiculos/listado?page={Math.Max(0, page)}&size={boundedSize}";
        if (!string.IsNullOrWhiteSpace(search)) uri += $"&busqueda={Uri.EscapeDataString(search)}";
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<PageResponse<VehiculoDto>>(JsonDefaults.Options, cancellationToken) ?? new();
    }

    public Task<VehiculoDto?> CreateAsync(VehiculoRequest value, CancellationToken cancellationToken = default) => SendWithBodyAsync(HttpMethod.Post, "vehiculos", value, cancellationToken);
    public Task<VehiculoDto?> UpdateAsync(long id, VehiculoRequest value, CancellationToken cancellationToken = default) => SendWithBodyAsync(HttpMethod.Patch, $"vehiculos/{id}", value, cancellationToken);
    public Task<VehiculoDto?> CreateAsync(VehiculoRequest value, string idempotencyKey, CancellationToken cancellationToken = default) =>
        SendWithBodyAsync(HttpMethod.Post, "vehiculos", value, cancellationToken, idempotencyKey);
    public Task<VehiculoDto?> UpdateAsync(long id, VehiculoRequest value, string idempotencyKey, CancellationToken cancellationToken = default) =>
        SendWithBodyAsync(HttpMethod.Patch, $"vehiculos/{id}", value, cancellationToken, idempotencyKey);

    public async Task DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"vehiculos/{id}");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeleteAsync(long id, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"vehiculos/{id}");
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeactivateAsync(long id, string reason, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"vehiculos/{id}/baja")
        { Content = JsonContent.Create(new Centralita.Shared.Audit.BajaRequest { Motivo = reason }, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task ReactivateAsync(long id, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"vehiculos/{id}/reactivar");
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<VehiculoDto?> SendWithBodyAsync(HttpMethod method, string uri, VehiculoRequest value,
        CancellationToken cancellationToken, string? idempotencyKey = null)
    {
        using HttpRequestMessage request = new(method, uri) { Content = JsonContent.Create(value, options: JsonDefaults.Options) };
        if (!string.IsNullOrWhiteSpace(idempotencyKey))
            request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<VehiculoDto>(JsonDefaults.Options, cancellationToken);
    }
}
