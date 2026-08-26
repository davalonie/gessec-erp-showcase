using System.Net.Http.Json;
using Centralita.Shared.Empleados;

namespace Centralita.ApiClient;

public sealed class EmpleadosApiClient(IApiRequestSender sender)
{
    public Task<EmpleadoDetalleDto?> GetDetailAsync(long id, CancellationToken cancellationToken = default) =>
        GetAsync<EmpleadoDetalleDto>($"empleados/{id}/detalle", cancellationToken);

    public async Task<List<DisponibilidadDto>> GetAvailabilitiesAsync(long id, CancellationToken cancellationToken = default) =>
        await GetAsync<List<DisponibilidadDto>>($"empleados/{id}/disponibilidades", cancellationToken) ?? [];

    public async Task<List<HabilitacionDto>> GetQualificationsAsync(long id, CancellationToken cancellationToken = default) =>
        await GetAsync<List<HabilitacionDto>>($"empleados/{id}/habilitaciones", cancellationToken) ?? [];

    public async Task<List<HabilitacionDto>> GetExpiringQualificationsAsync(int days,
        CancellationToken cancellationToken = default) =>
        await GetAsync<List<HabilitacionDto>>(
            $"habilitaciones/proximas-caducar?dias={Math.Clamp(days, 1, 365)}", cancellationToken) ?? [];

    public async Task<List<EmpleadoDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<EmpleadoDto>>("empleados", cancellationToken) ?? [];

    public async Task<List<CuentaDto>> GetAccountsAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<CuentaDto>>("cuentas", cancellationToken) ?? [];

    public async Task<EmpleadoListadoResponse> GetListAsync(int page, int size, string? search, string? type,
        CancellationToken cancellationToken = default)
    {
        int boundedSize = Centralita.Shared.Pagination.Pagination.ClampPageSize(size);
        string uri = $"empleados/listado?page={Math.Max(0, page)}&size={boundedSize}";
        if (!string.IsNullOrWhiteSpace(search)) uri += $"&busqueda={Uri.EscapeDataString(search)}";
        if (!string.IsNullOrWhiteSpace(type)) uri += $"&tipo={Uri.EscapeDataString(type)}";
        return await GetAsync<EmpleadoListadoResponse>(uri, cancellationToken) ?? new();
    }

    public Task<EmpleadoDto?> CreateEmployeeAsync(EmpleadoCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendForJsonAsync<EmpleadoCreateRequest, EmpleadoDto>(HttpMethod.Post, "empleados", value, key, cancellationToken);
    public Task CreateAccountAsync(CuentaCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "cuentas", value, key, cancellationToken);
    public Task CreateAvailabilityAsync(DisponibilidadCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "disponibilidades", value, key, cancellationToken);
    public Task CreateQualificationAsync(HabilitacionCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Post, "habilitaciones", value, key, cancellationToken);
    public Task FinishAvailabilityAsync(long id, string endDate, string key, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Patch, $"disponibilidades/{id}", new { fechaFin = endDate }, key, cancellationToken);
    public Task UpdateAccountAsync(long id, CuentaUpdateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Patch, $"cuentas/{id}", value, key, cancellationToken);
    public Task DeactivateAsync(long id, string reason, string key, CancellationToken cancellationToken = default) =>
        SendAsync(HttpMethod.Patch, $"empleados/{id}/baja", new Centralita.Shared.Audit.BajaRequest { Motivo = reason }, key, cancellationToken);
    public Task ReactivateAsync(long id, string key, CancellationToken cancellationToken = default) =>
        SendWithoutBodyAsync(HttpMethod.Patch, $"empleados/{id}/reactivar", key, cancellationToken);
    public async Task<List<EmpleadoDto>> GetInactiveAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<EmpleadoDto>>("empleados/inactivos", cancellationToken) ?? [];

    private async Task<T?> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, uri);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, cancellationToken);
    }

    private async Task SendAsync<T>(HttpMethod method, string uri, T value, string key, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri)
        { Content = JsonContent.Create(value, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
    private async Task SendWithoutBodyAsync(HttpMethod method, string uri, string key, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri);
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
    private async Task<TResponse?> SendForJsonAsync<TRequest,TResponse>(HttpMethod method, string uri, TRequest value, string key, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri) { Content = JsonContent.Create(value, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<TResponse>(JsonDefaults.Options, cancellationToken);
    }
}
