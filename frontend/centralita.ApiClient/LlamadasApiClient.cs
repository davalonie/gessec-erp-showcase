using System.Net.Http.Json;
using Centralita.Shared.Llamadas;

namespace Centralita.ApiClient;

public sealed class LlamadasApiClient(IApiRequestSender sender)
{
    public Task<LlamadaDto?> GetAsync(long id, CancellationToken cancellationToken = default) =>
        GetAsync<LlamadaDto>($"llamadas/{id}", cancellationToken);
    public async Task<List<LlamadaDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<LlamadaDto>>("llamadas", cancellationToken) ?? [];

    public async Task<LlamadaListadoResponse> GetListAsync(int page, int size, string? search, string? operador,
        CancellationToken cancellationToken = default)
    {
        int boundedSize = Centralita.Shared.Pagination.Pagination.ClampPageSize(size);
        string uri = $"llamadas/listado?page={Math.Max(0, page)}&size={boundedSize}";
        if (!string.IsNullOrWhiteSpace(search)) uri += $"&busqueda={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(operador)) uri += $"&operador={Uri.EscapeDataString(operador)}";
        return await GetAsync<LlamadaListadoResponse>(uri, cancellationToken) ?? new();
    }

    private async Task<T?> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, cancellationToken);
    }
}
