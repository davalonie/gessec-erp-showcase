package com.gessec.backend.modules.incidencia.repository;

import com.gessec.backend.modules.incidencia.domain.IncidenciaEntity;
import com.gessec.backend.modules.incidencia.dto.IncidenciaEstadisticasDto;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.JpaSpecificationExecutor;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.data.repository.query.Param;
import org.springframework.data.jpa.repository.Lock;
import jakarta.persistence.LockModeType;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;

@Repository
public interface IncidenciaRepository
        extends JpaRepository<IncidenciaEntity, Long>, JpaSpecificationExecutor<IncidenciaEntity> {

    boolean existsByEventoId(Long eventoId);

    Optional<IncidenciaEntity> findByEventoId(Long eventoId);

    boolean existsByPatrullaIdAndEstadoInAndIdNot(Long patrullaId,
            List<com.gessec.backend.modules.incidencia.domain.EstadoIncidencia> estados, Long incidenciaId);

    @Lock(LockModeType.PESSIMISTIC_WRITE)
    @Query("SELECT i FROM IncidenciaEntity i WHERE i.id = :id")
    Optional<IncidenciaEntity> findByIdForUpdate(@Param("id") Long id);

    @Query("""
            SELECT new com.gessec.backend.modules.incidencia.dto.IncidenciaEstadisticasDto(
                COUNT(i),
                COALESCE(SUM(CASE WHEN i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.PENDIENTE THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN i.estado IN (com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.ASIGNADA, com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.EN_LUGAR) THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.RESUELTA THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN i.estado NOT IN (com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.RESUELTA, com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.CANCELADA) AND i.prioridad = com.gessec.backend.modules.incidencia.domain.TipoPrioridad.ALTA THEN 1L ELSE 0L END), 0L)
            )
            FROM IncidenciaEntity i
            """)
    IncidenciaEstadisticasDto calcularEstadisticas();

    /** Ids de patrullas con al menos una incidencia abierta (sin llegar al lugar). */
    @Query("""
            SELECT DISTINCT i.patrulla.id FROM IncidenciaEntity i
            WHERE i.patrulla.id IN :ids
              AND i.estado IN (com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.ASIGNADA,
                               com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.EN_LUGAR)
            """)
    List<Long> findPatrullasConIncidenciaAbierta(@Param("ids") List<Long> ids);

    @Query("SELECT i.evento.id, i.id FROM IncidenciaEntity i WHERE i.evento.id IN :eventoIds")
    List<Object[]> findIdsByEventoIds(@Param("eventoIds") List<Long> eventoIds);

    @Query(value = """
            SELECT i.id FROM IncidenciaEntity i
            JOIN i.zona z JOIN z.urbanizacion u
            WHERE (:busqueda = '' OR CAST(i.id AS String) LIKE CONCAT('%', :busqueda, '%')
                   OR LOWER(u.nombre) LIKE CONCAT('%', LOWER(:busqueda), '%')
                   OR LOWER(COALESCE(i.descripcionZona, '')) LIKE CONCAT('%', LOWER(:busqueda), '%')
                   OR (:tipoBusqueda IS NOT NULL AND i.tipo = :tipoBusqueda))
              AND (:estado = ''
                   OR (:estado = 'Pendiente' AND i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.PENDIENTE)
                   OR (:estado = 'En atención' AND i.estado IN (com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.ASIGNADA, com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.EN_LUGAR))
                   OR (:estado = 'Resuelta' AND i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.RESUELTA)
                   OR (:estado = 'Cancelada' AND i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.CANCELADA))
              AND (:prioridad IS NULL OR i.prioridad = :prioridad)
              AND (:tipo IS NULL OR i.tipo = :tipo)
            """,
            countQuery = """
            SELECT COUNT(i) FROM IncidenciaEntity i
            JOIN i.zona z JOIN z.urbanizacion u
            WHERE (:busqueda = '' OR CAST(i.id AS String) LIKE CONCAT('%', :busqueda, '%')
                   OR LOWER(u.nombre) LIKE CONCAT('%', LOWER(:busqueda), '%')
                   OR LOWER(COALESCE(i.descripcionZona, '')) LIKE CONCAT('%', LOWER(:busqueda), '%')
                   OR (:tipoBusqueda IS NOT NULL AND i.tipo = :tipoBusqueda))
              AND (:estado = ''
                   OR (:estado = 'Pendiente' AND i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.PENDIENTE)
                   OR (:estado = 'En atención' AND i.estado IN (com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.ASIGNADA, com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.EN_LUGAR))
                   OR (:estado = 'Resuelta' AND i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.RESUELTA)
                   OR (:estado = 'Cancelada' AND i.estado = com.gessec.backend.modules.incidencia.domain.EstadoIncidencia.CANCELADA))
              AND (:prioridad IS NULL OR i.prioridad = :prioridad)
              AND (:tipo IS NULL OR i.tipo = :tipo)
            """)
    Page<Long> buscarIds(@Param("busqueda") String busqueda, @Param("estado") String estado,
            @Param("prioridad") com.gessec.backend.modules.incidencia.domain.TipoPrioridad prioridad,
            @Param("tipo") com.gessec.backend.modules.incidencia.domain.TipoIncidencia tipo,
            @Param("tipoBusqueda") com.gessec.backend.modules.incidencia.domain.TipoIncidencia tipoBusqueda,
            Pageable pageable);

    @EntityGraph(attributePaths = {"evento", "zona", "zona.urbanizacion", "patrulla"})
    @Query("SELECT i FROM IncidenciaEntity i WHERE i.id IN :ids")
    List<IncidenciaEntity> findAllConRelacionesByIdIn(@Param("ids") List<Long> ids);
}
