package com.gessec.backend.modules.patrulla.repository;

import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadResultadoDto;
import com.gessec.backend.modules.patrulla.dto.PatrullaDisponibilidadSolicitudDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.HashSet;
import java.util.List;
import java.util.Map;
import java.util.Set;
import java.util.StringJoiner;

/** Consulta ligera para el selector de Nueva patrulla; evita materializar entidades y colecciones JPA. */
@Repository
public class PatrullaDisponibilidadJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public PatrullaDisponibilidadJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public PatrullaDisponibilidadDto obtener(LocalDate fecha, LocalDateTime inicio, LocalDateTime fin) {
        Set<Long> vehiculos = new HashSet<>();
        Set<Long> empleados = new HashSet<>();
        MapSqlParameterSource parameters = new MapSqlParameterSource()
                .addValue("fecha", fecha)
                .addValue("inicio", inicio)
                .addValue("fin", fin);

        jdbc.query("""
                WITH vehiculos_solapados AS (
                    SELECT p.id, p.vehiculo_id, p.vigilante_jefe_id
                    FROM patrullas p
                    JOIN turnos t ON t.id = p.turno_id
                    WHERE t.fecha_inicio BETWEEN :fecha - 1 AND :fecha + 1
                      AND p.en_alta = TRUE
                      AND (t.fecha_inicio + t.hora_inicio) < :fin
                      AND (t.fecha_inicio
                           + CASE WHEN t.hora_fin <= t.hora_inicio THEN 1 ELSE 0 END
                           + t.hora_fin) > :inicio
                ), empleados_sin_descanso AS (
                    SELECT p.id, p.vigilante_jefe_id
                    FROM patrullas p
                    JOIN turnos t ON t.id = p.turno_id
                    WHERE t.fecha_inicio BETWEEN :fecha - 1 AND :fecha + 1
                      AND p.en_alta = TRUE
                      AND (t.fecha_inicio + t.hora_inicio) > :inicio - INTERVAL '24 hours'
                      AND (t.fecha_inicio + t.hora_inicio) < :inicio + INTERVAL '24 hours'
                ), ocupados AS (
                    SELECT 'V' AS tipo, vehiculo_id AS id FROM vehiculos_solapados
                    UNION ALL
                    SELECT 'E', vigilante_jefe_id FROM empleados_sin_descanso
                    UNION
                    SELECT 'E', pv.vigilante_id
                    FROM patrulla_vigilantes pv
                    JOIN empleados_sin_descanso ps ON ps.id = pv.patrulla_id
                    UNION
                    SELECT 'E', d.empleado_id
                    FROM disponibilidad d
                    WHERE d.tipo_disponibilidad <> 'EN_ACTIVO'
                      AND d.fecha_inicio <= :fecha
                      AND (d.fecha_fin IS NULL OR d.fecha_fin >= :fecha)
                )
                SELECT tipo, id FROM ocupados WHERE id IS NOT NULL
                """, parameters, rs -> {
            long id = rs.getLong("id");
            if ("V".equals(rs.getString("tipo"))) vehiculos.add(id);
            else empleados.add(id);
        });
        return new PatrullaDisponibilidadDto(vehiculos, empleados);
    }

    /** Resuelve todos los intervalos en una sola ida a PostgreSQL. */
    public List<PatrullaDisponibilidadResultadoDto> obtenerLote(
            List<PatrullaDisponibilidadSolicitudDto> solicitudes) {
        if (solicitudes.isEmpty()) return List.of();

        MapSqlParameterSource parameters = new MapSqlParameterSource();
        StringJoiner values = new StringJoiner(",\n");
        Map<Integer, Set<Long>> vehiculos = new HashMap<>();
        Map<Integer, Set<Long>> empleados = new HashMap<>();

        for (int position = 0; position < solicitudes.size(); position++) {
            PatrullaDisponibilidadSolicitudDto solicitud = solicitudes.get(position);
            LocalDateTime inicio = solicitud.fecha().atTime(solicitud.horaInicio());
            LocalDateTime fin = solicitud.fecha()
                    .plusDays(!solicitud.horaFin().isAfter(solicitud.horaInicio()) ? 1 : 0)
                    .atTime(solicitud.horaFin());
            values.add("(CAST(:indice" + position + " AS integer), CAST(:fecha" + position
                    + " AS date), CAST(:inicio" + position + " AS timestamp), CAST(:fin"
                    + position + " AS timestamp))");
            parameters.addValue("indice" + position, solicitud.indice())
                    .addValue("fecha" + position, solicitud.fecha())
                    .addValue("inicio" + position, inicio)
                    .addValue("fin" + position, fin);
            vehiculos.put(solicitud.indice(), new HashSet<>());
            empleados.put(solicitud.indice(), new HashSet<>());
        }

        String sql = """
                WITH solicitudes(indice, fecha, inicio, fin) AS (
                    VALUES
                """ + values + """
                ), vehiculos_solapados AS (
                    SELECT s.indice, p.id, p.vehiculo_id, p.vigilante_jefe_id
                    FROM solicitudes s
                    JOIN turnos t ON t.fecha_inicio BETWEEN s.fecha - 1 AND s.fecha + 1
                      AND (t.fecha_inicio + t.hora_inicio) < s.fin
                      AND (t.fecha_inicio
                           + CASE WHEN t.hora_fin <= t.hora_inicio THEN 1 ELSE 0 END
                           + t.hora_fin) > s.inicio
                    JOIN patrullas p ON p.turno_id = t.id AND p.en_alta = TRUE
                ), empleados_sin_descanso AS (
                    SELECT s.indice, p.id, p.vigilante_jefe_id
                    FROM solicitudes s
                    JOIN turnos t ON t.fecha_inicio BETWEEN s.fecha - 1 AND s.fecha + 1
                      AND (t.fecha_inicio + t.hora_inicio) > s.inicio - INTERVAL '24 hours'
                      AND (t.fecha_inicio + t.hora_inicio) < s.inicio + INTERVAL '24 hours'
                    JOIN patrullas p ON p.turno_id = t.id AND p.en_alta = TRUE
                ), ocupados AS (
                    SELECT indice, 'V' AS tipo, vehiculo_id AS id FROM vehiculos_solapados
                    UNION
                    SELECT indice, 'E', vigilante_jefe_id FROM empleados_sin_descanso
                    UNION
                    SELECT ps.indice, 'E', pv.vigilante_id
                    FROM patrulla_vigilantes pv
                    JOIN empleados_sin_descanso ps ON ps.id = pv.patrulla_id
                    UNION
                    SELECT s.indice, 'E', d.empleado_id
                    FROM solicitudes s
                    JOIN disponibilidad d ON d.tipo_disponibilidad <> 'EN_ACTIVO'
                      AND d.fecha_inicio <= s.fecha
                      AND (d.fecha_fin IS NULL OR d.fecha_fin >= s.fecha)
                )
                SELECT indice, tipo, id FROM ocupados WHERE id IS NOT NULL
                """;

        jdbc.query(sql, parameters, rs -> {
            int indice = rs.getInt("indice");
            Set<Long> destino = "V".equals(rs.getString("tipo"))
                    ? vehiculos.get(indice) : empleados.get(indice);
            if (destino != null) destino.add(rs.getLong("id"));
        });

        List<PatrullaDisponibilidadResultadoDto> result = new ArrayList<>(solicitudes.size());
        for (PatrullaDisponibilidadSolicitudDto solicitud : solicitudes) {
            result.add(new PatrullaDisponibilidadResultadoDto(solicitud.indice(),
                    vehiculos.get(solicitud.indice()), empleados.get(solicitud.indice())));
        }
        return result;
    }
}
