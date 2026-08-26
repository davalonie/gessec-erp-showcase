using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;

namespace centralita.Modules.Empleados.Services;

// =====================  DTOs  =====================

public sealed class EmpleadoDto
{
    public long Id { get; set; }
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Domicilio { get; set; } = string.Empty;
    public string? FechaAltaEmpresa { get; set; }   // ISO "yyyy-MM-dd"
    public string? TipoEmpleado { get; set; }        // enum: OPERADOR, JEFE_DE_SEGURIDAD, RRHH, VIGILANTE
}

public sealed class CuentaDto
{
    public long Id { get; set; }
    public string? Username { get; set; }
    public bool Activa { get; set; } = true;
    public string? Authority { get; set; }           // enum: ROLE_OPERADOR, ...
    public EmpleadoDto? Empleado { get; set; }
}

/// <summary>Disponibilidad (ausencia/vacaciones) de un empleado. /disponibilidades.</summary>
public sealed class DisponibilidadDto
{
    public long Id { get; set; }
    public string? TipoDisponibilidad { get; set; }  // VACACIONES, BAJA_MEDICA, PERMISO, EXCEDENCIA, EN_ACTIVO, BAJA_DEFINITIVA
    public string? FechaInicio { get; set; }          // ISO yyyy-MM-dd
    public string? FechaFin { get; set; }             // null = indefinida
    public bool Aprobada { get; set; }
    public EmpleadoDto? Empleado { get; set; }
}

public sealed class DisponibilidadCreateRequest
{
    public string TipoDisponibilidad { get; set; } = string.Empty;
    public string FechaInicio { get; set; } = string.Empty;  // yyyy-MM-dd
    public string? FechaFin { get; set; }
    public bool Aprobada { get; set; } = true;
    public long EmpleadoId { get; set; }
}

/// <summary>Habilitación (TIP) de un vigilante. /habilitaciones.</summary>
public sealed class HabilitacionDto
{
    public long Id { get; set; }
    public string? FechaObtencion { get; set; }      // ISO yyyy-MM-dd
    public string? FechaCaducidad { get; set; }
    public string? CategoriaProfesional { get; set; }
    public EmpleadoDto? Empleado { get; set; }
}

public sealed class HabilitacionCreateRequest
{
    public string FechaObtencion { get; set; } = string.Empty;  // yyyy-MM-dd
    public string FechaCaducidad { get; set; } = string.Empty;
    public string CategoriaProfesional { get; set; } = string.Empty;
    public long EmpleadoId { get; set; }
}

public sealed class EmpleadoDetalleRespuesta
{
    public List<DisponibilidadDto> Disponibilidades { get; set; } = new();
    public List<HabilitacionDto> Habilitaciones { get; set; } = new();
}

public sealed class EmpleadoListadoApiDto
{
    public long Id { get; set; }
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Domicilio { get; set; } = string.Empty;
    public string? FechaAltaEmpresa { get; set; }
    public string? TipoEmpleado { get; set; }
    public long? CuentaId { get; set; }
    public string? Username { get; set; }
    public string? Authority { get; set; }
    public bool? CuentaActiva { get; set; }
    public string? UltimaHabCategoria { get; set; }
    public string? UltimaHabCaducidad { get; set; }
    public string? Situacion { get; set; }
    public string? SituacionDesde { get; set; }
    public string? SituacionHasta { get; set; }
}

/// <summary>Totales globales de la plantilla (embebidos en /empleados/listado), respetando los filtros.</summary>
public sealed class EmpleadoEstadisticasApiDto
{
    public long Total { get; set; }
    public long Ausencias { get; set; }
    public long ConCuenta { get; set; }
    public long Activos => Total - Ausencias;
}

/// <summary>Respuesta de <c>GET /empleados/listado</c>: página + estadísticas en una sola petición.</summary>
public sealed class EmpleadoListadoRespuesta
{
    public List<EmpleadoListadoApiDto> Content { get; set; } = new();
    public int Number { get; set; }
    public int Size { get; set; }
    public int TotalElements { get; set; }
    public int TotalPages { get; set; }
    public EmpleadoEstadisticasApiDto Estadisticas { get; set; } = new();
}

