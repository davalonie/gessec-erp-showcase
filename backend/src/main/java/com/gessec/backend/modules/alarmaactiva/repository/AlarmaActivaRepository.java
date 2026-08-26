package com.gessec.backend.modules.alarmaactiva.repository;

import com.gessec.backend.modules.alarmaactiva.domain.AlarmaActivaEntity;
import com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion;
import com.gessec.backend.modules.alarmaactiva.dto.ActivacionEstadisticasDto;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.JpaSpecificationExecutor;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.jpa.repository.EntityGraph;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.data.repository.query.Param;
import org.springframework.stereotype.Repository;

import java.util.List;

@Repository
public interface AlarmaActivaRepository
        extends JpaRepository<AlarmaActivaEntity, Long>, JpaSpecificationExecutor<AlarmaActivaEntity> {

    List<AlarmaActivaEntity> findByAlarmaIdOrderByMomentoDesc(Long alarmaId);

    boolean existsByAlarmaIdAndEstadoActivacionIn(Long alarmaId, List<EstadoActivacion> estados);

    List<AlarmaActivaEntity> findByAlarmaIdAndEstadoActivacionIn(Long alarmaId, List<EstadoActivacion> estados);

    @Query(value = """
            SELECT aa.id FROM AlarmaActivaEntity aa
            JOIN aa.alarma a JOIN a.zona z JOIN z.urbanizacion u
            WHERE (:busqueda = '' OR CAST(aa.id AS String) LIKE CONCAT('%', :busqueda, '%')
                   OR LOWER(u.nombre) LIKE CONCAT('%', LOWER(:busqueda), '%'))
              AND (:estado IS NULL OR aa.estadoActivacion = :estado)
              AND (:urbanizacion = '' OR LOWER(u.nombre) = LOWER(:urbanizacion))
            """,
            countQuery = """
            SELECT COUNT(aa) FROM AlarmaActivaEntity aa
            JOIN aa.alarma a JOIN a.zona z JOIN z.urbanizacion u
            WHERE (:busqueda = '' OR CAST(aa.id AS String) LIKE CONCAT('%', :busqueda, '%')
                   OR LOWER(u.nombre) LIKE CONCAT('%', LOWER(:busqueda), '%'))
              AND (:estado IS NULL OR aa.estadoActivacion = :estado)
              AND (:urbanizacion = '' OR LOWER(u.nombre) = LOWER(:urbanizacion))
            """)
    Page<Long> buscarIds(@Param("busqueda") String busqueda, @Param("estado") EstadoActivacion estado,
            @Param("urbanizacion") String urbanizacion, Pageable pageable);

    @EntityGraph(attributePaths = {"alarma", "alarma.zona", "alarma.zona.urbanizacion"})
    @Query("SELECT aa FROM AlarmaActivaEntity aa WHERE aa.id IN :ids")
    List<AlarmaActivaEntity> findAllConRelacionesByIdIn(@Param("ids") List<Long> ids);

    @Query("""
            SELECT new com.gessec.backend.modules.alarmaactiva.dto.ActivacionEstadisticasDto(
                COUNT(a),
                COALESCE(SUM(CASE WHEN a.estadoActivacion = com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion.RECIBIDA THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN a.estadoActivacion IN (
                    com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion.VERIFICANDO,
                    com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion.CONFIRMADA,
                    com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion.EN_CURSO
                ) THEN 1L ELSE 0L END), 0L),
                COALESCE(SUM(CASE WHEN a.estadoActivacion IN (
                    com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion.FALSA,
                    com.gessec.backend.modules.alarmaactiva.domain.EstadoActivacion.RESUELTA
                ) THEN 1L ELSE 0L END), 0L)
            )
            FROM AlarmaActivaEntity a
            """)
    ActivacionEstadisticasDto calcularEstadisticas();

    @Query("""
            SELECT DISTINCT u.nombre
            FROM AlarmaActivaEntity aa
            JOIN aa.alarma a
            JOIN a.zona z
            JOIN z.urbanizacion u
            ORDER BY u.nombre
            """)
    List<String> findNombresUrbanizaciones();
}
