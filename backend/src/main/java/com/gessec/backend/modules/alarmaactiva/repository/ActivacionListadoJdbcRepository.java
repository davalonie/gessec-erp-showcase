package com.gessec.backend.modules.alarmaactiva.repository;

import com.gessec.backend.modules.alarma.domain.TipoAlarma;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.alarmaactiva.dto.ActivacionEstadisticasDto;
import com.gessec.backend.modules.alarmaactiva.dto.AlarmaActivaDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import com.gessec.backend.modules.zona.dto.zona.ZonaDto;
import com.gessec.backend.modules.zona.dto.zonacomun.ZonaComunDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Types;
import java.util.Arrays;
import java.util.List;

@Repository
public class ActivacionListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public ActivacionListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<AlarmaActivaDto> buscar(String busqueda, EstadoActivacion estado, String urbanizacion,
                            int pagina, int tamano) {
        Filtro filtro = filtro(busqueda, estado, urbanizacion);
        Long idBusqueda = com.gessec.backend.shared.jdbc.BusquedaRelevante.parsearId(busqueda);
        MapSqlParameterSource params = filtro.params()
                .addValue("idBusqueda", idBusqueda, Types.BIGINT)
                .addValue("limite", tamano).addValue("offset", pagina * tamano);
        String orden = com.gessec.backend.shared.jdbc.BusquedaRelevante.ordenarPorId(
                "aa", "aa.id ASC", busqueda != null && !busqueda.isBlank());
        List<Fila> filas = jdbc.query("""
                SELECT aa.id, ev.momento, aa.estado_activacion, aa.ultimo_disparo,
                       a.id AS alarma_id, a.tipo_alarma, a.activacion_manual, a.activa,
                       a.latitud, a.longitud, z.id AS zona_id,
                       u.id AS urbanizacion_id, u.nombre AS urbanizacion,
                       r.direccion, zc.descripcion AS zona_comun,
                       inc.id AS incidencia_id, COUNT(*) OVER() AS total
                FROM alarmas_activas aa
                JOIN eventos ev ON ev.id = aa.id
                JOIN alarmas a ON a.id = aa.alarma_id
                JOIN zonas z ON z.id = a.zona_id
                JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                LEFT JOIN residencias r ON r.id = z.id
                LEFT JOIN zonas_comunes zc ON zc.id = z.id
                LEFT JOIN LATERAL (
                    SELECT MIN(i.id) AS id FROM incidencias i WHERE i.evento_id = aa.id
                ) inc ON TRUE
                """ + filtro.sql() + orden + " LIMIT :limite OFFSET :offset", params,
                (rs, n) -> new Fila(mapear(rs), rs.getLong("total")));
        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::activacion).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    public Resumen resumen() {
        return jdbc.queryForObject("""
                SELECT COUNT(*) AS total,
                       COUNT(*) FILTER (WHERE aa.estado_activacion = 'RECIBIDA') AS recibidas,
                       COUNT(*) FILTER (WHERE aa.estado_activacion IN ('VERIFICANDO','CONFIRMADA','EN_CURSO')) AS proceso,
                       COUNT(*) FILTER (WHERE aa.estado_activacion IN ('FALSA','RESUELTA')) AS terminadas,
                       ARRAY_AGG(DISTINCT u.nombre ORDER BY u.nombre) AS urbanizaciones
                FROM alarmas_activas aa
                JOIN alarmas a ON a.id = aa.alarma_id
                JOIN zonas z ON z.id = a.zona_id
                JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                """, new MapSqlParameterSource(), (rs, n) -> new Resumen(
                new ActivacionEstadisticasDto(rs.getLong("total"), rs.getLong("recibidas"),
                        rs.getLong("proceso"), rs.getLong("terminadas")),
                arrayTexto(rs.getArray("urbanizaciones"))));
    }

    private static AlarmaActivaDto mapear(ResultSet rs) throws SQLException {
        AlarmaActivaDto dto = new AlarmaActivaDto();
        dto.setId(rs.getLong("id"));
        dto.setMomento(rs.getTimestamp("momento").toLocalDateTime());
        dto.setEstadoActivacion(EstadoActivacion.valueOf(rs.getString("estado_activacion")));
        dto.setUltimoDisparo(rs.getTimestamp("ultimo_disparo").toLocalDateTime());
        dto.setIncidenciaAsociadaId(rs.getObject("incidencia_id", Long.class));

        AlarmaDto alarma = new AlarmaDto();
        alarma.setId(rs.getLong("alarma_id"));
        alarma.setTipo(TipoAlarma.valueOf(rs.getString("tipo_alarma")));
        alarma.setActivacionManual(rs.getBoolean("activacion_manual"));
        alarma.setActiva(rs.getBoolean("activa"));
        alarma.setLatitud(rs.getObject("latitud", Double.class));
        alarma.setLongitud(rs.getObject("longitud", Double.class));
        alarma.setZona(zona(rs));
        dto.setAlarma(alarma);
        return dto;
    }

    private static ZonaDto zona(ResultSet rs) throws SQLException {
        ZonaDto zona;
        if (rs.getString("direccion") != null) {
            ResidenciaDto r = new ResidenciaDto();
            r.setDireccion(rs.getString("direccion"));
            zona = r;
        } else {
            ZonaComunDto z = new ZonaComunDto();
            z.setDescripcion(rs.getString("zona_comun"));
            zona = z;
        }
        zona.setId(rs.getLong("zona_id"));
        zona.setUrbanizacion(new UrbanizacionDto(rs.getLong("urbanizacion_id"), rs.getString("urbanizacion")));
        return zona;
    }

    private static Filtro filtro(String busqueda, EstadoActivacion estado, String urbanizacion) {
        StringBuilder sql = new StringBuilder(" WHERE 1=1");
        MapSqlParameterSource params = new MapSqlParameterSource();
        if (busqueda != null && !busqueda.isBlank()) {
            sql.append(" AND (CAST(aa.id AS TEXT) ILIKE :patron OR u.nombre ILIKE :patron)");
            params.addValue("patron", "%" + busqueda.trim() + "%");
        }
        if (estado != null) {
            sql.append(" AND aa.estado_activacion = :estado");
            params.addValue("estado", estado.name());
        }
        if (urbanizacion != null && !urbanizacion.isBlank()) {
            sql.append(" AND LOWER(u.nombre) = LOWER(:urbanizacion)");
            params.addValue("urbanizacion", urbanizacion);
        }
        return new Filtro(sql.toString(), params);
    }

    private static List<String> arrayTexto(java.sql.Array sqlArray) throws SQLException {
        return sqlArray == null ? List.of() : Arrays.asList((String[]) sqlArray.getArray());
    }

    public record Resumen(ActivacionEstadisticasDto estadisticas, List<String> urbanizaciones) { }
    private record Fila(AlarmaActivaDto activacion, long total) { }
    private record Filtro(String sql, MapSqlParameterSource params) { }
}
