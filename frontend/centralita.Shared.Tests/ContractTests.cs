using System.Text.Json;
using Centralita.Shared.Pagination;
using Centralita.Shared.Vehiculos;
using Centralita.Shared.Residentes;
using Centralita.Shared.Urbanizaciones;
using Centralita.Shared.Empleados;
using Centralita.Shared.Llamadas;
using Centralita.Shared.Incidencias;
using Centralita.Shared.Patrullas;
using Centralita.Shared.Activaciones;
using Centralita.Shared.Informes;
using Centralita.Shared.CentroOperativo;
using Xunit;

namespace Centralita.Shared.Tests;

public sealed class ContractTests
{
    [Fact]
    public void Vehiculo_deserializa_la_forma_wire_del_backend()
    {
        const string json = """{"id":17,"matricula":"1234-ABC","fechaMatriculacion":"2024-03-20","marca":"Seat","modelo":"León","detalles":null}""";
        VehiculoDto? value = JsonSerializer.Deserialize<VehiculoDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal(17, value.Id);
        Assert.Equal("1234-ABC", value.Matricula);
        Assert.Equal("2024-03-20", value.FechaMatriculacion);
    }

    [Theory]
    [InlineData(1, 5)]
    [InlineData(20, 20)]
    [InlineData(200, 100)]
    public void Tamano_de_pagina_se_acota_entre_5_y_100(int input, int expected) =>
        Assert.Equal(expected, Centralita.Shared.Pagination.Pagination.ClampPageSize(input));

    [Fact]
    public void Residente_deserializa_referencias_embebidas_sin_propiedades_visuales()
    {
        const string json = """{"id":4,"nif":"12345678Z","nombre":"Ana","apellidos":"López","telefono":"600123123","residencia":{"id":8,"direccion":"Calle Sol 2","urbanizacion":{"id":3,"nombre":"Los Olivos"}}}""";
        ResidenteDto? value = JsonSerializer.Deserialize<ResidenteDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal("Ana", value.Nombre);
        Assert.Equal(8, value.Residencia?.Id);
        Assert.Equal("Los Olivos", value.Residencia?.Urbanizacion?.Nombre);
    }

    [Fact]
    public void Listado_de_urbanizaciones_conserva_pagina_y_estadisticas()
    {
        const string json = """{"content":[{"id":2,"nombre":"Pinar","numResidencias":12,"numZonasComunes":3,"contratoEstado":"ACTIVO","contratoInicio":"2026-01-01","contratoFin":"2026-12-31","numMinPatrullas":4,"tiempoRespuesta":15,"penalizacion":25.5}],"number":0,"size":20,"totalElements":1,"totalPages":1,"estadisticas":{"total":1,"zonasTotales":15,"conContrato":1}}""";
        UrbanizacionListadoResponse? value = JsonSerializer.Deserialize<UrbanizacionListadoResponse>(json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal(15, value.Estadisticas.ZonasTotales);
        Assert.Equal("2026-12-31", value.Content.Single().ContratoFin);
    }

    [Fact]
    public void Listado_de_empleados_mantiene_cuenta_habilitacion_y_situacion()
    {
        const string json = """{"content":[{"id":7,"nif":"12345A","nombre":"Luis","apellidos":"Pérez","telefono":"600000000","domicilio":"Calle Norte","fechaAltaEmpresa":"2025-02-01","tipoEmpleado":"VIGILANTE","cuentaId":9,"username":"lperez","authority":"ROLE_VIGILANTE","cuentaActiva":true,"ultimaHabCategoria":"Vigilante","ultimaHabCaducidad":"2027-01-01","situacion":"VACACIONES","situacionDesde":"2026-08-01","situacionHasta":"2026-08-20"}],"number":0,"size":20,"totalElements":1,"totalPages":1,"estadisticas":{"total":1,"ausencias":1,"conCuenta":1}}""";
        EmpleadoListadoResponse? value = JsonSerializer.Deserialize<EmpleadoListadoResponse>(json,
            new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal(0, value.Estadisticas.Activos);
        Assert.Equal("ROLE_VIGILANTE", value.Content.Single().Authority);
        Assert.Equal("2027-01-01", value.Content.Single().UltimaHabCaducidad);
    }

    [Fact]
    public void Llamada_usa_referencia_de_operador_y_vinculo_de_incidencia()
    {
        const string json = """{"id":5,"momento":"2026-08-14T10:15:00","operador":{"id":2,"nombre":"Eva","apellidos":"Gil"},"telefono":"600111222","descripcion":"Aviso","duracion":95,"incidenciaAsociadaId":8}""";
        LlamadaDto? value = JsonSerializer.Deserialize<LlamadaDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal("Eva", value.Operador?.Nombre);
        Assert.Equal(8, value.IncidenciaAsociadaId);
    }

    [Fact]
    public void Incidencia_conserva_referencias_y_datos_de_resolucion()
    {
        const string json = """{"id":8,"evento":{"id":5,"momento":"2026-08-14T10:15:00"},"zona":{"urbanizacion":{"id":3,"nombre":"Pinar"},"direccion":"Calle Sol"},"patrulla":{"id":4},"tipo":"ROBO","prioridad":"ALTA","estado":"RESUELTA","momentoResolucion":"2026-08-14T10:45:00","informeResolucion":"Finalizada","resueltaPor":"operador","origenResolucion":"CENTRALITA","tiempoRespuestaObjetivoMinutos":15}""";
        IncidenciaDto? value = JsonSerializer.Deserialize<IncidenciaDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal("Pinar", value.Zona?.Urbanizacion?.Nombre);
        Assert.Equal(4, value.Patrulla?.Id);
        Assert.Equal("CENTRALITA", value.OrigenResolucion);
    }

    [Fact]
    public void Patrulla_conserva_contrato_completo_y_estado_derivado()
    {
        const string json = """{"id":3,"vehiculo":{"id":2,"matricula":"1234ABC","marca":"Seat","modelo":"León"},"turno":{"id":7,"fechaInicio":"2026-08-14","horaInicio":"08:00:00","horaFin":"16:00:00","tipoDeTurno":"MANANA","cantidadActualizacionesKm":2},"urbanizacion":{"id":4,"nombre":"Pinar"},"vigilanteJefe":{"id":8,"nif":"12345A","nombre":"Eva","apellidos":"Gil","telefono":"600000000","domicilio":"Calle","tipoEmpleado":"VIGILANTE"},"vigilantes":[],"latitud":40.4,"longitud":-3.7,"estado":"En servicio libre"}""";
        PatrullaDto? value = JsonSerializer.Deserialize<PatrullaDto>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);
        Assert.Equal("1234ABC", value.Vehiculo?.Matricula);
        Assert.Equal("MANANA", value.Turno?.TipoDeTurno);
        Assert.Equal("En servicio libre", value.Estado);
    }

    [Fact]
    public void Activacion_conserva_alarma_zona_y_vinculo_de_incidencia()
    {
        const string json="""{"id":22,"momento":"2026-08-14T12:00:00","alarma":{"id":6,"zona":{"id":9,"urbanizacion":{"id":2,"nombre":"Pinar"},"direccion":"Calle Sol"},"tipo":"PANICO","activacionManual":true,"activa":true,"latitud":40.4,"longitud":-3.7},"estadoActivacion":"CONFIRMADA","ultimoDisparo":"2026-08-14T12:01:00","incidenciaAsociadaId":30}""";
        ActivacionDto? value=JsonSerializer.Deserialize<ActivacionDto>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);Assert.Equal(9,value.Alarma?.Zona?.Id);Assert.Equal("Pinar",value.Alarma?.Zona?.Urbanizacion?.Nombre);Assert.Equal(30,value.IncidenciaAsociadaId);
    }

