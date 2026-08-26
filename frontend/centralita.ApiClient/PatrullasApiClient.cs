using System.Net.Http.Json;
using Centralita.Shared.Empleados;
using Centralita.Shared.Patrullas;
using Centralita.Shared.References;
using Centralita.Shared.Vehiculos;

namespace Centralita.ApiClient;

public sealed class PatrullasApiClient(IApiRequestSender sender)
{
    public async Task<List<PatrullaDto>> GetAllAsync(CancellationToken cancellationToken = default) => await GetAsync<List<PatrullaDto>>("patrullas", cancellationToken) ?? [];
    public async Task<List<TurnoDto>> GetShiftsAsync(CancellationToken cancellationToken = default) =>
        (await GetAsync<Centralita.Shared.Pagination.PageResponse<TurnoDto>>("turnos/paginado?page=0&size=200", cancellationToken))?.Content ?? [];
    public async Task<List<VehiculoDto>> GetVehiclesAsync(CancellationToken cancellationToken = default) => await GetAsync<List<VehiculoDto>>("vehiculos", cancellationToken) ?? [];
    public async Task<List<UrbanizacionReferenciaDto>> GetUrbanizationsAsync(CancellationToken cancellationToken = default) => await GetAsync<List<UrbanizacionReferenciaDto>>("urbanizaciones", cancellationToken) ?? [];
    public async Task<List<EmpleadoDto>> GetEmployeesAsync(CancellationToken cancellationToken = default) => await GetAsync<List<EmpleadoDto>>("empleados", cancellationToken) ?? [];
    public Task<CuadranteResponse?> GetScheduleAsync(string date, CancellationToken cancellationToken = default) => GetAsync<CuadranteResponse>($"cuadrante?fecha={Uri.EscapeDataString(date)}", cancellationToken);
    public Task<CuadranteResponse?> GetWeekScheduleAsync(string startDate, CancellationToken cancellationToken = default) => GetAsync<CuadranteResponse>($"cuadrante/semana?fechaInicio={Uri.EscapeDataString(startDate)}", cancellationToken);
    public Task<PatrullaDisponibilidadDto?> GetAvailabilityAsync(string date, string start, string end, CancellationToken cancellationToken = default) =>
        GetAsync<PatrullaDisponibilidadDto>($"patrullas/disponibilidad?fecha={Uri.EscapeDataString(date)}&horaInicio={Uri.EscapeDataString(start)}&horaFin={Uri.EscapeDataString(end)}", cancellationToken);
    public async Task<List<PatrullaDisponibilidadResultadoDto>> GetAvailabilityBatchAsync(
        List<PatrullaDisponibilidadSolicitudDto> requests, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, "patrullas/disponibilidad/lote")
        { Content = JsonContent.Create(requests, options: JsonDefaults.Options) };
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<List<PatrullaDisponibilidadResultadoDto>>(
            JsonDefaults.Options, cancellationToken) ?? [];
    }

    public async Task<PatrullaListadoResponse> GetListAsync(int page, int size, string? search, string? shift,
        string? urbanization, string? state, CancellationToken cancellationToken = default)
    {
        List<string> query = [$"page={Math.Max(0, page)}", $"size={Centralita.Shared.Pagination.Pagination.ClampPageSize(size)}"];
        Add(query, "busqueda", search); Add(query, "turno", shift); Add(query, "urbanizacion", urbanization); Add(query, "estado", state);
        return await GetAsync<PatrullaListadoResponse>($"patrullas/listado?{string.Join('&', query)}", cancellationToken) ?? new();
    }

    public Task<TurnoDto?> CreateShiftAsync(TurnoCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync<TurnoCreateRequest, TurnoDto>(HttpMethod.Post, "turnos", value, key, cancellationToken);
    public Task<PatrullaDto?> CreatePatrolAsync(PatrullaCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync<PatrullaCreateRequest, PatrullaDto>(HttpMethod.Post, "patrullas", value, key, cancellationToken);
    public Task<PatrullaDto?> CreatePatrolWithShiftAsync(PatrullaWithShiftCreateRequest value, string key, CancellationToken cancellationToken = default) =>
        SendAsync<PatrullaWithShiftCreateRequest, PatrullaDto>(HttpMethod.Post, "patrullas/crear-con-turno", value, key, cancellationToken);
    public async Task<List<PatrullaDto>> RepeatWeekAsync(List<PatrullaWithShiftCreateRequest> value, string key, CancellationToken cancellationToken = default) =>
        await SendAsync<List<PatrullaWithShiftCreateRequest>, List<PatrullaDto>>(HttpMethod.Post, "patrullas/repetir-semana", value, key, cancellationToken) ?? [];
    public async Task DeletePatrolAsync(long id, string key, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Delete, $"patrullas/{id}"); request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken); await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
    public async Task DeactivatePatrolAsync(long id, string reason, string key, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"patrullas/{id}/baja")
        { Content = JsonContent.Create(new Centralita.Shared.Audit.BajaRequest { Motivo = reason }, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }
    public async Task<List<PatrullaDto>> GetInactiveAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<List<PatrullaDto>>("patrullas/inactivos", cancellationToken) ?? [];
    public async Task ReactivateAsync(long id, string key, CancellationToken cancellationToken = default)
    {
        using HttpRequestMessage request = new(HttpMethod.Patch, $"patrullas/{id}/reactivar");
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken);
    }

    private static void Add(List<string> query, string name, string? value) { if (!string.IsNullOrWhiteSpace(value)) query.Add($"{name}={Uri.EscapeDataString(value)}"); }
    private async Task<T?> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Get, uri); using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken); return await response.Content.ReadFromJsonAsync<T>(JsonDefaults.Options, cancellationToken);
    }
    private async Task<TResponse?> SendAsync<TRequest, TResponse>(HttpMethod method, string uri, TRequest value, string key, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(method, uri) { Content = JsonContent.Create(value, options: JsonDefaults.Options) };
        request.Headers.TryAddWithoutValidation("Idempotency-Key", key); using HttpResponseMessage response = await sender.SendAsync(request, cancellationToken);
        await ApiRequestSender.EnsureSuccessAsync(response, cancellationToken); return await response.Content.ReadFromJsonAsync<TResponse>(JsonDefaults.Options, cancellationToken);
    }
}
