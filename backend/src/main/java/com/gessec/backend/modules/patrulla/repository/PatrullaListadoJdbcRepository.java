package com.gessec.backend.modules.patrulla.repository;

import com.gessec.backend.modules.patrulla.dto.PatrullaEstadisticasDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDto;
import com.gessec.backend.modules.turno.dto.TurnoDto;
import com.gessec.backend.modules.turno.domain.TipoTurno;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.time.LocalDateTime;
import java.sql.Types;
import java.util.List;
import java.util.ArrayList;
import java.util.Arrays;

@Repository
public class PatrullaListadoJdbcRepository {

    private static final String ESTADO_SQL = """
            CASE
              WHEN :ahora < (t.fecha_inicio + t.hora_inicio) THEN 'Futuro'
              WHEN :ahora > (t.fecha_inicio + t.hora_fin
                   + CASE WHEN t.hora_fin <= t.hora_inicio THEN INTERVAL '1 day' ELSE INTERVAL '0 day' END)
                THEN 'Caducado'
              WHEN EXISTS (SELECT 1 FROM incidencias i
                           WHERE i.patrulla_id = p.id
                             AND i.estado NOT IN ('RESUELTA', 'CANCELADA'))
                THEN 'En servicio ocupado'
              ELSE 'En servicio libre'
            END
            """;

    private static final String FROM = """
            FROM patrullas p
            JOIN turnos t ON t.id = p.turno_id
            JOIN urbanizaciones u ON u.id = p.urbanizacion_id
            JOIN vehiculos v ON v.id = p.vehiculo_id
            JOIN empleados e ON e.id = p.vigilante_jefe_id
            """;

    private final NamedParameterJdbcTemplate jdbc;

