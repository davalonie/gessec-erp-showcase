package com.gessec.backend.modules.residente.repository;

import com.gessec.backend.modules.residente.dto.ResidenteDto;
import com.gessec.backend.modules.urbanizacion.dto.UrbanizacionDto;
import com.gessec.backend.modules.zona.dto.residencia.ResidenciaDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.sql.Types;

@Repository
public class ResidenteListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public ResidenteListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<ResidenteDto> buscar(String busqueda, int pagina, int tamano) {
        boolean hayBusqueda = busqueda != null && !busqueda.isBlank();
        MapSqlParameterSource params = new MapSqlParameterSource()
                .addValue("patron", "%" + (busqueda == null ? "" : busqueda.trim()) + "%")
                .addValue("telefono", busqueda == null ? "" : busqueda.replaceAll("[^0-9]", ""))
                .addValue("limite", tamano)
                .addValue("offset", pagina * tamano);

        String filtro = hayBusqueda ? """
                WHERE r.en_alta = TRUE AND (r.nif ILIKE :patron
                   OR r.nombre ILIKE :patron
                   OR r.apellidos ILIKE :patron
                   OR CONCAT_WS(' ', r.nombre, r.apellidos) ILIKE :patron
                   OR r.telefono ILIKE :patron
                   OR (:telefono <> '' AND regexp_replace(r.telefono, '[^0-9]', '', 'g') LIKE '%' || :telefono || '%')
                   OR res.direccion ILIKE :patron
                   OR u.nombre ILIKE :patron)
                """ : " WHERE r.en_alta = TRUE ";

        String sql = """
                SELECT r.id, r.nif, r.nombre, r.apellidos, r.telefono,
                       res.id AS residencia_id, res.direccion,
                       u.id AS urbanizacion_id, u.nombre AS urbanizacion,
                       COUNT(*) OVER() AS total
                FROM residentes r
                JOIN residencias res ON res.id = r.residencia_id
                JOIN zonas z ON z.id = res.id
                JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                """ + filtro + """
                ORDER BY r.id ASC
                LIMIT :limite OFFSET :offset
                """;

        List<Fila> filas = jdbc.query(sql, params, (rs, n) -> {
            ResidenteDto residente = new ResidenteDto();
            residente.setId(rs.getLong("id"));
            residente.setNif(rs.getString("nif"));
            residente.setNombre(rs.getString("nombre"));
            residente.setApellidos(rs.getString("apellidos"));
            residente.setTelefono(rs.getString("telefono"));

            ResidenciaDto residencia = new ResidenciaDto();
            residencia.setId(rs.getLong("residencia_id"));
            residencia.setDireccion(rs.getString("direccion"));
            residencia.setUrbanizacion(new UrbanizacionDto(
                    rs.getLong("urbanizacion_id"), rs.getString("urbanizacion")));
            residente.setResidencia(residencia);
            return new Fila(residente, rs.getLong("total"));
        });

        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::residente).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    public List<ResidenciaDto> opcionesResidencia(Long urbanizacionId) {
        return jdbc.query("""
                SELECT res.id, res.direccion, u.id AS urbanizacion_id, u.nombre AS urbanizacion
                FROM residencias res
                JOIN zonas z ON z.id = res.id
                JOIN urbanizaciones u ON u.id = z.urbanizacion_id
                WHERE u.en_alta = TRUE AND (:urbanizacionId IS NULL OR u.id = :urbanizacionId)
                ORDER BY u.nombre, res.direccion, res.id
                """, new MapSqlParameterSource()
                        .addValue("urbanizacionId", urbanizacionId, Types.BIGINT), (rs, n) -> {
            ResidenciaDto residencia = new ResidenciaDto();
            residencia.setId(rs.getLong("id"));
            residencia.setDireccion(rs.getString("direccion"));
            residencia.setUrbanizacion(new UrbanizacionDto(
                    rs.getLong("urbanizacion_id"), rs.getString("urbanizacion")));
            return residencia;
        });
    }

    private record Fila(ResidenteDto residente, long total) { }
}
