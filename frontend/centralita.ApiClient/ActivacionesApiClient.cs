using System.Net.Http.Json;
using Centralita.Shared.Activaciones;

namespace Centralita.ApiClient;

public sealed class ActivacionesApiClient(IApiRequestSender sender)
{
    public async Task<List<ActivacionDto>> GetAllAsync(CancellationToken cancellationToken = default) => await GetAsync<List<ActivacionDto>>("alarmas_activas", cancellationToken) ?? [];
    public Task<ActivacionDto?> GetAsync(long id, CancellationToken cancellationToken = default) => GetAsync<ActivacionDto>($"alarmas_activas/{id}", cancellationToken);
    public async Task<ActivacionListadoResponse> GetListAsync(int page, int size, string? search, string? state, string? urbanization, CancellationToken cancellationToken = default)
    {
        List<string> query = [$"page={Math.Max(0,page)}", $"size={Centralita.Shared.Pagination.Pagination.ClampPageSize(size)}"];
        Add(query,"busqueda",search);Add(query,"estado",state);Add(query,"urbanizacion",urbanization);
        return await GetAsync<ActivacionListadoResponse>($"alarmas_activas/listado?{string.Join('&',query)}",cancellationToken)??new();
    }
    public Task<ActivacionDto?> RegisterAsync(long alarmId,string key,CancellationToken cancellationToken=default)=>SendAsync<ActivacionDto>(HttpMethod.Post,"alarmas_activas",new{alarmaId=alarmId},key,cancellationToken);
    public Task<ActivacionDto?> ChangeStateAsync(long id,string state,string key,CancellationToken cancellationToken=default)=>SendAsync<ActivacionDto>(HttpMethod.Patch,$"alarmas_activas/{id}",new{estadoActivacion=state},key,cancellationToken);
    private static void Add(List<string> q,string n,string? v){if(!string.IsNullOrWhiteSpace(v))q.Add($"{n}={Uri.EscapeDataString(v)}");}
    private async Task<T?> GetAsync<T>(string uri,CancellationToken ct){using HttpRequestMessage req=new(HttpMethod.Get,uri);using HttpResponseMessage res=await sender.SendAsync(req,ct);await ApiRequestSender.EnsureSuccessAsync(res,ct);return await res.Content.ReadFromJsonAsync<T>(JsonDefaults.Options,ct);}
    private async Task<T?> SendAsync<T>(HttpMethod method,string uri,object body,string key,CancellationToken ct){using HttpRequestMessage req=new(method,uri){Content=JsonContent.Create(body,options:JsonDefaults.Options)};req.Headers.TryAddWithoutValidation("Idempotency-Key",key);using HttpResponseMessage res=await sender.SendAsync(req,ct);await ApiRequestSender.EnsureSuccessAsync(res,ct);return await res.Content.ReadFromJsonAsync<T>(JsonDefaults.Options,ct);}
}