/// <summary>Cuerpo de <c>POST /empleados</c> (EmpleadoCreateDto del backend).</summary>
public sealed class EmpleadoCreateRequest
{
    public string Nif { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public string Domicilio { get; set; } = string.Empty;
    public string TipoEmpleado { get; set; } = string.Empty;   // enum name
}

/// <summary>Cuerpo de <c>POST /cuentas</c> (CuentaCreateDto del backend).</summary>
public sealed class RegistroCuentaRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Authority { get; set; } = string.Empty;      // p.ej. "ROLE_OPERADOR"
    public long? EmpleadoId { get; set; }
}

public sealed class ResultadoOperacion
{
    public bool Correcto { get; init; }
    public string Mensaje { get; init; } = string.Empty;

    public static ResultadoOperacion Ok(string mensaje) => new() { Correcto = true, Mensaje = mensaje };
    public static ResultadoOperacion Error(string mensaje) => new() { Correcto = false, Mensaje = mensaje };
}

/// <summary>
/// Cliente del módulo Empleados sobre el cliente HTTP compartido (con token).
/// Empleados: <c>/empleados</c> (CRUD genérico). Cuentas: <c>/cuentas</c>.
/// </summary>
public sealed class EmpleadosApiService
{
    private const string EmpleadosEndpoint = "empleados";
    private const string CuentasEndpoint = "cuentas";
    private const string DisponibilidadesEndpoint = "disponibilidades";
    private readonly Centralita.ApiClient.EmpleadosApiClient _client;

    public EmpleadosApiService(Centralita.ApiClient.EmpleadosApiClient client) => _client = client;

    public async Task<EmpleadoDetalleRespuesta> GetDetalleAsync(long empleadoId)
    {
        Centralita.Shared.Empleados.EmpleadoDetalleDto? result = await _client.GetDetailAsync(empleadoId);
        return result is null ? new() : new EmpleadoDetalleRespuesta
        {
            Disponibilidades = result.Disponibilidades.ConvertAll(Map),
            Habilitaciones = result.Habilitaciones.ConvertAll(Map)
        };
    }

    public async Task<List<DisponibilidadDto>> GetDisponibilidadesAsync(long empleadoId)
    {
        List<Centralita.Shared.Empleados.DisponibilidadDto> result = await _client.GetAvailabilitiesAsync(empleadoId);
        return result.ConvertAll(Map);
    }

    public async Task<List<HabilitacionDto>> GetHabilitacionesAsync(long empleadoId)
    {
        List<Centralita.Shared.Empleados.HabilitacionDto> result = await _client.GetQualificationsAsync(empleadoId);
        return result.ConvertAll(Map);
    }

    public async Task<List<HabilitacionDto>> GetHabilitacionesProximasAsync(int dias)
    {
        List<Centralita.Shared.Empleados.HabilitacionDto> result =
            await _client.GetExpiringQualificationsAsync(dias);
        return result.ConvertAll(MapCompleto);
    }

    public async Task<ResultadoOperacion> CrearHabilitacionAsync(HabilitacionCreateRequest peticion)
    {
        return await ExecuteAsync(() => _client.CreateQualificationAsync(new Centralita.Shared.Empleados.HabilitacionCreateRequest
        {
            FechaObtencion = peticion.FechaObtencion, FechaCaducidad = peticion.FechaCaducidad,
            CategoriaProfesional = peticion.CategoriaProfesional, EmpleadoId = peticion.EmpleadoId
        }, NewKey("habilitacion")), "Habilitación registrada.");
    }

    public async Task<ResultadoOperacion> CrearDisponibilidadAsync(DisponibilidadCreateRequest peticion)
    {
        return await ExecuteAsync(() => _client.CreateAvailabilityAsync(new Centralita.Shared.Empleados.DisponibilidadCreateRequest
        {
            TipoDisponibilidad = peticion.TipoDisponibilidad, FechaInicio = peticion.FechaInicio,
            FechaFin = peticion.FechaFin, Aprobada = peticion.Aprobada, EmpleadoId = peticion.EmpleadoId
        }, NewKey("disponibilidad")), "Ausencia registrada.");
    }

