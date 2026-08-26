package com.gessec.backend.modules.patrulla.repository;

import com.gessec.backend.modules.patrulla.dto.PatrullaEstadisticasDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.time.LocalDateTime;
import java.util.Arrays;
import java.util.List;

/** Consultas agregadas separadas del listado detallado de patrullas. */
@Repository
public class PatrullaResumenJdbcRepository {
    private static final String ESTADO = """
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
    private final NamedParameterJdbcTemplate jdbc;

    public PatrullaResumenJdbcRepository(NamedParameterJdbcTemplate jdbc) { this.jdbc = jdbc; }

    public Resumen resumen(LocalDateTime ahora) {
        String sql = """
                WITH estados AS (
                    SELECT %s AS estado
                    FROM patrullas p JOIN turnos t ON t.id=p.turno_id
                    WHERE p.en_alta = TRUE
                ), estadisticas AS (
                    SELECT COUNT(*) AS total,
                           COUNT(*) FILTER (WHERE estado='Futuro') AS futuras,
                           COUNT(*) FILTER (WHERE estado='En servicio libre') AS libres,
                           COUNT(*) FILTER (WHERE estado='En servicio ocupado') AS ocupadas,
                           COUNT(*) FILTER (WHERE estado='Caducado') AS caducadas FROM estados
                ), opciones AS (
                    SELECT ARRAY_AGG(DISTINCT u.nombre ORDER BY u.nombre) AS urbanizaciones
                    FROM patrullas p JOIN urbanizaciones u ON u.id=p.urbanizacion_id
                    WHERE p.en_alta = TRUE
                ) SELECT e.*,o.urbanizaciones FROM estadisticas e CROSS JOIN opciones o
                """.formatted(ESTADO);
        return jdbc.queryForObject(sql, new MapSqlParameterSource("ahora", ahora), (rs, n) -> new Resumen(
                new PatrullaEstadisticasDto(rs.getLong("total"), rs.getLong("futuras"),
                        rs.getLong("libres"), rs.getLong("ocupadas"), rs.getLong("caducadas")),
                rs.getArray("urbanizaciones") == null ? List.of()
                        : Arrays.asList((String[]) rs.getArray("urbanizaciones").getArray())));
    }

    public record Resumen(PatrullaEstadisticasDto estadisticas, List<String> urbanizaciones) { }
}
