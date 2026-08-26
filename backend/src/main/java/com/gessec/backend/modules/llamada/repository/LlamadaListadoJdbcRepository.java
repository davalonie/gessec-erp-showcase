package com.gessec.backend.modules.llamada.repository;

import com.gessec.backend.shared.dto.EmpleadoReferenciaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaDto;
import com.gessec.backend.modules.llamada.dto.LlamadaEstadisticasDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.sql.Types;
import java.util.Arrays;
import java.util.List;

@Repository
public class LlamadaListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public LlamadaListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<LlamadaDto> buscar(String busqueda, String operador, int pagina, int tamano) {
        String texto = busqueda == null ? "" : busqueda.trim();
        String filtroOperador = operador == null ? "" : operador.trim();
        Long idBusqueda = com.gessec.backend.shared.jdbc.BusquedaRelevante.parsearId(texto);

        MapSqlParameterSource params = new MapSqlParameterSource()
                .addValue("patron", "%" + texto + "%")
                .addValue("idBusqueda", idBusqueda, Types.BIGINT)
                .addValue("operador", filtroOperador)
                .addValue("limite", tamano)
                .addValue("offset", pagina * tamano);

        String filtro = "";
        if (!texto.isBlank()) {
            filtro += """
                    WHERE (CAST(l.id AS TEXT) ILIKE :patron
                       OR l.telefono ILIKE :patron
                       OR CONCAT_WS(' ', op.nombre, op.apellidos) ILIKE :patron
                       OR (:idBusqueda IS NOT NULL AND l.id = :idBusqueda))
                    """;
        }
        if (!filtroOperador.isBlank()) {
            filtro += (filtro.isBlank() ? "WHERE " : "AND ") +
                    "LOWER(CONCAT_WS(' ', op.nombre, op.apellidos)) = LOWER(:operador)\n";
        }

        String orden = "ORDER BY l.id ASC\n";
        if (!texto.isBlank()) {
            orden = """
                    ORDER BY CASE
                        WHEN :idBusqueda IS NOT NULL AND l.id = :idBusqueda THEN 0
                        WHEN CAST(l.id AS TEXT) ILIKE :patron THEN 1
                        WHEN l.telefono ILIKE :patron THEN 2
                        ELSE 3
                    END,
                    l.id ASC
                    """;
        }

        String sql = """
                SELECT l.id, ev.momento, l.telefono, l.descripcion, l.duracion,
                       op.id AS operador_id, op.nombre AS operador_nombre,
                       op.apellidos AS operador_apellidos,
                       inc.id AS incidencia_id,
                       COUNT(*) OVER() AS total
                FROM llamadas l
                JOIN eventos ev ON ev.id = l.id
                LEFT JOIN empleados op ON op.id = l.operador_id
                LEFT JOIN LATERAL (
                    SELECT MIN(i.id) AS id
                    FROM incidencias i
                    WHERE i.evento_id = l.id
                ) inc ON TRUE
                """ + filtro + orden + """
                LIMIT :limite OFFSET :offset
                """;

        List<Fila> filas = jdbc.query(sql, params, (rs, n) -> {
            LlamadaDto llamada = new LlamadaDto();
            llamada.setId(rs.getLong("id"));
            llamada.setMomento(rs.getTimestamp("momento").toLocalDateTime());
            llamada.setTelefono(rs.getString("telefono"));
            llamada.setDescripcion(rs.getString("descripcion"));
            llamada.setDuracion(rs.getInt("duracion"));

            Long operadorId = rs.getObject("operador_id", Long.class);
            if (operadorId != null) {
                llamada.setOperador(new EmpleadoReferenciaDto(operadorId,
                        rs.getString("operador_nombre"), rs.getString("operador_apellidos")));
            }
            llamada.setIncidenciaAsociadaId(rs.getObject("incidencia_id", Long.class));
            return new Fila(llamada, rs.getLong("total"));
        });

        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::llamada).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    public Resumen resumen() {
        return jdbc.queryForObject("""
                SELECT COUNT(*) AS total,
                       COALESCE(SUM(l.duracion) FILTER (WHERE l.duracion > 0), 0) AS suma,
                       COUNT(*) FILTER (WHERE l.duracion > 0) AS con_duracion,
                       ARRAY_AGG(DISTINCT CONCAT_WS(' ', e.nombre, e.apellidos)
                                 ORDER BY CONCAT_WS(' ', e.nombre, e.apellidos))
                           FILTER (WHERE e.id IS NOT NULL) AS operadores
                FROM llamadas l
                LEFT JOIN empleados e ON e.id = l.operador_id
                """, new MapSqlParameterSource(), (rs, n) -> {
            long conDuracion = rs.getLong("con_duracion");
            return new Resumen(new LlamadaEstadisticasDto(rs.getLong("total"),
                    conDuracion == 0 ? 0 : rs.getLong("suma") / conDuracion),
                    rs.getArray("operadores") == null ? List.of()
                            : Arrays.asList((String[]) rs.getArray("operadores").getArray()));
        });
    }

    public record Resumen(LlamadaEstadisticasDto estadisticas, List<String> operadores) { }
    private record Fila(LlamadaDto llamada, long total) { }
}
