package com.gessec.backend.modules.vehiculos.repository;

import com.gessec.backend.modules.vehiculos.dto.VehiculoDto;
import org.springframework.jdbc.core.namedparam.MapSqlParameterSource;
import org.springframework.jdbc.core.namedparam.NamedParameterJdbcTemplate;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public class VehiculoListadoJdbcRepository {

    private final NamedParameterJdbcTemplate jdbc;

    public VehiculoListadoJdbcRepository(NamedParameterJdbcTemplate jdbc) {
        this.jdbc = jdbc;
    }

    public com.gessec.backend.shared.jdbc.ResultadoJdbc<VehiculoDto> buscar(String busqueda, int pagina, int tamano) {
        boolean buscar = busqueda != null && !busqueda.isBlank();
        MapSqlParameterSource params = new MapSqlParameterSource()
                .addValue("buscar", buscar)
                .addValue("patron", "%" + (busqueda == null ? "" : busqueda.trim()) + "%")
                .addValue("limite", tamano)
                .addValue("offset", pagina * tamano);
        List<Fila> filas = jdbc.query("""
                SELECT v.id, v.matricula, v.fecha_matriculacion, v.marca, v.modelo, v.detalles,
                       COUNT(*) OVER() AS total
                FROM vehiculos v
                WHERE v.en_alta = TRUE
                  AND (NOT :buscar
                   OR v.matricula ILIKE :patron
                   OR v.marca ILIKE :patron
                   OR v.modelo ILIKE :patron
                   OR COALESCE(v.detalles, '') ILIKE :patron)
                ORDER BY v.id DESC
                LIMIT :limite OFFSET :offset
                """, params, (rs, n) -> {
            VehiculoDto dto = new VehiculoDto();
            dto.setId(rs.getLong("id"));
            dto.setMatricula(rs.getString("matricula"));
            dto.setFechaMatriculacion(rs.getDate("fecha_matriculacion") == null ? null
                    : rs.getDate("fecha_matriculacion").toLocalDate());
            dto.setMarca(rs.getString("marca"));
            dto.setModelo(rs.getString("modelo"));
            dto.setDetalles(rs.getString("detalles"));
            return new Fila(dto, rs.getLong("total"));
        });
        return new com.gessec.backend.shared.jdbc.ResultadoJdbc<>(filas.stream().map(Fila::vehiculo).toList(),
                filas.isEmpty() ? 0 : filas.getFirst().total());
    }

    private record Fila(VehiculoDto vehiculo, long total) { }
}
