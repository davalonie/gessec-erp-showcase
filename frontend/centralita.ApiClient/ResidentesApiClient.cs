using System.Net.Http.Json;
using Centralita.Shared.Pagination;
using Centralita.Shared.References;
using Centralita.Shared.Residentes;

namespace Centralita.ApiClient;

public sealed class ResidentesApiClient(IApiRequestSender sender)
{
    public async Task<List<ResidenteDto>> GetInactiveAsync(CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, "residentes/inactivos");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<ResidenteDto>>(JsonDefaults.Options, cancellationToken) ?? [];
    }
    public async Task<PageResponse<ResidenteDto>> GetListAsync(int page, int size, string? search,
        CancellationToken cancellationToken = default)
    {
        int boundedSize = Centralita.Shared.Pagination.Pagination.ClampPageSize(size);
        string uri = $"residentes/listado?page={Math.Max(0, page)}&size={boundedSize}";
        if (!string.IsNullOrWhiteSpace(search)) uri += $"&busqueda={Uri.EscapeDataString(search)}";
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<PageResponse<ResidenteDto>>(JsonDefaults.Options, cancellationToken) ?? new();
    }

    public async Task<List<ResidenciaReferenciaDto>> GetResidenceOptionsAsync(long? urbanizationId = null, CancellationToken cancellationToken = default)
    {
        string uri = "residentes/opciones-residencia" + (urbanizationId.HasValue ? $"?urbanizacionId={urbanizationId.Value}" : string.Empty);
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<ResidenciaReferenciaDto>>(JsonDefaults.Options, cancellationToken) ?? [];
    }

    public Task<ResidenteDto?> CreateAsync(ResidenteRequest value, string idempotencyKey,
        CancellationToken cancellationToken = default) => SendWithBodyAsync(HttpMethod.Post, "residentes", value, idempotencyKey, cancellationToken);

    public Task<ResidenteDto?> UpdateAsync(long id, ResidenteRequest value, string idempotencyKey,
        CancellationToken cancellationToken = default) => SendWithBodyAsync(HttpMethod.Patch, $"residentes/{id}", value, idempotencyKey, cancellationToken);

    public async Task DeleteAsync(long id, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"residentes/{id}");
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task DeactivateAsync(long id, string reason, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"residentes/{id}/baja")
        { Content = JsonContent.Create(new Centralita.Shared.Audit.BajaRequest { Motivo = reason }, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task ReactivateAsync(long id, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"residentes/{id}/reactivar");
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<ResidenteDto?> SendWithBodyAsync(HttpMethod method, string uri, ResidenteRequest value,
        string idempotencyKey, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri)
        {
            Content = JsonContent.Create(value, options: JsonDefaults.Options)
        };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", idempotencyKey);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<ResidenteDto>(JsonDefaults.Options, cancellationToken);
    }
}
