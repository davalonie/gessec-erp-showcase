package com.gessec.backend.modules.empleado.repository;

import tools.jackson.core.type.TypeReference;
import tools.jackson.databind.ObjectMapper;
import com.gessec.backend.modules.cuenta.domain.Rol;
import com.gessec.backend.modules.empleado.domain.TipoEmpleado;
import com.gessec.backend.modules.empleado.dto.EmpleadoEstadisticasDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoDetalleDto;
import com.gessec.backend.modules.empleado.dto.EmpleadoListadoDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public class EmpleadoListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;
    private final ObjectMapper objectMapper;

    public EmpleadoListadoJdbcRepository(NamedParameterJdbcTemplate jdbc, ObjectMapper objectMapper) {
        this.jdbc = jdbc;
        this.objectMapper = objectMapper;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<EmpleadoListadoDto> buscar(String busqueda, TipoEmpleado tipo, int pagina, int tamano) {
        MapSqlParameterSource params = new MapSqlParameterSource()
                .addValue("buscar", busqueda != null && !busqueda.isBlank())
                .addValue("patron", "%" + (busqueda == null ? "" : busqueda.trim()) + "%")
                .addValue("filtrarTipo", tipo != null)
                .addValue("tipo", tipo == null ? "" : tipo.name())
                .addValue("limite", tamano)
                .addValue("offset", pagina * tamano);

        List<Fila> filas = jdbc.query("""
                SELECT e.id, e.nif, e.nombre, e.apellidos, e.telefono, e.domicilio,
                       e.fecha_alta_empresa, e.tipo_empleado,
                       c.id AS cuenta_id, c.username, c.authority, c.activa AS cuenta_activa,
                       COALESCE(d.tipo_disponibilidad, 'ACTIVO') AS situacion,
                       d.fecha_inicio AS situacion_desde, d.fecha_fin AS situacion_hasta,
                       COUNT(*) OVER() AS total
                FROM empleados e
                LEFT JOIN cuentas c ON c.empleado_id = e.id
                LEFT JOIN LATERAL (
                    SELECT d.tipo_disponibilidad, d.fecha_inicio, d.fecha_fin
                    FROM disponibilidad d
                    WHERE d.empleado_id = e.id
                      AND d.aprobada = TRUE
                      AND d.tipo_disponibilidad <> 'EN_ACTIVO'
                      AND d.fecha_inicio <= CURRENT_DATE
                      AND (d.fecha_fin IS NULL OR d.fecha_fin >= CURRENT_DATE)
                    ORDER BY d.fecha_inicio DESC, d.id DESC
                    LIMIT 1
                ) d ON TRUE
                WHERE e.en_alta = TRUE
                  AND (NOT :buscar OR e.nombre ILIKE :patron OR e.apellidos ILIKE :patron OR e.nif ILIKE :patron)
                  AND (NOT :filtrarTipo OR e.tipo_empleado = :tipo)
                ORDER BY e.id ASC
                LIMIT :limite OFFSET :offset
                """, params, (rs, n) -> new Fila(new EmpleadoListadoDto(
                rs.getLong("id"), rs.getString("nif"), rs.getString("nombre"), rs.getString("apellidos"),
                rs.getString("telefono"), rs.getString("domicilio"), rs.getDate("fecha_alta_empresa").toLocalDate(),
                TipoEmpleado.valueOf(rs.getString("tipo_empleado")), rs.getObject("cuenta_id", Long.class),
                rs.getString("username"), rs.getString("authority") == null ? null : Rol.valueOf(rs.getString("authority")),
                rs.getObject("cuenta_activa", Boolean.class), null, null, rs.getString("situacion"),
                rs.getDate("situacion_desde") == null ? null : rs.getDate("situacion_desde").toLocalDate(),
                rs.getDate("situacion_hasta") == null ? null : rs.getDate("situacion_hasta").toLocalDate()),
                rs.getLong("total")));

        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::empleado).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    public EmpleadoEstadisticasDto estadisticas() {
        return jdbc.queryForObject("""
                SELECT COUNT(*) AS total,
                       COUNT(*) FILTER (WHERE EXISTS (
                           SELECT 1 FROM disponibilidad d
                           WHERE d.empleado_id = e.id AND d.aprobada = TRUE
                             AND d.tipo_disponibilidad <> 'EN_ACTIVO'
                             AND d.fecha_inicio <= CURRENT_DATE
                             AND (d.fecha_fin IS NULL OR d.fecha_fin >= CURRENT_DATE)
                       )) AS ausencias,
                       COUNT(*) FILTER (WHERE EXISTS (
                           SELECT 1 FROM cuentas c WHERE c.empleado_id = e.id
                       )) AS con_cuenta
                FROM empleados e
                WHERE e.en_alta = TRUE
                """, new MapSqlParameterSource(), (rs, n) -> new EmpleadoEstadisticasDto(
                rs.getLong("total"), rs.getLong("ausencias"), rs.getLong("con_cuenta")));
    }

    public EmpleadoDetalleDto detalle(long empleadoId) {
        return jdbc.queryForObject("""
                SELECT COALESCE((
                    SELECT jsonb_agg(jsonb_build_object(
                        'id', d.id,
                        'tipoDisponibilidad', d.tipo_disponibilidad,
                        'fechaInicio', d.fecha_inicio,
                        'fechaFin', d.fecha_fin,
                        'aprobada', d.aprobada
                    ) ORDER BY d.fecha_inicio DESC, d.id DESC)
                    FROM disponibilidad d WHERE d.empleado_id = :id
                ), '[]'::jsonb)::text AS disponibilidades,
                COALESCE((
                    SELECT jsonb_agg(jsonb_build_object(
                        'id', h.id,
                        'fechaObtencion', h.fecha_obtencion,
                        'fechaCaducidad', h.fecha_caducidad,
                        'categoriaProfesional', h.categoria_profesional
                    ) ORDER BY h.fecha_caducidad DESC, h.id DESC)
                    FROM habilitaciones h WHERE h.empleado_id = :id
                ), '[]'::jsonb)::text AS habilitaciones
                """, new MapSqlParameterSource("id", empleadoId), (rs, n) -> {
            List<EmpleadoDetalleDto.DisponibilidadDetalleDto> disponibilidades = objectMapper.readValue(
                    rs.getString("disponibilidades"), new TypeReference<>() { });
            List<EmpleadoDetalleDto.HabilitacionDetalleDto> habilitaciones = objectMapper.readValue(
                    rs.getString("habilitaciones"), new TypeReference<>() { });
            return new EmpleadoDetalleDto(disponibilidades, habilitaciones);
        });
    }

    private record Fila(EmpleadoListadoDto empleado, long total) { }
}
