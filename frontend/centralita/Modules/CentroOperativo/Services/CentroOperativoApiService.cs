using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using centralita.Core.Services;

namespace centralita.Modules.CentroOperativo.Services;

public sealed class ResidenteTelefonoDto
{
    public long Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Telefono { get; set; } = string.Empty;
    public long ResidenciaId { get; set; }
    public string Direccion { get; set; } = string.Empty;
    public string Urbanizacion { get; set; } = string.Empty;
    public string Ubicacion => $"{Direccion} · {Urbanizacion}";
}

public sealed class IncidenciaTelefonoRequest
{
    public string Telefono { get; set; } = string.Empty;
    public string Tipo { get; set; } = "SOLICITUD_ASISTENCIA";
    public string Prioridad { get; set; } = "MEDIA";
    public string? Descripcion { get; set; }
    public int Duracion { get; set; }
    public long? ZonaId { get; set; }
    public string? Notificante { get; set; }
}

public sealed record UrbanizacionTelefonoDto(long Id, string Nombre);
public sealed record ZonaTelefonoDto(long Id, string Texto);

public sealed class IncidenciaTelefonoResponse
{
    public long LlamadaId { get; set; }
    public long IncidenciaId { get; set; }
}

public sealed class CentroOperativoResumenDto
{
    public CentroOperativoEstadisticasDto Estadisticas { get; set; } = new();
    public System.Collections.Generic.List<CentroActivacionDto> Activaciones { get; set; } = new();
    public System.Collections.Generic.List<CentroIncidenciaDto> Incidencias { get; set; } = new();
    public System.Collections.Generic.List<CentroPatrullaDto> PatrullasDisponibles { get; set; } = new();
}

public sealed class CentroOperativoEstadisticasDto
{
    public long AlarmasTotal { get; set; }
    public long ActivacionesPendientes { get; set; }
    public long IncidenciasActivas { get; set; }
    public long PatrullasDisponibles { get; set; }
}

public sealed class CentroActivacionDto
{
    public long Id { get; set; }
    public string? Momento { get; set; }
    public string? Estado { get; set; }
    public string? Tipo { get; set; }
    public bool Activa { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public long UrbanizacionId { get; set; }
    public string Urbanizacion { get; set; } = string.Empty;
}

public sealed class CentroIncidenciaDto
{
    public long Id { get; set; }
    public string? Tipo { get; set; }
    public string? Prioridad { get; set; }
    public long? PatrullaId { get; set; }
    public long UrbanizacionId { get; set; }
    public string Urbanizacion { get; set; } = string.Empty;
}

public sealed class CentroPatrullaDto
{
    public long Id { get; set; }
    public long UrbanizacionId { get; set; }
    public string Urbanizacion { get; set; } = string.Empty;
    public long VehiculoId { get; set; }
    public string Matricula { get; set; } = string.Empty;
    public long ResponsableId { get; set; }
    public string ResponsableNombre { get; set; } = string.Empty;
    public string ResponsableApellidos { get; set; } = string.Empty;
}

public sealed class CentroOperativoApiService(
    Centralita.ApiClient.CentroOperativoApiClient client,
    Centralita.ApiClient.UrbanizacionesApiClient urbanizaciones)
{
    public async Task<CentroOperativoResumenDto> ObtenerResumenAsync()
    {
        Centralita.Shared.CentroOperativo.CentroOperativoResumenDto value = await client.GetSummaryAsync() ?? new();
        return new CentroOperativoResumenDto
        {
            Estadisticas = new() { AlarmasTotal = value.Estadisticas.AlarmasTotal, ActivacionesPendientes = value.Estadisticas.ActivacionesPendientes, IncidenciasActivas = value.Estadisticas.IncidenciasActivas, PatrullasDisponibles = value.Estadisticas.PatrullasDisponibles },
            Activaciones = value.Activaciones.ConvertAll(x => new CentroActivacionDto { Id=x.Id, Momento=x.Momento, Estado=x.Estado, Tipo=x.Tipo, Activa=x.Activa, Latitud=x.Latitud, Longitud=x.Longitud, UrbanizacionId=x.UrbanizacionId, Urbanizacion=x.Urbanizacion }),
            Incidencias = value.Incidencias.ConvertAll(x => new CentroIncidenciaDto { Id=x.Id, Tipo=x.Tipo, Prioridad=x.Prioridad, PatrullaId=x.PatrullaId, UrbanizacionId=x.UrbanizacionId, Urbanizacion=x.Urbanizacion }),
            PatrullasDisponibles = value.PatrullasDisponibles.ConvertAll(x => new CentroPatrullaDto { Id=x.Id, UrbanizacionId=x.UrbanizacionId, Urbanizacion=x.Urbanizacion, VehiculoId=x.VehiculoId, Matricula=x.Matricula, ResponsableId=x.ResponsableId, ResponsableNombre=x.ResponsableNombre, ResponsableApellidos=x.ResponsableApellidos })
        };
    }

    public async Task<ResidenteTelefonoDto?> BuscarResidenteAsync(string telefono)
    {
        Centralita.Shared.CentroOperativo.ResidenteTelefonoDto? value = await client.FindResidentAsync(telefono);
        return value is null ? null : new ResidenteTelefonoDto { Id=value.Id, NombreCompleto=value.NombreCompleto, Telefono=value.Telefono, ResidenciaId=value.ResidenciaId, Direccion=value.Direccion, Urbanizacion=value.Urbanizacion };
    }

    public async Task<IncidenciaTelefonoResponse?> RegistrarIncidenciaAsync(IncidenciaTelefonoRequest request)
    {
        Centralita.Shared.CentroOperativo.IncidenciaTelefonoResponse? value = await client.RegisterIncidentAsync(new() { Telefono=request.Telefono, Tipo=request.Tipo, Prioridad=request.Prioridad, Descripcion=request.Descripcion, Duracion=request.Duracion, ZonaId=request.ZonaId, Notificante=request.Notificante }, $"desktop-control-center-{Guid.NewGuid():N}");
        return value is null ? null : new IncidenciaTelefonoResponse { LlamadaId=value.LlamadaId, IncidenciaId=value.IncidenciaId };
    }

    public async Task<System.Collections.Generic.List<UrbanizacionTelefonoDto>> ObtenerUrbanizacionesAsync()
    {
        Centralita.Shared.Urbanizaciones.UrbanizacionListadoResponse value = await urbanizaciones.GetListAsync(0, 100, null, null);
        return value.Content.ConvertAll(x => new UrbanizacionTelefonoDto(x.Id, x.Nombre));
    }

    public async Task<System.Collections.Generic.List<ZonaTelefonoDto>> ObtenerZonasAsync(long urbanizacionId)
    {
        System.Collections.Generic.List<Centralita.Shared.Urbanizaciones.ZonaListadoDto> value = await urbanizaciones.GetZonesAsync(urbanizacionId);
        return value.ConvertAll(x => new ZonaTelefonoDto(x.Id, x.Texto));
    }
}
