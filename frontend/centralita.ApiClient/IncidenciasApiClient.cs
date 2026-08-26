using System.Net;
using System.Net.Http.Json;
using Centralita.Shared.Incidencias;

namespace Centralita.ApiClient;

public sealed class IncidenciasApiClient(IApiRequestSender sender)
{
    public Task<IncidenciaDto?> GetAsync(long id, CancellationToken cancellationToken = default) =>
        GetJsonAsync<IncidenciaDto>($"incidencias/{id}", cancellationToken);
    public async Task<List<IncidenciaDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await GetJsonAsync<List<IncidenciaDto>>("incidencias", cancellationToken) ?? [];

    public async Task<IncidenciaDto?> GetByEventAsync(long eventId, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, $"incidencias/por-evento/{eventId}");
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent) return null;
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<IncidenciaDto>(JsonDefaults.Options, cancellationToken);
    }

    public async Task<IncidenciaListadoResponse> GetListAsync(int page, int size, string? search, string? state,
        string? priority, string? type, long? exactId = null, CancellationToken cancellationToken = default)
    {
        int boundedSize = Centralita.Shared.Pagination.Pagination.ClampPageSize(size);
        List<string> query = [$"page={Math.Max(0, page)}", $"size={boundedSize}"];
        Add(query, "busqueda", search); Add(query, "estado", state); Add(query, "prioridad", priority); Add(query, "tipo", type);
        if (exactId.HasValue) query.Add($"idExacto={exactId.Value}");
        return await GetJsonAsync<IncidenciaListadoResponse>($"incidencias/listado?{string.Join('&', query)}", cancellationToken) ?? new();
    }

    public Task<IncidenciaDto?> AssignPatrolAsync(long id, long patrolId, string key, CancellationToken cancellationToken = default) =>
        PostAsync<IncidenciaDto>($"incidencias/{id}/asignar-patrulla", new { patrullaId = patrolId }, key, cancellationToken);
    public Task<IncidenciaDto?> ChangePriorityAsync(long id, string priority, string key, CancellationToken cancellationToken = default) =>
        PostAsync<IncidenciaDto>($"incidencias/{id}/prioridad", new { prioridad = priority }, key, cancellationToken);
    public Task<IncidenciaDto?> ResolveAsync(long id, string report, string key, CancellationToken cancellationToken = default) =>
        PostAsync<IncidenciaDto>($"incidencias/{id}/resolver", new { informeResolucion = report, origen = "CENTRALITA" }, key, cancellationToken);
    public Task<IncidenciaDto?> CancelAsync(long id, string reason, string key, CancellationToken cancellationToken = default) =>
        PostAsync<IncidenciaDto>($"incidencias/{id}/cancelar", new { motivo = reason }, key, cancellationToken);
    public Task<IncidenciaDto?> CreateAsync(IncidenciaCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        PostAsync<IncidenciaDto>("incidencias", value, key, cancellationToken);

    private static void Add(List<string> query, string name, string? value)
    { if (!string.IsNullOrWhiteSpace(value)) query.Add($"{name}={Uri.EscapeDataString(value)}"); }

    private async Task<T?> GetJsonAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, cancellationToken);
    }

    private async Task<T?> PostAsync<T>(string uri, object body, string key, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, uri)
        { Content = JsonContent.Create(body, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, cancellationToken);
    }
}
