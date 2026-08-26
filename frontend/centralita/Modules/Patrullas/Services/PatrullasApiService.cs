using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;
using centralita.Core.Models;
using centralita.Modules.Empleados.Services;

namespace centralita.Modules.Patrullas.Services;

// ---- DTOs (espejo de /patrullas del backend) ----

public sealed class PatrullaDto
{
    public long Id { get; set; }
    public VehiculoDto? Vehiculo { get; set; }
    public TurnoDto? Turno { get; set; }
    public UrbanizacionReferenciaDto? Urbanizacion { get; set; }
    public EmpleadoDto? VigilanteJefe { get; set; }        // reutiliza el EmpleadoDto de Empleados
    public List<EmpleadoDto>? Vigilantes { get; set; }     // resto de la patrulla
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }

    /// <summary>Estado derivado del servidor: Futuro / En servicio libre / En servicio ocupado / Caducado.</summary>
    public string? Estado { get; set; }
}

public sealed class VehiculoDto
{
    public long Id { get; set; }
    public string Matricula { get; set; } = string.Empty;
    public string Marca { get; set; } = string.Empty;
    public string Modelo { get; set; } = string.Empty;

    public string Etiqueta => $"{Matricula} — {Marca} {Modelo}".Trim();
}

public sealed class TurnoDto
{
    public long Id { get; set; }
    public string? FechaInicio { get; set; }        // ISO "yyyy-MM-dd"
    public string? HoraInicio { get; set; }          // "HH:mm:ss"
    public string? HoraFin { get; set; }
    public string? TipoDeTurno { get; set; }         // MADRUGADA, MANANA, TARDE, NOCHE
    public int? CantidadActualizacionesKm { get; set; }

    public string TipoVisual => TipoDeTurno switch
    {
        "MADRUGADA" => "Madrugada",
        "MANANA" => "Mañana",
        "TARDE" => "Tarde",
        "NOCHE" => "Noche",
        _ => TipoDeTurno ?? "Turno"
    };

    public string Etiqueta
    {
        get
        {
            string franja = TipoVisual;
            string fecha = string.IsNullOrWhiteSpace(FechaInicio) ? "" : $" · {FechaInicio}";
            string horas = (!string.IsNullOrWhiteSpace(HoraInicio) && !string.IsNullOrWhiteSpace(HoraFin))
                ? $" · {Hhmm(HoraInicio)}-{Hhmm(HoraFin)}"
                : "";
            return $"{franja}{fecha}{horas}";
        }
    }

    private static string Hhmm(string? hora) =>
        !string.IsNullOrWhiteSpace(hora) && hora.Length >= 5 ? hora.Substring(0, 5) : (hora ?? "");
}

/// <summary>Cuerpo de POST /turnos (TurnoCreateDto del backend).</summary>
public sealed class TurnoCreateApiDto
{
    public string FechaInicio { get; set; } = string.Empty;   // yyyy-MM-dd
    public string HoraInicio { get; set; } = string.Empty;    // HH:mm:ss
    public string HoraFin { get; set; } = string.Empty;
    public string TipoDeTurno { get; set; } = string.Empty;   // MADRUGADA, MANANA, TARDE, NOCHE
}

/// <summary>Cuerpo de POST /patrullas (PatrullaCreateDto del backend).</summary>
public sealed class PatrullaCreateApiDto
{
    public long VehiculoId { get; set; }
    public long TurnoId { get; set; }
    public long UrbanizacionId { get; set; }
    public long VigilanteJefeId { get; set; }
    public List<long> VigilanteIds { get; set; } = new List<long>();
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
}

/// <summary>Totales globales de patrullas (embebidos en /patrullas/listado). Estado
/// derivado del turno + incidencias abiertas.</summary>
public sealed class PatrullaEstadisticasApiDto
{
    public long Total { get; set; }
    public long Futuras { get; set; }
    public long EnServicioLibre { get; set; }
    public long EnServicioOcupado { get; set; }
    public long Caducadas { get; set; }
}

/// <summary>Respuesta de <c>GET /patrullas/listado</c>: página (filtrada) + estadísticas + opciones de filtro.</summary>
public sealed class PatrullaListadoRespuesta
{
    public List<PatrullaDto> Content { get; set; } = new();
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public PatrullaEstadisticasApiDto Estadisticas { get; set; } = new();
    public Dictionary<string, List<string>> OpcionesFiltro { get; set; } = new();
}

public sealed class PatrullasApiService
{
    private const string Endpoint = "patrullas";
    private readonly Centralita.ApiClient.PatrullasApiClient _client;

    public PatrullasApiService(Centralita.ApiClient.PatrullasApiClient client) => _client = client;

    public async Task<List<PatrullaDto>> GetPatrullasAsync()
    {
        return (await _client.GetAllAsync()).ConvertAll(Map);
    }

    /// <summary>Listado paginado con filtros en servidor + estadísticas + urbanizaciones para el combo.</summary>
    public async Task<PatrullaListadoRespuesta> GetListadoAsync(
        int page, int size, string? busqueda, string? turno, string? urbanizacion, string? estado)
    {
        try
        {
            Centralita.Shared.Patrullas.PatrullaListadoResponse result =
                await _client.GetListAsync(page, size, busqueda, turno, urbanizacion, estado);
            return new PatrullaListadoRespuesta
            {
                Content = result.Content.ConvertAll(Map), Number = result.Number, Size = result.Size,
                TotalElements = result.TotalElements, TotalPages = result.TotalPages,
                Estadisticas = new PatrullaEstadisticasApiDto
                { Total = result.Estadisticas.Total, Futuras = result.Estadisticas.Futuras,
                    EnServicioLibre = result.Estadisticas.EnServicioLibre, EnServicioOcupado = result.Estadisticas.EnServicioOcupado,
                    Caducadas = result.Estadisticas.Caducadas }, OpcionesFiltro = result.OpcionesFiltro
            };
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error("Listado de patrullas", ex);
            throw;
        }
    }

