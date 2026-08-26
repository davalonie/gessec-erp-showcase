using System.Net.Http.Json;
using Centralita.Shared.Activaciones;

namespace Centralita.ApiClient;

public sealed class AlarmasApiClient(IApiRequestSender sender)
{
    public async Task<List<AlarmaDto>> GetAllAsync(CancellationToken ct = default) => await GetAsync<List<AlarmaDto>>("alarmas", ct) ?? [];
    public Task<AlarmaDto?> GetAsync(long id, CancellationToken ct = default) => GetAsync<AlarmaDto>($"alarmas/{id}", ct);
    public async Task<AlarmaListadoResponse> GetListAsync(int page, int size, string? search, string? urbanization, string? type, string? activation, string? state, CancellationToken ct = default)
    {
        List<string> query = [$"page={Math.Max(0, page)}", $"size={Centralita.Shared.Pagination.Pagination.ClampPageSize(size)}"];
        Add(query, "busqueda", search); Add(query, "urbanizacion", urbanization); Add(query, "tipo", type); Add(query, "activacion", activation); Add(query, "estado", state);
        return await GetAsync<AlarmaListadoResponse>($"alarmas/listado?{string.Join('&', query)}", ct) ?? new();
    }
    public Task<AlarmaDto?> CreateAsync(AlarmaWriteRequest value, string key, CancellationToken ct = default) => WriteAsync(HttpMethod.Post, "alarmas", value, key, ct);
    public Task<AlarmaDto?> UpdateAsync(long id, AlarmaWriteRequest value, string key, CancellationToken ct = default) => WriteAsync(HttpMethod.Patch, $"alarmas/{id}", value, key, ct);
    public async Task<AlarmaDto?> ChangeStateAsync(long id,bool active,string key,CancellationToken ct=default)
    {using HttpRequestMessage req=new(HttpMethod.Patch,$"alarmas/{id}"){Content=JsonContent.Create(new AlarmaStateRequest{Activa=active},options:JsonDefaults.Options)};req.Headers.TryAddWithoutValidation("Idempotency-Key",key);using HttpResponseMessage res=await sender.SendAsync(req,ct);await ApiRequestSender.EnsureSuccessAsync(res,ct);return await res.Content.ReadFromJsonAsync<AlarmaDto>(JsonDefaults.Options,ct);}
    public async Task DeleteAsync(long id, string key, CancellationToken ct = default) { using HttpRequestMessage req = new(HttpMethod.Delete, $"alarmas/{id}"); req.Headers.TryAddWithoutValidation("Idempotency-Key", key); using HttpResponseMessage res = await sender.SendAsync(req, ct); await ApiRequestSender.EnsureSuccessAsync(res, ct); }
    public async Task DeactivateRegistrationAsync(long id,string reason,string key,CancellationToken ct=default) { using HttpRequestMessage req=new(HttpMethod.Patch,$"alarmas/{id}/baja"){Content=JsonContent.Create(new Centralita.Shared.Audit.BajaRequest{Motivo=reason},options:JsonDefaults.Options)};req.Headers.TryAddWithoutValidation("Idempotency-Key",key);using HttpResponseMessage res=await sender.SendAsync(req,ct);await ApiRequestSender.EnsureSuccessAsync(res,ct); }
    public async Task<List<AlarmaDto>> GetInactiveAsync(CancellationToken ct=default)=>await GetAsync<List<AlarmaDto>>("alarmas/inactivos",ct)??[];
    public async Task ReactivateAsync(long id,string key,CancellationToken ct=default){using HttpRequestMessage req=new(HttpMethod.Patch,$"alarmas/{id}/reactivar");req.Headers.TryAddWithoutValidation("Idempotency-Key",key);using HttpResponseMessage res=await sender.SendAsync(req,ct);await ApiRequestSender.EnsureSuccessAsync(res,ct);}
    private async Task<T?> GetAsync<T>(string uri, CancellationToken ct) { using HttpRequestMessage req = new(HttpMethod.Get, uri); using HttpResponseMessage res = await sender.SendAsync(req, ct); await ApiRequestSender.EnsureSuccessAsync(res, ct); return await res.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, ct); }
    private async Task<AlarmaDto?> WriteAsync(HttpMethod method, string uri, AlarmaWriteRequest value, string key, CancellationToken ct) { using HttpRequestMessage req = new(method, uri) { Content = JsonContent.Create(value, options: JsonDefaults.Options) }; req.Headers.TryAddWithoutValidation("Idempotency-Key", key); using HttpResponseMessage res = await sender.SendAsync(req, ct); await ApiRequestSender.EnsureSuccessAsync(res, ct); return await res.Content.ReadFromJsonAsync<AlarmaDto>(JsonDefaults.Options, ct); }
    private static void Add(List<string> query, string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) query.Add($"{name}={Uri.EscapeDataString(value)}"); }
}