    [Fact]
    public void Informe_respeta_nombres_snake_case_del_servicio()
    {
        const string json="""{"ok":true,"informes":[{"archivo":"semanal.pdf","tamano_bytes":2048,"modificado":"2026-08-14T12:00:00Z"}]}""";
        InformeListadoResponse? value=JsonSerializer.Deserialize<InformeListadoResponse>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);Assert.Equal(2048,value.Informes.Single().TamanoBytes);
    }

    [Fact]
    public void Alarma_conserva_la_forma_real_y_estadisticas_del_listado()
    {
        const string json="""{"content":[{"id":6,"zona":{"id":9,"urbanizacion":{"id":2,"nombre":"Pinar"},"direccion":"Calle Sol"},"tipo":"PANICO","activacionManual":true,"activa":true,"latitud":40.4,"longitud":-3.7}],"number":0,"size":20,"totalElements":1,"totalPages":1,"estadisticas":{"total":1,"activas":1,"manuales":1}}""";
        AlarmaListadoResponse? value=JsonSerializer.Deserialize<AlarmaListadoResponse>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);Assert.Equal(9,value.Content.Single().Zona?.Id);Assert.Equal(1,value.Estadisticas.Manuales);
    }

    [Fact]
    public void Centro_operativo_deserializa_el_agregado_json_del_backend()
    {
        const string json="""{"estadisticas":{"alarmasTotal":8,"activacionesPendientes":2,"incidenciasActivas":1,"patrullasDisponibles":3},"activaciones":[{"id":4,"momento":"2026-08-14T12:00:00","estado":"RECIBIDA","tipo":"PANICO","activa":true,"latitud":40.4,"longitud":-3.7,"urbanizacionId":2,"urbanizacion":"Pinar"}],"incidencias":[{"id":5,"tipo":"ROBO","prioridad":"ALTA","patrullaId":null,"urbanizacionId":2,"urbanizacion":"Pinar"}],"patrullasDisponibles":[{"id":6,"urbanizacionId":2,"urbanizacion":"Pinar","vehiculoId":7,"matricula":"1234ABC","responsableId":8,"responsableNombre":"Eva","responsableApellidos":"Gil"}]}""";
        CentroOperativoResumenDto? value=JsonSerializer.Deserialize<CentroOperativoResumenDto>(json,new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(value);Assert.Equal(2,value.Estadisticas.ActivacionesPendientes);Assert.Equal("1234ABC",value.PatrullasDisponibles.Single().Matricula);
    }
}
