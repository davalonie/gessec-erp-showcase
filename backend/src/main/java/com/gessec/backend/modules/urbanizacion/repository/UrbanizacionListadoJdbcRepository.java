package com.gessec.backend.modules.urbanizacion.repository;

import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionEstadisticasDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionListadoDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionZonaDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.util.ArrayList;
import java.util.List;

@Repository
public class UrbanizacionListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public UrbanizacionListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<UrbanizacionListadoDto> buscar(String busqueda, String contrato, int pagina, int tamano) {
        MapSqlParameterSource params = new MapSqlParameterSource()
                .addValue("buscar", busqueda != null && !busqueda.isBlank())
                .addValue("patron", "%" + (busqueda == null ? "" : busqueda.trim()) + "%")
                .addValue("filtrarContrato", contrato != null && !contrato.isBlank() && !"Todos".equals(contrato))
                .addValue("contrato", contrato == null ? "" : contrato)
                .addValue("limite", tamano)
                .addValue("offset", pagina * tamano);

        List<Fila> filas = jdbc.query("""
                WITH conteos_zona AS (
                    SELECT z.urbanizacion_id,
                           COUNT(r.id)::int AS residencias,
                           COUNT(zc.id)::int AS zonas_comunes
                    FROM zonas z
                    LEFT JOIN residencias r ON r.id = z.id
                    LEFT JOIN zonas_comunes zc ON zc.id = z.id
                    GROUP BY z.urbanizacion_id
                ), base AS (
                    SELECT u.id, u.nombre,
                           COALESCE(cz.residencias, 0) AS residencias,
                           COALESCE(cz.zonas_comunes, 0) AS zonas_comunes,
                           COALESCE(c.estado, 'Sin contrato') AS estado,
                           c.fecha_contratacion, c.fecha_fin,
                           c.num_min_patrullas_semanales, c.tiempo_respuesta,
                           c.penalizacion_economica
                    FROM urbanizaciones u
                    LEFT JOIN conteos_zona cz ON cz.urbanizacion_id = u.id
                    LEFT JOIN LATERAL (
                        SELECT c.*,
                               CASE WHEN c.fecha_contratacion > CURRENT_DATE THEN 'Futuro'
                                    WHEN c.fecha_fin >= CURRENT_DATE THEN 'Vigente'
                                    ELSE 'Caducado' END AS estado
                        FROM contratos c
                        WHERE c.urbanizacion_id = u.id
                        ORDER BY (CURRENT_DATE BETWEEN c.fecha_contratacion AND c.fecha_fin) DESC,
                                 c.fecha_fin DESC
                        LIMIT 1
                    ) c ON TRUE
                    WHERE u.en_alta = TRUE
                ), filtradas AS (
                    SELECT * FROM base
                    WHERE (NOT :buscar OR nombre ILIKE :patron)
                      AND (NOT :filtrarContrato OR estado = :contrato)
                ), pagina AS (
                    SELECT * FROM filtradas ORDER BY id ASC LIMIT :limite OFFSET :offset
                )
                SELECT p.*, t.total
                FROM (SELECT COUNT(*) AS total FROM filtradas) t
                LEFT JOIN pagina p ON TRUE
                ORDER BY p.id
                """, params, (rs, n) -> new Fila(
                rs.getObject("id", Long.class),
                rs.getString("nombre"),
                rs.getInt("residencias"),
                rs.getInt("zonas_comunes"),
                rs.getString("estado"),
                rs.getDate("fecha_contratacion") == null ? null : rs.getDate("fecha_contratacion").toLocalDate(),
                rs.getDate("fecha_fin") == null ? null : rs.getDate("fecha_fin").toLocalDate(),
                rs.getObject("num_min_patrullas_semanales", Integer.class),
                rs.getObject("tiempo_respuesta", Integer.class),
                rs.getObject("penalizacion_economica", Double.class),
                rs.getLong("total")));

        long total = filas.isEmpty() ? 0 : filas.getFirst().total();
        List<UrbanizacionListadoDto> contenido = new ArrayList<>();
        for (Fila f : filas) {
            if (f.id() != null) contenido.add(new UrbanizacionListadoDto(f.id(), f.nombre(), f.residencias(),
                    f.zonasComunes(), f.estado(), f.inicio(), f.fin(), f.patrullas(), f.respuesta(), f.penalizacion()));
        }
        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(contenido, total);
    }

    public UrbanizacionEstadisticasDto estadisticas() {
        return jdbc.queryForObject("""
                SELECT (SELECT COUNT(*) FROM urbanizaciones WHERE en_alta = TRUE) AS total,
                       (SELECT COUNT(*) FROM zonas) AS zonas,
                       (SELECT COUNT(DISTINCT c.urbanizacion_id) FROM contratos c
                        JOIN urbanizaciones u ON u.id = c.urbanizacion_id
                        WHERE u.en_alta = TRUE AND c.fecha_contratacion <= CURRENT_DATE
                          AND c.fecha_fin >= CURRENT_DATE) AS con_contrato
                """, new MapSqlParameterSource(), (rs, n) -> new UrbanizacionEstadisticasDto(
                rs.getLong("total"), rs.getLong("zonas"), rs.getLong("con_contrato")));
    }

    public List<UrbanizacionZonaDto> zonas(long urbanizacionId) {
        return jdbc.query("""
                SELECT r.id, 'Residencia' AS tipo, r.direccion AS texto
                FROM residencias r JOIN zonas z ON z.id = r.id
                WHERE z.urbanizacion_id = :id
                UNION ALL
                SELECT zc.id, 'Zona Comun' AS tipo, zc.descripcion AS texto
                FROM zonas_comunes zc JOIN zonas z ON z.id = zc.id
                WHERE z.urbanizacion_id = :id
                ORDER BY tipo, texto
                """, new MapSqlParameterSource("id", urbanizacionId),
                (rs, n) -> new UrbanizacionZonaDto(rs.getLong("id"), rs.getString("tipo"), rs.getString("texto")));
    }

    private record Fila(Long id, String nombre, int residencias, int zonasComunes, String estado,
                        java.time.LocalDate inicio, java.time.LocalDate fin, Integer patrullas,
                        Integer respuesta, Double penalizacion, long total) { }
}