    public PatrullaListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<PatrullaDto> buscar(String busqueda, String turno, String urbanizacion, String estado,
                            int pagina, int tamano, LocalDateTime ahora) {
        com.gessec.backend.shared.jdbc.FiltroSql filtro = construirFiltro(busqueda, turno, urbanizacion, estado, ahora);
        Long idBusqueda = com.gessec.backend.shared.jdbc.BusquedaRelevante.parsearId(busqueda);
        MapSqlParameterSource params = filtro.parametros()
                .addValue("idBusqueda", idBusqueda, Types.BIGINT)
                .addValue("limite", tamano).addValue("offset", pagina * tamano);
        String where = filtro.sql();
        String ordenFiltrado = com.gessec.backend.shared.jdbc.BusquedaRelevante.ordenarPorId(
                "f", "f.id ASC", busqueda != null && !busqueda.isBlank());
        String ordenResultado = com.gessec.backend.shared.jdbc.BusquedaRelevante.ordenarPorId(
                "p", "p.id ASC", busqueda != null && !busqueda.isBlank());
        String ctes = """
                WITH filtradas AS MATERIALIZED (
                    SELECT p.id
                """ + FROM + where + """
                ), pagina AS (
                    SELECT f.id
                    FROM filtradas f
                """ + ordenFiltrado + " LIMIT :limite OFFSET :offset), total AS ("
                + "SELECT COUNT(*) AS cantidad FROM filtradas) ";
        String select = """
                SELECT p.id, p.latitud, p.longitud,
                       t.id AS turno_id, t.fecha_inicio, t.hora_inicio, t.hora_fin,
                       t.tipo_de_turno, t.cantidad_actualizaciones_km,
                       u.id AS urbanizacion_id, u.nombre AS urbanizacion,
                       v.id AS vehiculo_id, v.matricula, v.fecha_matriculacion, v.marca, v.modelo, v.detalles,
                       e.id AS jefe_id, e.nombre AS jefe_nombre, e.apellidos AS jefe_apellidos,
                       vig.ids AS vigilante_ids, vig.nombres AS vigilante_nombres,
                       vig.apellidos AS vigilante_apellidos,
                """ + ESTADO_SQL + " AS estado, total.cantidad AS total ";
        String joinsVigilantes = """
                LEFT JOIN LATERAL (
                    SELECT ARRAY_AGG(ev.id ORDER BY ev.id) AS ids,
                           ARRAY_AGG(ev.nombre ORDER BY ev.id) AS nombres,
                           ARRAY_AGG(ev.apellidos ORDER BY ev.id) AS apellidos
                    FROM patrulla_vigilantes pv
                    JOIN empleados ev ON ev.id = pv.vigilante_id
                    WHERE pv.patrulla_id = p.id
                ) vig ON TRUE
                """;
        // La página y el total se calculan antes de enriquecer las filas. Así el
        // LATERAL de vigilantes y el estado operativo solo se evalúan para las
        // patrullas que realmente se devolverán, no para todo el histórico.
        String fromPagina = """
                FROM pagina pg
                JOIN patrullas p ON p.id = pg.id
                JOIN turnos t ON t.id = p.turno_id
                JOIN urbanizaciones u ON u.id = p.urbanizacion_id
                JOIN vehiculos v ON v.id = p.vehiculo_id
                JOIN empleados e ON e.id = p.vigilante_jefe_id
                CROSS JOIN total
                """;
        List<Fila> filas = jdbc.query(ctes + select + fromPagina + joinsVigilantes + ordenResultado,
                params, (rs, n) -> {
            PatrullaDto dto = new PatrullaDto();
            dto.setId(rs.getLong("id"));
            dto.setLatitud(rs.getObject("latitud", Double.class));
            dto.setLongitud(rs.getObject("longitud", Double.class));
            dto.setEstado(rs.getString("estado"));
            dto.setUrbanizacion(new UrbanizacionDto(rs.getLong("urbanizacion_id"), rs.getString("urbanizacion")));

            TurnoDto t = new TurnoDto();
            t.setId(rs.getLong("turno_id"));
            t.setFechaInicio(rs.getDate("fecha_inicio").toLocalDate());
            t.setHoraInicio(rs.getTime("hora_inicio").toLocalTime());
            t.setHoraFin(rs.getTime("hora_fin").toLocalTime());
            t.setTipoDeTurno(TipoTurno.valueOf(rs.getString("tipo_de_turno")));
            t.setCantidadActualizacionesKm(rs.getObject("cantidad_actualizaciones_km", Integer.class));
            dto.setTurno(t);

            VehiculoDto v = new VehiculoDto();
            v.setId(rs.getLong("vehiculo_id"));
            v.setMatricula(rs.getString("matricula"));
            v.setFechaMatriculacion(rs.getDate("fecha_matriculacion") == null ? null
                    : rs.getDate("fecha_matriculacion").toLocalDate());
            v.setMarca(rs.getString("marca"));
            v.setModelo(rs.getString("modelo"));
            v.setDetalles(rs.getString("detalles"));
            dto.setVehiculo(v);

            EmpleadoDto jefe = new EmpleadoDto();
            jefe.setId(rs.getLong("jefe_id"));
            jefe.setNombre(rs.getString("jefe_nombre"));
            jefe.setApellidos(rs.getString("jefe_apellidos"));
            dto.setVigilanteJefe(jefe);
            dto.setVigilantes(mapearVigilantes(rs.getArray("vigilante_ids"),
                    rs.getArray("vigilante_nombres"), rs.getArray("vigilante_apellidos")));
            return new Fila(dto, rs.getLong("total"));
        });
        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::patrulla).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    private static List<EmpleadoDto> mapearVigilantes(java.sql.Array idsSql, java.sql.Array nombresSql,
                                                       java.sql.Array apellidosSql) throws java.sql.SQLException {
        List<EmpleadoDto> resultado = new ArrayList<>();
        if (idsSql == null) return resultado;
        Long[] ids = (Long[]) idsSql.getArray();
        String[] nombres = (String[]) nombresSql.getArray();
        String[] apellidos = (String[]) apellidosSql.getArray();
        for (int i = 0; i < ids.length; i++) {
            EmpleadoDto vigilante = new EmpleadoDto();
            vigilante.setId(ids[i]);
            vigilante.setNombre(nombres[i]);
            vigilante.setApellidos(apellidos[i]);
            resultado.add(vigilante);
        }
        return resultado;
    }


    private static com.gessec.backend.shared.jdbc.FiltroSql construirFiltro(String busqueda, String turno, String urbanizacion,
                                              String estado, LocalDateTime ahora) {
        return new com.gessec.backend.shared.jdbc.FiltroSql()
                .parametro("ahora", ahora)
                .si(true, " AND p.en_alta = TRUE", "enAlta", true)
                .si(busqueda != null && !busqueda.isBlank(),
                        " AND (CAST(p.id AS TEXT) ILIKE :patron OR e.nombre || ' ' || e.apellidos ILIKE :patron"
                                + " OR v.matricula ILIKE :patron OR u.nombre ILIKE :patron)",
                        "patron", busqueda == null ? null : "%" + busqueda.trim() + "%")
                .si(turno != null, " AND t.tipo_de_turno = :turno", "turno", turno)
                .si(urbanizacion != null, " AND LOWER(u.nombre) = LOWER(:urbanizacion)",
                        "urbanizacion", urbanizacion)
                .si(estado != null, " AND (" + ESTADO_SQL + ") = :estado", "estado", estado);
    }

    private record Fila(PatrullaDto patrulla, long total) { }
}