    /// <summary>Cierra una ausencia (PATCH fechaFin) para dar de nuevo por activo al empleado.</summary>
    public async Task<ResultadoOperacion> TerminarDisponibilidadAsync(long id, string fechaFinIso)
    {
        return await ExecuteAsync(() => _client.FinishAvailabilityAsync(id, fechaFinIso, NewKey("disponibilidad-fin")), "Operación realizada.");
    }

    /// <summary>Modifica una cuenta existente (PATCH /cuentas/{id}).</summary>
    public async Task<ResultadoOperacion> ModificarCuentaAsync(long id, string? username, string? password, string authority)
    {
        return await ExecuteAsync(() => _client.UpdateAccountAsync(id, new Centralita.Shared.Empleados.CuentaUpdateRequest
        { Username = username, Password = string.IsNullOrWhiteSpace(password) ? null : password, Authority = authority },
            NewKey("cuenta-update")), "Operación realizada.");
    }

    /// <summary>Habilita o deshabilita una cuenta (PATCH /cuentas/{id}).</summary>
    public async Task<ResultadoOperacion> SetCuentaActivaAsync(long id, bool activa)
    {
        return await ExecuteAsync(() => _client.UpdateAccountAsync(id, new Centralita.Shared.Empleados.CuentaUpdateRequest
        { Activa = activa }, NewKey("cuenta-estado")), "Operación realizada.");
    }

    /// <summary>Listado paginado + estadísticas globales en una sola petición.</summary>
    public async Task<EmpleadoListadoRespuesta> GetListadoAsync(
        int page = 0, int size = 20, string? busqueda = null, string? tipo = null)
    {
        try
        {
            Centralita.Shared.Empleados.EmpleadoListadoResponse result = await _client.GetListAsync(page, size, busqueda, tipo);
            return Map(result);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            AppLog.Error("Listado de empleados", ex);
            throw;
        }
    }

    public async Task<List<EmpleadoDto>> GetEmpleadosAsync()
    {
        List<Centralita.Shared.Empleados.EmpleadoDto> result = await _client.GetAllAsync();
        return result.ConvertAll(Map);
    }

    public async Task<List<EmpleadoDto>> GetInactivosAsync() => (await _client.GetInactiveAsync()).ConvertAll(Map);
    public Task DarDeBajaAsync(long id,string motivo)=>_client.DeactivateAsync(id,motivo,NewKey("empleado-deactivate"));
    public Task ReactivarAsync(long id)=>_client.ReactivateAsync(id,NewKey("empleado-reactivate"));

    public async Task<List<CuentaDto>> GetCuentasAsync()
    {
        List<Centralita.Shared.Empleados.CuentaDto> result = await _client.GetAccountsAsync();
        return result.ConvertAll(value => new CuentaDto
        {
            Id = value.Id, Username = value.Username, Activa = value.Activa, Authority = value.Authority,
            Empleado = value.Empleado is null ? null : Map(value.Empleado)
        });
    }

    public async Task<ResultadoOperacion> CrearEmpleadoAsync(EmpleadoCreateRequest peticion)
    {
        (ResultadoOperacion resultado, _) = await CrearEmpleadoDetalladoAsync(peticion);
        return resultado;
    }

    public async Task<(ResultadoOperacion Resultado, EmpleadoDto? Empleado)> CrearEmpleadoDetalladoAsync(
        EmpleadoCreateRequest peticion)
    {
        try
        {
            Centralita.Shared.Empleados.EmpleadoDto? creado = await _client.CreateEmployeeAsync(
                new Centralita.Shared.Empleados.EmpleadoCreateRequest
                {
                    Nif = peticion.Nif, Nombre = peticion.Nombre, Apellidos = peticion.Apellidos,
                    Telefono = peticion.Telefono, Domicilio = peticion.Domicilio,
                    TipoEmpleado = peticion.TipoEmpleado
                }, NewKey("empleado"));
            return (ResultadoOperacion.Ok($"Empleado '{peticion.Nombre} {peticion.Apellidos}' creado."),
                creado is null ? null : Map(creado));
        }
        catch (Centralita.ApiClient.ApiException ex) { return (ResultadoOperacion.Error(ex.Message), null); }
        catch (Exception) { return (ResultadoOperacion.Error("No se pudo conectar con el servidor."), null); }
    }

