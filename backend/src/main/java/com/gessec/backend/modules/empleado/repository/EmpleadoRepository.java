package com.gessec.backend.modules.empleado.repository;

import com.gessec.backend.modules.disponibilidad.domain.TipoDisponibilidad;
import com.gessec.backend.modules.empleado.domain.EmpleadoEntity;
import com.gessec.backend.modules.empleado.domain.TipoEmpleado;
import com.gessec.backend.modules.empleado.dto.EmpleadoEstadisticasDto;
import org.springframework.data.domain.Pageable;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.time.LocalDate;
import java.time.LocalDateTime;
import java.util.List;

@Repository
public interface EmpleadoRepository
        extends JpaRepository<EmpleadoEntity, Long> {

    @Query(value = """
            SELECT EXISTS (
                SELECT 1 FROM patrullas p
                JOIN turnos t ON t.id = p.turno_id
                WHERE p.en_alta = TRUE
                  AND (t.fecha_inicio
                       + CASE WHEN t.hora_fin <= t.hora_inicio THEN 1 ELSE 0 END
                       + t.hora_fin) > :ahora
                  AND (p.vigilante_jefe_id = :id OR EXISTS (
                      SELECT 1 FROM patrulla_vigilantes pv
                      WHERE pv.patrulla_id = p.id AND pv.vigilante_id = :id
                  ))
            )
            """, nativeQuery = true)
    boolean tienePatrullasFuturas(@Param("id") Long id, @Param("ahora") LocalDateTime ahora);

    // Solo contenido (Pageable = limit/offset, sin query de count): el total lo da
    // calcularEstadisticas, así una sola petición cubre página + tarjetas.
    @EntityGraph(attributePaths = "cuenta")
    @Query("""
            SELECT e FROM EmpleadoEntity e
            WHERE (:patron IS NULL
                   OR LOWER(e.nombre) LIKE :patron
                   OR LOWER(e.apellidos) LIKE :patron
                   OR LOWER(e.nif) LIKE :patron)
            AND (:tipo IS NULL OR e.tipoEmpleado = :tipo)
            ORDER BY e.id ASC
            """)
    List<EmpleadoEntity> buscarPaginado(
            @Param("patron") String patron,
            @Param("tipo") TipoEmpleado tipo,
            Pageable pageable);

    /**
     * Totales globales (total, con ausencia activa hoy, con cuenta) sobre TODO el
     * conjunto que cumple los filtros, no solo la página. Agregación condicional en
     * una sola consulta: una pasada a la tabla + subconsulta correlada por empleado.
     */
    @Query("""
            SELECT new com.gessec.backend.modules.empleado.dto.EmpleadoEstadisticasDto(
                COUNT(e),
                COALESCE(SUM(CASE WHEN EXISTS (
                    SELECT 1 FROM DisponibilidadEntity d
                    WHERE d.empleado = e
                      AND d.tipoDisponibilidad <> :enActivo
                      AND d.fechaInicio <= :hoy
                      AND (d.fechaFin IS NULL OR d.fechaFin >= :hoy)
                ) THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN e.cuenta IS NOT NULL THEN 1L ELSE 0L END), 0L)
            )
            FROM EmpleadoEntity e
            WHERE (:patron IS NULL
                   OR LOWER(e.nombre) LIKE :patron
                   OR LOWER(e.apellidos) LIKE :patron
                   OR LOWER(e.nif) LIKE :patron)
            AND (:tipo IS NULL OR e.tipoEmpleado = :tipo)
            """)
    EmpleadoEstadisticasDto calcularEstadisticas(
            @Param("patron") String patron,
            @Param("tipo") TipoEmpleado tipo,
            @Param("hoy") LocalDate hoy,
            @Param("enActivo") TipoDisponibilidad enActivo);
}
