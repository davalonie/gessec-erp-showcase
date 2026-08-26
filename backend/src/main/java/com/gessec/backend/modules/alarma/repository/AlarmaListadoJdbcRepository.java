package com.gessec.backend.modules.alarma.repository;

import com.gessec.backend.modules.alarma.domain.TipoAlarma;
import com.gessec.backend.modules.alarma.dto.AlarmaDto;
import com.gessec.backend.modules.alarma.dto.AlarmaEstadisticasDto;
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
public class AlarmaListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public AlarmaListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<AlarmaDto> buscar(String busqueda, String urbanizacion, TipoAlarma tipo, TipoAlarma tipoBusqueda,
                            Boolean manual, Boolean activa, int pagina, int tamano) {
        Filtro filtro = filtro(busqueda, urbanizacion, tipo, tipoBusqueda, manual, activa);
        Long idBusqueda = com.gessec.backend.shared.jdbc.BusquedaRelevante.parsearId(busqueda);
        MapSqlParameterSource params = filtro.params()
                .addValue("idBusqueda", idBusqueda, Types.BIGINT)
                .addValue("limite", tamano).addValue("offset", pagina * tamano);
        String orden = com.gessec.backend.shared.jdbc.BusquedaRelevante.ordenarPorId(
                "a", "a.id ASC", busqueda != null && !busqueda.isBlank());
        List<Fila> filas = jdbc.query("""
                SELECT a.id, a.tipo_alarma, a.activacion_manual, a.activa, a.latitud, a.longitud,
                       z.id AS zona_id, u.id AS urbanizacion_id, u.nombre AS urbanizacion,
                       r.direccion, zc.descripcion AS zona_comun,
                       COUNT(*) OVER() AS total
                FROM alarmas a
                JOIN zonas z ON z.id = a.zona_id
                JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                LEFT JOIN residencias r ON r.id = z.id
                LEFT JOIN zonas_comunes zc ON zc.id = z.id
                """ + filtro.sql() + orden + " LIMIT :limite OFFSET :offset", params,
                (rs, n) -> new Fila(mapear(rs), rs.getLong("total")));
        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::alarma).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    public Resumen resumen() {
        return jdbc.queryForObject("""
                SELECT COUNT(*) AS total,
                       COUNT(*) FILTER (WHERE a.activa) AS activas,
                       COUNT(*) FILTER (WHERE a.activacion_manual) AS manuales,
                       ARRAY_AGG(DISTINCT u.nombre ORDER BY u.nombre) AS urbanizaciones
                FROM alarmas a
                JOIN zonas z ON z.id = a.zona_id
                JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                WHERE a.en_alta = TRUE
                """, new MapSqlParameterSource(), (rs, n) -> new Resumen(
                new AlarmaEstadisticasDto(rs.getLong("total"), rs.getLong("activas"), rs.getLong("manuales")),
                arrayTexto(rs.getArray("urbanizaciones"))));
    }

    private static AlarmaDto mapear(ResultSet rs) throws SQLException {
        AlarmaDto dto = new AlarmaDto();
        dto.setId(rs.getLong("id"));
        dto.setTipo(TipoAlarma.valueOf(rs.getString("tipo_alarma")));
        dto.setActivacionManual(rs.getBoolean("activacion_manual"));
        dto.setActiva(rs.getBoolean("activa"));
        dto.setLatitud(rs.getObject("latitud", Double.class));
        dto.setLongitud(rs.getObject("longitud", Double.class));
        dto.setZona(zona(rs));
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

    private static Filtro filtro(String busqueda, String urbanizacion, TipoAlarma tipo,
                                 TipoAlarma tipoBusqueda, Boolean manual, Boolean activa) {
        StringBuilder sql = new StringBuilder(" WHERE a.en_alta = TRUE");
        MapSqlParameterSource params = new MapSqlParameterSource();
        if (busqueda != null && !busqueda.isBlank()) {
            sql.append(" AND (CAST(a.id AS TEXT) ILIKE :patron OR u.nombre ILIKE :patron");
            params.addValue("patron", "%" + busqueda.trim() + "%");
            if (tipoBusqueda != null) {
                sql.append(" OR a.tipo_alarma = :tipoBusqueda");
                params.addValue("tipoBusqueda", tipoBusqueda.name());
            }
            sql.append(')');
        }
        if (urbanizacion != null && !urbanizacion.isBlank()) {
            sql.append(" AND LOWER(u.nombre) = LOWER(:urbanizacion)");
            params.addValue("urbanizacion", urbanizacion);
        }
        if (tipo != null) { sql.append(" AND a.tipo_alarma = :tipo"); params.addValue("tipo", tipo.name()); }
        if (manual != null) { sql.append(" AND a.activacion_manual = :manual"); params.addValue("manual", manual); }
        if (activa != null) { sql.append(" AND a.activa = :activa"); params.addValue("activa", activa); }
        return new Filtro(sql.toString(), params);
    }

    private static List<String> arrayTexto(java.sql.Array sqlArray) throws SQLException {
        return sqlArray == null ? List.of() : Arrays.asList((String[]) sqlArray.getArray());
    }

    public record Resumen(AlarmaEstadisticasDto estadisticas, List<String> urbanizaciones) { }
    private record Fila(AlarmaDto alarma, long total) { }
    private record Filtro(String sql, MapSqlParameterSource params) { }
}