    public async Task<List<TurnoDto>> GetTurnosAsync()
    {
        return (await _client.GetShiftsAsync()).ConvertAll(Map);
    }

    public async Task<List<VehiculoDto>> GetVehiculosAsync()
    {
        return (await _client.GetVehiclesAsync()).ConvertAll(value => new VehiculoDto
        { Id = value.Id, Matricula = value.Matricula, Marca = value.Marca, Modelo = value.Modelo });
    }

    public async Task<List<UrbanizacionReferenciaDto>> GetUrbanizacionesAsync()
    {
        return (await _client.GetUrbanizationsAsync()).ConvertAll(value => new UrbanizacionReferenciaDto { Id = value.Id, Nombre = value.Nombre });
    }

    public async Task<List<EmpleadoDto>> GetEmpleadosAsync()
    {
        return (await _client.GetEmployeesAsync()).ConvertAll(Map);
    }

    public async Task<TurnoDto?> CrearTurnoAsync(TurnoCreateApiDto turno)
    {
        Centralita.Shared.Patrullas.TurnoDto? result = await _client.CreateShiftAsync(new Centralita.Shared.Patrullas.TurnoCreateRequest
        { FechaInicio = turno.FechaInicio, HoraInicio = turno.HoraInicio, HoraFin = turno.HoraFin, TipoDeTurno = turno.TipoDeTurno }, NewKey("turno"));
        return result is null ? null : Map(result);
    }

    public async Task DarDeBajaPatrullaAsync(long id, string motivo)
    {
        await _client.DeactivatePatrolAsync(id, motivo, NewKey("deactivate"));
    }

    public async Task<List<PatrullaDto>> GetInactivasAsync() => (await _client.GetInactiveAsync()).ConvertAll(Map);
    public Task ReactivarAsync(long id) => _client.ReactivateAsync(id, NewKey("reactivate"));

    public async Task<PatrullaDto?> CrearPatrullaAsync(PatrullaCreateApiDto patrulla)
    {
        Centralita.Shared.Patrullas.PatrullaDto? result = await _client.CreatePatrolAsync(new Centralita.Shared.Patrullas.PatrullaCreateRequest
        {
            VehiculoId = patrulla.VehiculoId, TurnoId = patrulla.TurnoId, UrbanizacionId = patrulla.UrbanizacionId,
            VigilanteJefeId = patrulla.VigilanteJefeId, VigilanteIds = patrulla.VigilanteIds,
            Latitud = patrulla.Latitud, Longitud = patrulla.Longitud
        }, NewKey("create"));
        return result is null ? null : Map(result);
    }

    public async Task<Centralita.Shared.Patrullas.PatrullaDisponibilidadDto> GetDisponibilidadAsync(
        string fecha, string horaInicio, string horaFin) =>
        await _client.GetAvailabilityAsync(fecha, horaInicio, horaFin) ?? new();

    public async Task<PatrullaDto?> CrearPatrullaConTurnoAsync(
        Centralita.Shared.Patrullas.PatrullaWithShiftCreateRequest patrulla)
    {
        Centralita.Shared.Patrullas.PatrullaDto? result =
            await _client.CreatePatrolWithShiftAsync(patrulla, NewKey("create-with-shift"));
        return result is null ? null : Map(result);
    }

    private static string NewKey(string operation) => $"desktop-patrulla-{operation}-{Guid.NewGuid():N}";
    internal static PatrullaDto Map(Centralita.Shared.Patrullas.PatrullaDto value) => new()
    {
        Id = value.Id, Estado = value.Estado, Latitud = value.Latitud, Longitud = value.Longitud,
        Vehiculo = value.Vehiculo is null ? null : new VehiculoDto { Id = value.Vehiculo.Id, Matricula = value.Vehiculo.Matricula, Marca = value.Vehiculo.Marca, Modelo = value.Vehiculo.Modelo },
        Turno = value.Turno is null ? null : Map(value.Turno),
        Urbanizacion = value.Urbanizacion is null ? null : new UrbanizacionReferenciaDto { Id = value.Urbanizacion.Id, Nombre = value.Urbanizacion.Nombre },
        VigilanteJefe = value.VigilanteJefe is null ? null : Map(value.VigilanteJefe),
        Vigilantes = value.Vigilantes?.ConvertAll(Map)
    };
    private static TurnoDto Map(Centralita.Shared.Patrullas.TurnoDto value) => new()
    { Id = value.Id, FechaInicio = value.FechaInicio, HoraInicio = value.HoraInicio, HoraFin = value.HoraFin, TipoDeTurno = value.TipoDeTurno, CantidadActualizacionesKm = value.CantidadActualizacionesKm };
    private static EmpleadoDto Map(Centralita.Shared.Empleados.EmpleadoDto value) => new()
    { Id = value.Id, Nif = value.Nif, Nombre = value.Nombre, Apellidos = value.Apellidos, Telefono = value.Telefono, Domicilio = value.Domicilio, FechaAltaEmpresa = value.FechaAltaEmpresa, TipoEmpleado = value.TipoEmpleado };
}
