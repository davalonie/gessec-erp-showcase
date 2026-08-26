package com.gessec.backend.modules.cuadrante.repository;

import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.time.LocalDate;

@Repository
public class CuadranteJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public CuadranteJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public String obtener(LocalDate fecha) {
        return obtenerRango(fecha, fecha);
    }

    public String obtenerSemana(LocalDate fechaInicio) {
        return obtenerRango(fechaInicio, fechaInicio.plusDays(6));
    }

    private String obtenerRango(LocalDate desde, LocalDate hasta) {
        return jdbc.queryForObject("""
                WITH urbanizaciones_activas AS (
                    SELECT u.id, u.nombre
                    FROM urbanizaciones u
                    WHERE u.en_alta = TRUE AND EXISTS (
                        SELECT 1 FROM contratos c
                        WHERE c.urbanizacion_id = u.id
                          AND c.fecha_contratacion <= :hasta
                          AND c.fecha_fin >= :desde
                    )
                ), patrullas_dia AS (
                    SELECT p.id, p.latitud, p.longitud,
                           u.id AS urbanizacion_id, u.nombre AS urbanizacion,
                           t.id AS turno_id, t.fecha_inicio, t.hora_inicio, t.hora_fin,
                           t.tipo_de_turno, t.cantidad_actualizaciones_km,
                           v.id AS vehiculo_id, v.matricula, v.marca, v.modelo,
                           e.id AS jefe_id, e.nombre AS jefe_nombre, e.apellidos AS jefe_apellidos,
                           COALESCE(vig.vigilantes, '[]'::jsonb) AS vigilantes
                    FROM patrullas p
                    JOIN turnos t ON t.id = p.turno_id AND t.fecha_inicio BETWEEN :desde AND :hasta
                    JOIN urbanizaciones_activas u ON u.id = p.urbanizacion_id
                    JOIN vehiculos v ON v.id = p.vehiculo_id
                    JOIN empleados e ON e.id = p.vigilante_jefe_id
                    LEFT JOIN LATERAL (
                        SELECT jsonb_agg(jsonb_build_object(
                            'id', ev.id, 'nombre', ev.nombre, 'apellidos', ev.apellidos
                        ) ORDER BY ev.id) AS vigilantes
                        FROM patrulla_vigilantes pv
                        JOIN empleados ev ON ev.id = pv.vigilante_id
                        WHERE pv.patrulla_id = p.id
                    ) vig ON TRUE
                    WHERE p.en_alta = TRUE
                )
                SELECT jsonb_build_object(
                    'urbanizaciones', COALESCE((
                        SELECT jsonb_agg(jsonb_build_object('id', id, 'nombre', nombre) ORDER BY nombre, id)
                        FROM urbanizaciones_activas
                    ), '[]'::jsonb),
                    'patrullas', COALESCE((
                        SELECT jsonb_agg(jsonb_build_object(
                            'id', id, 'latitud', latitud, 'longitud', longitud,
                            'urbanizacion', jsonb_build_object(
                                'id', urbanizacion_id, 'nombre', urbanizacion
                            ),
                            'turno', jsonb_build_object(
                                'id', turno_id, 'fechaInicio', fecha_inicio,
                                'horaInicio', hora_inicio, 'horaFin', hora_fin,
                                'tipoDeTurno', tipo_de_turno,
                                'cantidadActualizacionesKm', cantidad_actualizaciones_km
                            ),
                            'vehiculo', jsonb_build_object(
                                'id', vehiculo_id, 'matricula', matricula,
                                'marca', marca, 'modelo', modelo
                            ),
                            'vigilanteJefe', jsonb_build_object(
                                'id', jefe_id, 'nombre', jefe_nombre, 'apellidos', jefe_apellidos
                            ),
                            'vigilantes', vigilantes
                        ) ORDER BY id)
                        FROM patrullas_dia
                    ), '[]'::jsonb)
                )::text
                """, new MapSqlParameterSource().addValue("desde", desde).addValue("hasta", hasta), String.class);
    }
}