    /// <summary>
    /// Crea una cuenta de acceso (<c>POST /cuentas</c>). En el frontend solo se
    /// ofrece a administradores; el backend aplica sus propias reglas de rol.
    /// </summary>
    public async Task<ResultadoOperacion> RegistrarCuentaAsync(RegistroCuentaRequest peticion)
    {
        return await ExecuteAsync(() => _client.CreateAccountAsync(new Centralita.Shared.Empleados.CuentaCreateRequest
        {
            Username = peticion.Username, Password = peticion.Password,
            Authority = peticion.Authority, EmpleadoId = peticion.EmpleadoId
        }, NewKey("cuenta")), $"Cuenta '{peticion.Username}' creada correctamente.");
    }

    private static async Task<ResultadoOperacion> ExecuteAsync(Func<Task> action, string success)
    {
        try
        {
            await action();
            return ResultadoOperacion.Ok(success);
        }
        catch (Centralita.ApiClient.ApiException ex) { return ResultadoOperacion.Error(ex.Message); }
        catch (Exception) { return ResultadoOperacion.Error("No se pudo conectar con el servidor."); }
    }

    private static string NewKey(string operation) => $"desktop-{operation}-{Guid.NewGuid():N}";

    private static EmpleadoDto Map(Centralita.Shared.Empleados.EmpleadoDto value) => new()
    {
        Id = value.Id, Nif = value.Nif, Nombre = value.Nombre, Apellidos = value.Apellidos,
        Telefono = value.Telefono, Domicilio = value.Domicilio,
        FechaAltaEmpresa = value.FechaAltaEmpresa, TipoEmpleado = value.TipoEmpleado
    };

    private static DisponibilidadDto Map(Centralita.Shared.Empleados.DisponibilidadDetalleDto value) => new()
    {
        Id = value.Id, TipoDisponibilidad = value.TipoDisponibilidad, FechaInicio = value.FechaInicio,
        FechaFin = value.FechaFin, Aprobada = value.Aprobada
    };

    private static HabilitacionDto Map(Centralita.Shared.Empleados.HabilitacionDetalleDto value) => new()
    {
        Id = value.Id, FechaObtencion = value.FechaObtencion, FechaCaducidad = value.FechaCaducidad,
        CategoriaProfesional = value.CategoriaProfesional
    };

    private static HabilitacionDto MapCompleto(Centralita.Shared.Empleados.HabilitacionDto value) => new()
    {
        Id = value.Id, FechaObtencion = value.FechaObtencion, FechaCaducidad = value.FechaCaducidad,
        CategoriaProfesional = value.CategoriaProfesional,
        Empleado = value.Empleado is null ? null : Map(value.Empleado)
    };

    private static EmpleadoListadoRespuesta Map(Centralita.Shared.Empleados.EmpleadoListadoResponse value) => new()
    {
        Content = value.Content.ConvertAll(item => new EmpleadoListadoApiDto
        {
            Id = item.Id, Nif = item.Nif, Nombre = item.Nombre, Apellidos = item.Apellidos,
            Telefono = item.Telefono, Domicilio = item.Domicilio, FechaAltaEmpresa = item.FechaAltaEmpresa,
            TipoEmpleado = item.TipoEmpleado, CuentaId = item.CuentaId, Username = item.Username,
            Authority = item.Authority, CuentaActiva = item.CuentaActiva,
            UltimaHabCategoria = item.UltimaHabCategoria, UltimaHabCaducidad = item.UltimaHabCaducidad,
            Situacion = item.Situacion, SituacionDesde = item.SituacionDesde, SituacionHasta = item.SituacionHasta
        }),
        Number = value.Number, Size = value.Size, TotalElements = value.TotalElements,
        TotalPages = value.TotalPages,
        Estadisticas = new EmpleadoEstadisticasApiDto
        { Total = value.Estadisticas.Total, Ausencias = value.Estadisticas.Ausencias, ConCuenta = value.Estadisticas.ConCuenta }
    };
}
