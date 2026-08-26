using System.Net.Http.Json;
using Centralita.Shared.CentroOperativo;

namespace Centralita.ApiClient;

public sealed class CentroOperativoApiClient(IApiRequestSender sender)
{
    public Task<CentroOperativoResumenDto?> GetSummaryAsync(CancellationToken ct = default) => GetAsync<CentroOperativoResumenDto>("centro-operativo", ct);
    public Task<ResidenteTelefonoDto?> FindResidentAsync(string phone, CancellationToken ct = default) => GetAsync<ResidenteTelefonoDto>($"centro-operativo/residente?telefono={Uri.EscapeDataString(phone)}", ct);
    public async Task<IncidenciaTelefonoResponse?> RegisterIncidentAsync(IncidenciaTelefonoRequest value, string key, CancellationToken ct = default)
    { using HttpRequestMessage req = new(HttpMethod.Post, "centro-operativo/incidencias") { Content = JsonContent.Create(value, options: JsonDefaults.Options) }; req.Headers.TryAddWithoutValidation("Idempotency-Key", key); using HttpResponseMessage res = await sender.SendAsync(req, ct); await ApiRequestSender.EnsureSuccessAsync(res, ct); return await res.Content.ReadFromJsonAsync<IncidenciaTelefonoResponse>(JsonDefaults.Options, ct); }
    private async Task<T?> GetAsync<T>(string uri, CancellationToken ct) { using HttpRequestMessage req = new(HttpMethod.Get, uri); using HttpResponseMessage res = await sender.SendAsync(req, ct); await ApiRequestSender.EnsureSuccessAsync(res, ct); return await res.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, ct); }
}
