package com.gessec.backend.modules.centrooperativo.repository;

import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.time.LocalDateTime;

@Repository
public class CentroOperativoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public CentroOperativoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public String resumen(LocalDateTime ahora) {
        return jdbc.queryForObject("""
                WITH activaciones_pendientes AS (
                    SELECT aa.id,
                           to_char(ev.momento AT TIME ZONE 'UTC',
                                   'YYYY-MM-DD"T"HH24:MI:SS.US"Z"') AS momento,
                           aa.estado_activacion,
                           a.tipo_alarma, a.activa, a.latitud, a.longitud,
                           u.id AS urbanizacion_id, u.nombre AS urbanizacion
                    FROM alarmas_activas aa
                    JOIN eventos ev ON ev.id = aa.id
                    JOIN alarmas a ON a.id = aa.alarma_id
                    JOIN zonas z ON z.id = a.zona_id
                    JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                    WHERE aa.estado_activacion NOT IN ('FALSA', 'RESUELTA')
                      AND NOT EXISTS (SELECT 1 FROM incidencias i WHERE i.evento_id = aa.id)
                ), incidencias_activas AS (
                    SELECT i.id, i.tipo, i.prioridad, i.patrulla_id,
                           u.id AS urbanizacion_id, u.nombre AS urbanizacion
                    FROM incidencias i
                    JOIN zonas z ON z.id = i.zona_id
                    JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                    WHERE i.estado NOT IN ('RESUELTA', 'CANCELADA')
                ), patrullas_disponibles AS (
                    SELECT p.id, u.id AS urbanizacion_id, u.nombre AS urbanizacion,
                           v.id AS vehiculo_id, v.matricula,
                           e.id AS responsable_id, e.nombre AS responsable_nombre,
                           e.apellidos AS responsable_apellidos
                    FROM patrullas p
                    JOIN turnos t ON t.id = p.turno_id
                    JOIN urbanizaciones u ON u.id = p.urbanizacion_id
                    JOIN vehiculos v ON v.id = p.vehiculo_id
                    JOIN empleados e ON e.id = p.vigilante_jefe_id
                    WHERE :ahora >= (t.fecha_inicio + t.hora_inicio)
                      AND p.en_alta = TRUE AND u.en_alta = TRUE
                      AND v.en_alta = TRUE AND e.en_alta = TRUE
                      AND :ahora <= (t.fecha_inicio + t.hora_fin
                          + CASE WHEN t.hora_fin <= t.hora_inicio
                                 THEN INTERVAL '1 day' ELSE INTERVAL '0 day' END)
                      AND NOT EXISTS (
                          SELECT 1 FROM incidencias i
                          WHERE i.patrulla_id = p.id
                            AND i.estado NOT IN ('RESUELTA', 'CANCELADA')
                      )
                )
                SELECT jsonb_build_object(
                    'estadisticas', jsonb_build_object(
                        'alarmasTotal', (SELECT COUNT(*) FROM alarmas WHERE en_alta = TRUE),
                        'activacionesPendientes', (SELECT COUNT(*) FROM activaciones_pendientes),
                        'incidenciasActivas', (SELECT COUNT(*) FROM incidencias_activas),
                        'patrullasDisponibles', (SELECT COUNT(*) FROM patrullas_disponibles)
                    ),
                    'activaciones', COALESCE((
                        SELECT jsonb_agg(jsonb_build_object(
                            'id', id, 'momento', momento, 'estado', estado_activacion,
                            'tipo', tipo_alarma, 'activa', activa,
                            'latitud', latitud, 'longitud', longitud,
                            'urbanizacionId', urbanizacion_id, 'urbanizacion', urbanizacion
                        ) ORDER BY momento DESC, id DESC)
                        FROM activaciones_pendientes
                    ), '[]'::jsonb),
                    'incidencias', COALESCE((
                        SELECT jsonb_agg(jsonb_build_object(
                            'id', id, 'tipo', tipo, 'prioridad', prioridad,
                            'patrullaId', patrulla_id,
                            'urbanizacionId', urbanizacion_id, 'urbanizacion', urbanizacion
                        ) ORDER BY CASE prioridad WHEN 'ALTA' THEN 1 WHEN 'MEDIA' THEN 2 ELSE 3 END, id)
                        FROM incidencias_activas
                    ), '[]'::jsonb),
                    'patrullasDisponibles', COALESCE((
                        SELECT jsonb_agg(jsonb_build_object(
                            'id', id, 'urbanizacionId', urbanizacion_id, 'urbanizacion', urbanizacion,
                            'vehiculoId', vehiculo_id, 'matricula', matricula,
                            'responsableId', responsable_id, 'responsableNombre', responsable_nombre,
                            'responsableApellidos', responsable_apellidos
                        ) ORDER BY id)
                        FROM patrullas_disponibles
                    ), '[]'::jsonb)
                )::text
                """, new MapSqlParameterSource("ahora", ahora), String.class);
    }
}
